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

    // GET /admin/cars?status=Sold
    [HttpGet("")]
    public async Task<IActionResult> Index(CarStatus? status)
    {
        var query = db.Cars.AsNoTracking().Include(c => c.Photos).AsQueryable();
        if (status is CarStatus s)
            query = query.Where(c => c.Status == s);

        ViewData["Status"] = status;
        return View(await query.OrderByDescending(c => c.UpdatedAt).ToListAsync());
    }

    // ---------------------------------------------------------------- add

    [HttpGet("new")]
    public IActionResult Create() => View(new Car { Year = DateTime.UtcNow.Year });

    [HttpPost("new")]
    public async Task<IActionResult> Create([Bind(EditableFields)] Car input)
    {
        Normalise(input);
        await CheckRegistrationIsFreeAsync(input, excludeId: null);
        if (demo.Value.Enabled && await db.Cars.CountAsync() >= demo.Value.MaxCars)
            ModelState.AddModelError(string.Empty, $"The demo allows up to {demo.Value.MaxCars} cars. Delete one to add another - everything resets tonight.");
        if (!ModelState.IsValid)
            return View(input);

        input.CreatedAt = input.UpdatedAt = DateTime.UtcNow;
        db.Cars.Add(input);
        await db.SaveChangesAsync();

        logger.LogInformation("Car {CarId} added by {User}", input.Id, User.Identity?.Name);
        TempData["Message"] = "Car added. Now add some photos.";
        return RedirectToAction(nameof(Edit), new { id = input.Id });
    }

    // ---------------------------------------------------------------- edit

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var car = await db.Cars.Include(c => c.Photos).FirstOrDefaultAsync(c => c.Id == id);
        return car is null ? NotFound() : View(car);
    }

    [HttpPost("{id:int}")]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] Car input)
    {
        var car = await db.Cars.Include(c => c.Photos).FirstOrDefaultAsync(c => c.Id == id);
        if (car is null)
            return NotFound();

        Normalise(input);
        await CheckRegistrationIsFreeAsync(input, excludeId: id);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            input.Photos = car.Photos;
            return View(input);
        }

        CopyEditableFields(input, car);
        car.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        TempData["Message"] = "Changes saved.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // POST /admin/cars/5/status  (quick Available / Reserved / Sold buttons)
    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, CarStatus status)
    {
        var car = await db.Cars.FindAsync(id);
        if (car is null)
            return NotFound();

        car.Status = status;
        car.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        TempData["Message"] = $"{car.Title} marked as {status.DisplayName().ToLowerInvariant()}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var car = await db.Cars.FindAsync(id);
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
            return BadRequest(new { message = "Plate lookup isn't set up yet. Add a DVLA API key (Dvla:ApiKey) to the settings." });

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
        var car = await db.Cars.Include(c => c.Photos).FirstOrDefaultAsync(c => c.Id == id, ct);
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
            car.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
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
        var photo = await db.CarPhotos.FirstOrDefaultAsync(p => p.Id == photoId && p.CarId == id);
        if (photo is null)
            return NotFound();

        db.CarPhotos.Remove(photo);
        await db.SaveChangesAsync();
        photoStorage.Delete(id, photo.FileName);

        TempData["Message"] = "Photo deleted.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    // ---------------------------------------------------------------- helpers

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
            ModelState.AddModelError(nameof(Car.Registration), "Another car already has this registration.");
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
        to.Status = from.Status;
        to.Featured = from.Featured;
    }
}
