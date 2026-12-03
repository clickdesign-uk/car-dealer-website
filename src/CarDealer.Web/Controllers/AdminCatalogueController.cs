using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

/// <summary>
/// The brand, model and variant lists behind the dropdowns. Staff add, rename and hide; administrators delete.
/// Cars store the names as text, so renaming here renames them on the cars too.
/// </summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[OwnerOnly]
[Route("admin")]
public class AdminCatalogueController(AppDbContext db) : Controller
{
    private const int DefaultPageSize = 25;

    [HttpGet("brands")]
    public Task<IActionResult> Brands(string? search, string? sort, int? pageSize, int page = 1) =>
        ListAsync(CatalogueKind.Brand, null, search, sort, pageSize, page, db.CarBrands.AsNoTracking().Select(b => new CatalogueRow
        {
            Id = b.Id, Name = b.Name, IsActive = b.IsActive, SortOrder = b.SortOrder, Children = b.Models.Count,
            CarCount = db.Cars.Count(c => c.Make == b.Name),
        }));

    [HttpGet("models")]
    public Task<IActionResult> Models(int? parent, string? search, string? sort, int? pageSize, int page = 1) =>
        ListAsync(CatalogueKind.Model, parent, search, sort, pageSize, page, db.CarModels.AsNoTracking().Select(m => new CatalogueRow
        {
            Id = m.Id, Name = m.Name, IsActive = m.IsActive, ParentId = m.BrandId, ParentName = m.Brand!.Name, Children = m.Variants.Count,
            CarCount = db.Cars.Count(c => c.Make == m.Brand!.Name && c.Model == m.Name),
        }));

    [HttpGet("variants")]
    public Task<IActionResult> Variants(int? parent, string? search, string? sort, int? pageSize, int page = 1) =>
        ListAsync(CatalogueKind.Variant, parent, search, sort, pageSize, page, db.CarVariants.AsNoTracking().Select(v => new CatalogueRow
        {
            Id = v.Id, Name = v.Name, IsActive = v.IsActive, ParentId = v.ModelId, ParentName = v.Model!.Brand!.Name + " " + v.Model.Name,
            CarCount = db.Cars.Count(c => c.Make == v.Model!.Brand!.Name && c.Model == v.Model.Name && c.Variant == v.Name),
        }));

    [HttpPost("catalogue/{kind}/save")]
    public async Task<IActionResult> Save(CatalogueKind kind, int id, string? name, int parentId, bool isActive, string? returnUrl)
    {
        name = name?.Trim();
        var max = kind == CatalogueKind.Variant ? 100 : 50;
        if (string.IsNullOrEmpty(name) || name.Length > max)
            return Fail($"Please enter a name (up to {max} characters).", kind, returnUrl);

        // Renames on the list and on the cars succeed or fail together.
        await using var transaction = await db.Database.BeginTransactionAsync();
        switch (kind)
        {
            case CatalogueKind.Brand:
            {
                if (await db.CarBrands.AnyAsync(b => b.Name == name && b.Id != id))
                    return Fail($"{name} is already in the list.", kind, returnUrl);
                var brand = id == 0
                    ? db.CarBrands.Add(new CarBrand { SortOrder = (await db.CarBrands.MaxAsync(b => (int?)b.SortOrder) ?? 0) + 1 }).Entity
                    : await db.CarBrands.FindAsync(id);
                if (brand is null)
                    return NotFound();
                var old = brand.Name;
                if (id != 0 && old != name)
                    await db.Cars.Where(c => c.Make == old).ExecuteUpdateAsync(s => s.SetProperty(c => c.Make, name));
                (brand.Name, brand.IsActive) = (name, isActive);
                break;
            }
            case CatalogueKind.Model:
            {
                // An existing model stays with its brand.
                var model = id == 0 ? new CarModel { BrandId = parentId } : await db.CarModels.Include(m => m.Brand).FirstOrDefaultAsync(m => m.Id == id);
                if (model is null)
                    return NotFound();
                if (!await db.CarBrands.AnyAsync(b => b.Id == model.BrandId))
                    return Fail("Choose a brand.", kind, returnUrl);
                if (await db.CarModels.AnyAsync(m => m.BrandId == model.BrandId && m.Name == name && m.Id != id))
                    return Fail($"{name} is already in the list for this brand.", kind, returnUrl);
                if (id == 0)
                    db.CarModels.Add(model);
                else if (model.Name != name)
                {
                    var (make, old) = (model.Brand!.Name, model.Name);
                    await db.Cars.Where(c => c.Make == make && c.Model == old).ExecuteUpdateAsync(s => s.SetProperty(c => c.Model, name));
                }
                (model.Name, model.IsActive) = (name, isActive);
                break;
            }
            default:
            {
                var variant = id == 0 ? new CarVariant { ModelId = parentId } : await db.CarVariants.Include(v => v.Model!.Brand).FirstOrDefaultAsync(v => v.Id == id);
                if (variant is null)
                    return NotFound();
                if (!await db.CarModels.AnyAsync(m => m.Id == variant.ModelId))
                    return Fail("Choose a model.", kind, returnUrl);
                if (await db.CarVariants.AnyAsync(v => v.ModelId == variant.ModelId && v.Name == name && v.Id != id))
                    return Fail($"{name} is already in the list for this model.", kind, returnUrl);
                if (id == 0)
                    db.CarVariants.Add(variant);
                else if (variant.Name != name)
                {
                    var (make, carModel, old) = (variant.Model!.Brand!.Name, variant.Model.Name, variant.Name);
                    await db.Cars.Where(c => c.Make == make && c.Model == carModel && c.Variant == old).ExecuteUpdateAsync(s => s.SetProperty(c => c.Variant, name));
                }
                (variant.Name, variant.IsActive) = (name, isActive);
                break;
            }
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Message"] = $"{name} saved.";
        return Back(kind, returnUrl);
    }

    [HttpPost("catalogue/{kind}/{id:int}/delete")]
    [AdminOnly]
    public async Task<IActionResult> Delete(CatalogueKind kind, int id, string? returnUrl)
    {
        object? item;
        IQueryable<Car> cars;
        switch (kind)
        {
            case CatalogueKind.Brand:
                var b = await db.CarBrands.FindAsync(id);
                (item, cars) = (b, db.Cars.Where(c => c.Make == b!.Name));
                break;
            case CatalogueKind.Model:
                var m = await db.CarModels.Include(x => x.Brand).FirstOrDefaultAsync(x => x.Id == id);
                (item, cars) = (m, db.Cars.Where(c => c.Make == m!.Brand!.Name && c.Model == m.Name));
                break;
            default:
                var v = await db.CarVariants.Include(x => x.Model!.Brand).FirstOrDefaultAsync(x => x.Id == id);
                (item, cars) = (v, db.Cars.Where(c => c.Make == v!.Model!.Brand!.Name && c.Model == v.Model.Name && c.Variant == v.Name));
                break;
        }
        if (item is null)
            return NotFound();
        if (await cars.AnyAsync())
            return Fail("Cars are using this, so it can't be deleted. Hide it instead.", kind, returnUrl);
        db.Remove(item);
        await db.SaveChangesAsync();
        TempData["Message"] = "Deleted.";
        return Back(kind, returnUrl);
    }

    [HttpPost("brands/order")]
    public async Task<IActionResult> ReorderBrands([FromBody] ReorderRequest request)
    {
        var all = await db.CarBrands.OrderBy(b => b.SortOrder).ThenBy(b => b.Name).ToListAsync();
        if (!DisplayOrder.Apply(all, request.Ids, request.Offset, b => b.Id, (b, order) => b.SortOrder = order))
            return Conflict();
        await db.SaveChangesAsync();
        return Ok();
    }

    private async Task<IActionResult> ListAsync(CatalogueKind kind, int? parent, string? search, string? sort, int? pageSize, int page, IQueryable<CatalogueRow> query)
    {
        if (parent is int p)
            query = query.Where(r => r.ParentId == p);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => r.Name.Contains(term) || (r.ParentName != null && r.ParentName.Contains(term)));
        }
        query = query.SortBy(sort, r => r.Name, r => r.Id, q => kind == CatalogueKind.Brand
            ? q.OrderBy(r => r.SortOrder).ThenBy(r => r.Name)
            : q.OrderBy(r => r.ParentName).ThenBy(r => r.Name));

        ViewData["Kind"] = kind;
        ViewData["Search"] = search;
        ViewData["Parent"] = parent;
        ViewData["CanReorder"] = kind == CatalogueKind.Brand && string.IsNullOrWhiteSpace(search) && ListSort.Normalize(sort).Length == 0;
        ViewData["Parents"] = kind switch
        {
            CatalogueKind.Model => await db.CarBrands.OrderBy(b => b.Name).Select(b => new KeyValuePair<int, string>(b.Id, b.Name)).ToListAsync(),
            CatalogueKind.Variant => await db.CarModels.OrderBy(m => m.Brand!.Name).ThenBy(m => m.Name)
                .Select(m => new KeyValuePair<int, string>(m.Id, m.Brand!.Name + " " + m.Name)).ToListAsync(),
            _ => new List<KeyValuePair<int, string>>(),
        };
        return View("Index", await PagedList<CatalogueRow>.CreateAsync(query, page, ListSort.NormalizePageSize(pageSize, DefaultPageSize)));
    }

    private IActionResult Fail(string message, CatalogueKind kind, string? returnUrl)
    {
        TempData["Error"] = message;
        return Back(kind, returnUrl);
    }

    private IActionResult Back(CatalogueKind kind, string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect($"/admin/{kind.ToString().ToLowerInvariant()}s");
}

public enum CatalogueKind { Brand, Model, Variant }

public class CatalogueRow
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public bool IsActive { get; init; }
    public int SortOrder { get; init; }
    public int? ParentId { get; init; }
    public string? ParentName { get; init; }
    public int Children { get; init; }
    public int CarCount { get; init; }
}
