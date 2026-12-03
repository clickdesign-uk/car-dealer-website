using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using CarDealer.Web.Services.VehicleData;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

[Authorize(Roles = AppRoles.AdminOrStaff)]
[Route("admin/cars")]
public class AdminCarsController(
    AppDbContext db,
    PhotoStorage photoStorage,
    VehicleLookupService vehicleLookup,
    CurrentUser me,
    EmailSender email,
    SiteUrl siteUrl,
    IOptions<DealerOptions> dealer,
    IOptions<DemoOptions> demo,
    ILogger<AdminCarsController> logger) : Controller
{
    // Only these fields can be set from the add/edit form.
    private const string EditableFields =
        nameof(Car.Registration) + "," + nameof(Car.Make) + "," + nameof(Car.Model) + "," + nameof(Car.Variant) + "," +
        nameof(Car.Year) + "," + nameof(Car.Price) + "," + nameof(Car.Mileage) + "," + nameof(Car.FuelType) + "," +
        nameof(Car.Transmission) + "," + nameof(Car.BodyType) + "," + nameof(Car.Colour) + "," + nameof(Car.EngineSizeCc) + "," +
        nameof(Car.Doors) + "," + nameof(Car.Seats) + "," + nameof(Car.PreviousOwners) + "," + nameof(Car.UlezCompliant) + "," +
        nameof(Car.Description) + "," + nameof(Car.Status) + "," + nameof(Car.Featured);

    // ---------------------------------------------------------------- list

    // GET /admin/cars?status=Sold&seller=3&search=golf&sort=price&pageSize=25&page=2
    [HttpGet("")]
    public async Task<IActionResult> Index(CarStatus? status, int? seller, bool? active, string? search, string? sort, int? pageSize, int page = 1)
    {
        var query = me.Cars(db).AsNoTracking().Include(c => c.Photos).Include(c => c.Seller).AsQueryable();
        if (status is CarStatus s)
            query = query.Where(c => c.Status == s);
        if (active is bool isActive)
            query = query.Where(c => c.IsActive == isActive);
        if (me.IsOwner && seller is int sellerId)
            query = sellerId == 0 ? query.Where(c => c.SellerId == null) : query.Where(c => c.SellerId == sellerId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var reg = Car.NormaliseRegistration(term);
            query = query.Where(c => c.Make.Contains(term) || c.Model.Contains(term) || (c.Variant != null && c.Variant.Contains(term))
                                     || (reg.Length > 1 && c.Registration != null && c.Registration.Contains(reg))
                                     || (c.Make + " " + c.Model).Contains(term));
        }
        query = ListSort.Normalize(sort) switch
        {
            ListSort.Newest => query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id),
            ListSort.Oldest => query.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id),
            ListSort.NameAsc => query.OrderBy(c => c.Make).ThenBy(c => c.Model).ThenBy(c => c.Id),
            ListSort.NameDesc => query.OrderByDescending(c => c.Make).ThenByDescending(c => c.Model).ThenByDescending(c => c.Id),
            ListSort.PriceAsc => query.OrderBy(c => c.Price).ThenBy(c => c.Id),
            ListSort.PriceDesc => query.OrderByDescending(c => c.Price).ThenByDescending(c => c.Id),
            ListSort.IdAsc => query.OrderBy(c => c.Id),
            ListSort.IdDesc => query.OrderByDescending(c => c.Id),
            _ => query.OrderByDescending(c => c.UpdatedAt).ThenByDescending(c => c.Id),
        };

        ViewData["Status"] = status;
        ViewData["Active"] = active;
        ViewData["SellerFilter"] = seller;
        ViewData["Search"] = search;
        await AddFormDataAsync();
        return View(await PagedList<Car>.CreateAsync(query, page, ListSort.NormalizePageSize(pageSize, 15)));
    }

    // ---------------------------------------------------------------- add

    [HttpGet("new")]
    public async Task<IActionResult> Create()
    {
        await AddFormDataAsync();
        return View(new Car { Year = DateTime.UtcNow.Year, Status = DefaultNewStatus(await me.SellerAsync(db)) });
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create([Bind(EditableFields)] Car input, int? listedBy, int[]? featureIds, bool addPhotos = false)
    {
        Normalise(input);
        await CheckRegistrationIsFreeAsync(input, excludeId: null);
        if (demo.Value.Enabled && await db.Cars.CountAsync() >= demo.Value.MaxCars)
            ModelState.AddModelError(string.Empty, $"The demo allows up to {demo.Value.MaxCars} cars. Delete one to add another - everything resets tonight.");
        if (!ModelState.IsValid)
        {
            await AddFormDataAsync(featureIds);
            return View(input);
        }

        input.SellerId = me.IsOwner ? await ValidSellerIdAsync(listedBy) : me.SellerId;
        var seller = input.SellerId is int sid ? await db.Sellers.FindAsync(sid) : null;
        if (!me.IsOwner)
            input.Featured = false;
        input.Status = AllowedStatus(input.Status, current: null, seller, contentChanged: true);
        input.CreatedAt = input.UpdatedAt = DateTime.UtcNow;
        input.CreatedBy = input.UpdatedBy = me.DisplayName;
        input.Features = (await ValidFeatureIdsAsync(featureIds, current: null)).Select(f => new CarFeature { FeatureId = f }).ToList();
        db.Cars.Add(input);
        await db.SaveChangesAsync();
        if (me.IsOwner)
            await CarCatalogue.AddMissingAsync(db, [input]);

        logger.LogInformation("Car {CarId} added by {User}", input.Id, User.Identity?.Name);
        await NotifyIfWaitingForReviewAsync(input, seller, wasPending: false);
        TempData["Message"] = input.Status == CarStatus.Pending
            ? $"{input.Title} saved. We'll check the advert and put it live shortly."
            : $"{input.Title} added.";
        if (!addPhotos)
            return RedirectToAction(nameof(Index));
        TempData["Message"] += " Now add some photos.";
        return RedirectToAction(nameof(Edit), new { id = input.Id });
    }

    // ---------------------------------------------------------------- edit

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var car = await me.Cars(db).Include(c => c.Photos).Include(c => c.Seller).Include(c => c.Features)
            .AsSplitQuery().FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();
        await AddFormDataAsync(car.Features.Select(f => f.FeatureId));
        return View(car);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] Car input, int? listedBy, decimal? soldPrice, int[]? featureIds)
    {
        var car = await me.Cars(db).Include(c => c.Photos).Include(c => c.Seller).Include(c => c.Features)
            .AsSplitQuery().FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();

        Normalise(input);
        await CheckRegistrationIsFreeAsync(input, excludeId: id);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            input.Photos = car.Photos;
            input.Seller = car.Seller;
            input.SellerId = car.SellerId;
            input.ReviewNote = car.ReviewNote;
            input.IsActive = car.IsActive;
            input.CreatedAt = car.CreatedAt;
            input.CreatedBy = car.CreatedBy;
            input.UpdatedAt = car.UpdatedAt;
            input.UpdatedBy = car.UpdatedBy;
            await AddFormDataAsync(featureIds);
            return View(input);
        }

        var wasPending = car.Status == CarStatus.Pending;
        var requested = input.Status;
        if (!me.IsOwner)
            input.Featured = car.Featured;
        CopyEditableFields(input, car);

        // Equipment: keep what was ticked; a hidden feature stays on cars that already had it.
        var wanted = await ValidFeatureIdsAsync(featureIds, car.Features.Select(f => f.FeatureId).ToList());
        car.Features.RemoveAll(f => !wanted.Contains(f.FeatureId));
        foreach (var fid in wanted.Where(fid => car.Features.All(f => f.FeatureId != fid)))
            car.Features.Add(new CarFeature { CarId = id, FeatureId = fid });

        if (me.IsOwner && me.IsMarketplace)
        {
            car.SellerId = await ValidSellerIdAsync(listedBy);
            car.Seller = car.SellerId is int sid ? await db.Sellers.FindAsync(sid) : null;
        }
        ApplyStatus(car, AllowedStatus(requested, car.Status, car.Seller, contentChanged: true), soldPrice);
        car.UpdatedAt = DateTime.UtcNow;
        car.UpdatedBy = me.DisplayName;
        await db.SaveChangesAsync();
        if (me.IsOwner)
            await CarCatalogue.AddMissingAsync(db, [car]);

        await NotifyIfWaitingForReviewAsync(car, car.Seller, wasPending);
        TempData["Message"] = car.Status == CarStatus.Pending && !me.IsOwner
            ? $"{car.Title} saved. We'll check the advert and put it live shortly."
            : $"{car.Title} saved.";
        return RedirectToAction(nameof(Index));
    }

    // POST /admin/cars/5/status  (quick Available / Reserved / Sold buttons)
    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, CarStatus status, decimal? soldPrice, string? returnTo, string? returnUrl)
    {
        var car = await me.Cars(db).Include(c => c.Seller).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();

        var wasPending = car.Status == CarStatus.Pending;
        ApplyStatus(car, AllowedStatus(status, car.Status, car.Seller, contentChanged: false), soldPrice);
        car.UpdatedAt = DateTime.UtcNow;
        car.UpdatedBy = me.DisplayName;
        await db.SaveChangesAsync();
        await NotifyIfWaitingForReviewAsync(car, car.Seller, wasPending);

        TempData["Message"] = car.Status == CarStatus.Sold && car.SoldPrice is decimal sp
            ? $"{car.Title} marked as sold for {sp.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-GB"))}."
            : $"{car.Title} marked as {car.Status.DisplayName().ToLowerInvariant()}.";
        if (returnTo == "edit")
            return RedirectToAction(nameof(Edit), new { id });
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    /// <summary>Takes a car off the website (or puts it back) without changing its status.</summary>
    [HttpPost("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, bool active, string? returnUrl)
    {
        var car = await me.Cars(db).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();
        car.IsActive = active;
        car.UpdatedAt = DateTime.UtcNow;
        car.UpdatedBy = me.DisplayName;
        await db.SaveChangesAsync();
        TempData["Message"] = active
            ? $"{car.Title} is active again."
            : $"{car.Title} is deactivated: it's hidden from the website until you activate it.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Edit), new { id });
    }

    // GET /admin/cars/catalogue  ->  [{ name: "Ford", models: [{ name: "Fiesta", variants: [...] }] }]  for the dropdowns
    [HttpGet("catalogue")]
    public async Task<IActionResult> Catalogue()
    {
        var brands = await db.CarBrands.AsNoTracking().Where(b => b.IsActive).OrderBy(b => b.Name)
            .Include(b => b.Models.Where(m => m.IsActive)).ThenInclude(m => m.Variants.Where(v => v.IsActive))
            .AsSplitQuery().ToListAsync();
        return Json(brands.Select(b => new
        {
            name = b.Name,
            models = b.Models.OrderBy(m => m.Name).Select(m => new { name = m.Name, variants = m.Variants.Select(v => v.Name).Order() }),
        }));
    }

    /// <summary>Only administrators delete cars (staff mark them as sold or draft instead).</summary>
    [HttpPost("{id:int}/delete")]
    [AdminOnly]
    public async Task<IActionResult> Delete(int id)
    {
        var car = await me.Cars(db).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();

        db.Cars.Remove(car); // photos rows are removed with it (cascade)
        await db.SaveChangesAsync();
        photoStorage.DeleteAll(id);

        logger.LogInformation("Car {CarId} deleted by {User}", id, User.Identity?.Name);
        TempData["Message"] = $"{car.Title} deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------- number plate lookup

    // GET /admin/cars/lookup?registration=AB12CDE  (called by the "Look up" button)
    [HttpGet("lookup")]
    public async Task<IActionResult> Lookup(string? registration, CancellationToken ct)
    {
        var reg = Car.NormaliseRegistration(registration);
        if (reg.Length is < 2 or > 8)
            return BadRequest(new { message = "Enter a valid UK registration." });
        if (!vehicleLookup.IsConfigured)
            return BadRequest(new { message = "Plate lookup isn't set up yet. Please fill in the details below." });

        var result = await vehicleLookup.LookupAsync(reg, ct);
        if (result is null)
            return NotFound(new { message = "No vehicle found with registration " + reg + "." });
        return Json(result);
    }

    // ---------------------------------------------------------------- photos

    [HttpPost("{id:int}/photos")]
    [RequestSizeLimit(PhotoStorage.MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = PhotoStorage.MaxUploadBytes)]
    public async Task<IActionResult> UploadPhotos(int id, List<IFormFile> files, CancellationToken ct)
    {
        var car = await me.Cars(db).Include(c => c.Photos).Include(c => c.Seller).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (car is null)
            return NotFound();

        var errors = new List<string>();
        var nextOrder = car.Photos.Count == 0 ? 0 : car.Photos.Max(p => p.SortOrder) + 1;
        var added = 0;

        foreach (var file in files)
        {
            if (car.Photos.Count >= PhotoStorage.MaxPhotosPerCar)
            {
                errors.Add($"A car can have at most {PhotoStorage.MaxPhotosPerCar} photos. The rest were skipped.");
                break;
            }
            try
            {
                var fileName = await photoStorage.SaveAsync(id, file, ct);
                car.Photos.Add(new CarPhoto { CarId = id, FileName = fileName, SortOrder = nextOrder++ });
                added++;
            }
            catch (PhotoRejectedException ex)
            {
                errors.Add(ex.Message);
            }
        }

        if (added > 0)
        {
            // New photos on a private advert are checked again before they go live.
            var wasPending = car.Status == CarStatus.Pending;
            if (NeedsReview(car.Seller) && car.Status is CarStatus.Available or CarStatus.Reserved)
                car.Status = CarStatus.Pending;
            car.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            await NotifyIfWaitingForReviewAsync(car, car.Seller, wasPending);
            TempData["Message"] = added == 1 ? "1 photo added." : $"{added} photos added.";
        }
        if (errors.Count > 0)
            TempData["Error"] = string.Join("\n", errors);
        else if (added == 0)
            TempData["Error"] = "Choose at least one photo to upload.";

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:int}/photos/{photoId:int}/main")]
    public async Task<IActionResult> MakeMainPhoto(int id, int photoId)
    {
        if (!await me.Cars(db).AnyAsync(c => c.Id == id))
            return NotFound();
        var photos = await db.CarPhotos.Where(p => p.CarId == id).OrderBy(p => p.SortOrder).ToListAsync();
        var chosen = photos.FirstOrDefault(p => p.Id == photoId);
        if (chosen is null)
            return NotFound();

        var order = 1;
        foreach (var p in photos)
            p.SortOrder = p == chosen ? 0 : order++;
        await db.SaveChangesAsync();

        TempData["Message"] = "Main photo updated.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // POST /admin/cars/5/photos/order  { "ids": [12, 9, 10] }  (drag and drop on the photo grid; first = main photo)
    [HttpPost("{id:int}/photos/order")]
    public async Task<IActionResult> ReorderPhotos(int id, [FromBody] ReorderRequest request)
    {
        if (!await me.Cars(db).AnyAsync(c => c.Id == id))
            return NotFound();
        var photos = await db.CarPhotos.Where(p => p.CarId == id).ToListAsync();
        var order = 0;
        foreach (var photoId in request.Ids.Distinct())
        {
            if (photos.FirstOrDefault(p => p.Id == photoId) is { } p)
                p.SortOrder = order++;
        }
        // Any photo not in the list (e.g. added in another tab) goes to the end.
        foreach (var p in photos.Where(p => !request.Ids.Contains(p.Id)).OrderBy(p => p.SortOrder))
            p.SortOrder = order++;
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("{id:int}/photos/{photoId:int}/delete")]
    public async Task<IActionResult> DeletePhoto(int id, int photoId)
    {
        if (!await me.Cars(db).AnyAsync(c => c.Id == id))
            return NotFound();
        var photo = await db.CarPhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.CarId == id);
        if (photo is null)
            return NotFound();

        db.CarPhotos.Remove(photo);
        await db.SaveChangesAsync();
        photoStorage.Delete(id, photo.FileName);

        TempData["Message"] = "Photo deleted.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // ---------------------------------------------------------------- status rules

    /// <summary>Private sellers' adverts are checked by the site owner before they go live.</summary>
    private bool NeedsReview(Seller? seller) =>
        me.IsMarketplace && !me.IsOwner && seller is { Type: SellerType.Private };

    private CarStatus DefaultNewStatus(Seller? seller) =>
        NeedsReview(seller) ? CarStatus.Pending : CarStatus.Available;

    /// <summary>Works out the status a car may actually have, given who is changing it.</summary>
    private CarStatus AllowedStatus(CarStatus requested, CarStatus? current, Seller? seller, bool contentChanged)
    {
        if (me.IsOwner)
            return requested;

        // Only the owner approves or sends back adverts.
        if (requested == CarStatus.Rejected)
            requested = current ?? CarStatus.Draft;

        if (!NeedsReview(seller))
            return requested == CarStatus.Pending ? (current ?? CarStatus.Draft) : requested;

        // Private seller: going live means "send for checking", unless it's just coming back from reserved.
        return requested switch
        {
            CarStatus.Available when !contentChanged && current == CarStatus.Reserved => CarStatus.Available,
            CarStatus.Available or CarStatus.Pending => CarStatus.Pending,
            CarStatus.Reserved when contentChanged || current is not (CarStatus.Available or CarStatus.Reserved) => CarStatus.Pending,
            _ => requested,
        };
    }

    /// <summary>Sets the status and records the sale (price and commission) when a car is marked sold.</summary>
    private static void ApplyStatus(Car car, CarStatus status, decimal? soldPrice)
    {
        if (status == CarStatus.Sold)
        {
            if (car.Status != CarStatus.Sold || soldPrice is not null)
            {
                car.SoldAt ??= DateTime.UtcNow;
                car.SoldPrice = soldPrice is > 0 ? soldPrice : car.SoldPrice ?? car.Price;
                car.CommissionAmount = Commission.For(car.SoldPrice ?? car.Price, car.Seller);
            }
        }
        else if (car.Status == CarStatus.Sold && car.CommissionPaidAt is null)
        {
            // Sale fell through: forget it.
            car.SoldAt = null;
            car.SoldPrice = null;
            car.CommissionAmount = null;
        }
        if (status == CarStatus.Available)
            car.ReviewNote = null;
        car.Status = status;
    }

    private async Task NotifyIfWaitingForReviewAsync(Car car, Seller? seller, bool wasPending)
    {
        if (car.Status != CarStatus.Pending || wasPending || me.IsOwner || string.IsNullOrWhiteSpace(dealer.Value.Email))
            return;
        var link = siteUrl.Absolute(Request, "/admin/review");
        await email.TrySendAsync(dealer.Value.Email,
            $"Advert to check: {car.Title}",
            $"{seller?.Name ?? "A seller"} has sent an advert for checking:\n\n{car.Title} - {car.PriceText}\n\nReview it here: {link}\n");
    }

    // ---------------------------------------------------------------- helpers

    private async Task AddFormDataAsync(IEnumerable<int>? selectedFeatures = null)
    {
        var mySeller = await me.SellerAsync(db);
        var selected = (selectedFeatures ?? []).ToHashSet();
        ViewData["IsOwner"] = me.IsOwner;
        ViewData["IsAdmin"] = me.IsAdmin;
        ViewData["IsMarketplace"] = me.IsMarketplace;
        ViewData["NeedsReview"] = NeedsReview(mySeller);
        ViewData["SelectedFeatures"] = selected;
        // Active features, plus any hidden one this car already has (so saving doesn't silently drop it).
        ViewData["Features"] = await db.Features.AsNoTracking()
            .Where(f => f.IsActive || selected.Contains(f.Id))
            .OrderBy(f => f.Group).ThenBy(f => f.SortOrder).ThenBy(f => f.Name).ToListAsync();
        if (me.IsOwner && me.IsMarketplace)
            ViewData["Sellers"] = await db.Sellers.AsNoTracking()
                .Where(s => s.Status != SellerStatus.Suspended)
                .OrderBy(s => s.Type).ThenBy(s => s.Name).ToListAsync();
    }

    /// <summary>Feature ids that exist and may be ticked: active ones, plus hidden ones the car already had.</summary>
    private async Task<List<int>> ValidFeatureIdsAsync(int[]? requested, List<int>? current)
    {
        if (requested is null || requested.Length == 0)
            return [];
        var ids = requested.Distinct().ToList();
        var had = current ?? [];
        return await db.Features.Where(f => ids.Contains(f.Id) && (f.IsActive || had.Contains(f.Id))).Select(f => f.Id).ToListAsync();
    }

    /// <summary>The owner can list a car for any seller; 0 or empty = the site owner.</summary>
    private async Task<int?> ValidSellerIdAsync(int? listedBy) =>
        me.IsMarketplace && listedBy is int id && id > 0 && await db.Sellers.AnyAsync(s => s.Id == id) ? id : null;

    private static void Normalise(Car car)
    {
        var reg = Car.NormaliseRegistration(car.Registration);
        car.Registration = reg.Length == 0 ? null : reg;
        car.Make = car.Make?.Trim() ?? "";
        car.Model = car.Model?.Trim() ?? "";
        car.Variant = string.IsNullOrWhiteSpace(car.Variant) ? null : car.Variant.Trim();
        car.Colour = string.IsNullOrWhiteSpace(car.Colour) ? null : car.Colour.Trim();
        car.Description = string.IsNullOrWhiteSpace(car.Description) ? null : car.Description.Trim();
    }

    private async Task CheckRegistrationIsFreeAsync(Car car, int? excludeId)
    {
        if (car.Registration is null)
            return;
        var taken = await db.Cars.AnyAsync(c => c.Registration == car.Registration && c.Id != excludeId);
        if (taken)
            ModelState.AddModelError(nameof(Car.Registration), "A car with this registration is already on the site.");
    }

    private static void CopyEditableFields(Car from, Car to)
    {
        to.Registration = from.Registration;
        to.Make = from.Make;
        to.Model = from.Model;
        to.Variant = from.Variant;
        to.Year = from.Year;
        to.Price = from.Price;
        to.Mileage = from.Mileage;
        to.FuelType = from.FuelType;
        to.Transmission = from.Transmission;
        to.BodyType = from.BodyType;
        to.Colour = from.Colour;
        to.EngineSizeCc = from.EngineSizeCc;
        to.Doors = from.Doors;
        to.Seats = from.Seats;
        to.PreviousOwners = from.PreviousOwners;
        to.UlezCompliant = from.UlezCompliant;
        to.Description = from.Description;
        to.Featured = from.Featured;
    }
}
