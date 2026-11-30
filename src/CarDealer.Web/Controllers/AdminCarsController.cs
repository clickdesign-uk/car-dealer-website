using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using CarDealer.Web.Services.VehicleData;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

[Authorize]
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

    // GET /admin/cars?status=Sold&seller=3
    [HttpGet("")]
    public async Task<IActionResult> Index(CarStatus? status, int? seller)
    {
        var query = me.Cars(db).AsNoTracking().Include(c => c.Photos).Include(c => c.Seller).AsQueryable();
        if (status is CarStatus s)
            query = query.Where(c => c.Status == s);
        if (me.IsOwner && seller is int sellerId)
            query = sellerId == 0 ? query.Where(c => c.SellerId == null) : query.Where(c => c.SellerId == sellerId);

        ViewData["Status"] = status;
        ViewData["SellerFilter"] = seller;
        await AddFormDataAsync();
        return View(await query.OrderByDescending(c => c.UpdatedAt).ToListAsync());
    }

    // ---------------------------------------------------------------- add

    [HttpGet("new")]
    public async Task<IActionResult> Create()
    {
        await AddFormDataAsync();
        return View(new Car { Year = DateTime.UtcNow.Year, Status = DefaultNewStatus(await me.SellerAsync(db)) });
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create([Bind(EditableFields)] Car input, int? listedBy)
    {
        Normalise(input);
        await CheckRegistrationIsFreeAsync(input, excludeId: null);
        if (demo.Value.Enabled && await db.Cars.CountAsync() >= demo.Value.MaxCars)
            ModelState.AddModelError(string.Empty, $"The demo allows up to {demo.Value.MaxCars} cars. Delete one to add another - everything resets tonight.");
        if (!ModelState.IsValid)
        {
            await AddFormDataAsync();
            return View(input);
        }

        input.SellerId = me.IsOwner ? await ValidSellerIdAsync(listedBy) : me.SellerId;
        var seller = input.SellerId is int sid ? await db.Sellers.FindAsync(sid) : null;
        if (!me.IsOwner)
            input.Featured = false;
        input.Status = AllowedStatus(input.Status, current: null, seller, contentChanged: true);
        input.CreatedAt = input.UpdatedAt = DateTime.UtcNow;
        db.Cars.Add(input);
        await db.SaveChangesAsync();

        logger.LogInformation("Car {CarId} added by {User}", input.Id, User.Identity?.Name);
        await NotifyIfWaitingForReviewAsync(input, seller, wasPending: false);
        TempData["Message"] = input.Status == CarStatus.Pending
            ? "Advert saved. Now add some photos - we'll check it and put it live shortly."
            : "Car added. Now add some photos.";
        return RedirectToAction(nameof(Edit), new { id = input.Id });
    }

    // ---------------------------------------------------------------- edit

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var car = await me.Cars(db).Include(c => c.Photos).Include(c => c.Seller).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();
        await AddFormDataAsync();
        return View(car);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] Car input, int? listedBy, decimal? soldPrice)
    {
        var car = await me.Cars(db).Include(c => c.Photos).Include(c => c.Seller).FirstOrDefaultAsync(c => c.Id == id);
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
            await AddFormDataAsync();
            return View(input);
        }

        var wasPending = car.Status == CarStatus.Pending;
        var requested = input.Status;
        if (!me.IsOwner)
            input.Featured = car.Featured;
        CopyEditableFields(input, car);

        if (me.IsOwner && me.IsMarketplace)
        {
            car.SellerId = await ValidSellerIdAsync(listedBy);
            car.Seller = car.SellerId is int sid ? await db.Sellers.FindAsync(sid) : null;
        }
        ApplyStatus(car, AllowedStatus(requested, car.Status, car.Seller, contentChanged: true), soldPrice);
        car.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await NotifyIfWaitingForReviewAsync(car, car.Seller, wasPending);
        TempData["Message"] = car.Status == CarStatus.Pending && !me.IsOwner
            ? "Changes saved. We'll check the advert and put it live shortly."
            : "Changes saved.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // POST /admin/cars/5/status  (quick Available / Reserved / Sold buttons)
    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, CarStatus status, decimal? soldPrice, string? returnTo)
    {
        var car = await me.Cars(db).Include(c => c.Seller).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();

        var wasPending = car.Status == CarStatus.Pending;
        ApplyStatus(car, AllowedStatus(status, car.Status, car.Seller, contentChanged: false), soldPrice);
        car.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await NotifyIfWaitingForReviewAsync(car, car.Seller, wasPending);

        TempData["Message"] = car.Status == CarStatus.Sold && car.SoldPrice is decimal sp
            ? $"{car.Title} marked as sold for {sp.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-GB"))}."
            : $"{car.Title} marked as {car.Status.DisplayName().ToLowerInvariant()}.";
        return returnTo == "edit" ? RedirectToAction(nameof(Edit), new { id }) : RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/delete")]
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

    private async Task AddFormDataAsync()
    {
        var mySeller = await me.SellerAsync(db);
        ViewData["IsOwner"] = me.IsOwner;
        ViewData["IsMarketplace"] = me.IsMarketplace;
        ViewData["NeedsReview"] = NeedsReview(mySeller);
        if (me.IsOwner && me.IsMarketplace)
            ViewData["Sellers"] = await db.Sellers.AsNoTracking()
                .Where(s => s.Status != SellerStatus.Suspended)
                .OrderBy(s => s.Type).ThenBy(s => s.Name).ToListAsync();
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
