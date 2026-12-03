using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

/// <summary>Customer reviews on the home page. The site's administrators only (not staff).</summary>
[Authorize(Roles = AppRoles.AdminOrStaff)]
[AdminOnly(OwnerOnly = true)]
[Route("admin/reviews")]
public class AdminTestimonialsController(AppDbContext db) : Controller
{
    private const int DefaultPageSize = 10;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? sort, int? pageSize, int page = 1)
    {
        var query = db.Testimonials.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.CustomerName.Contains(term) || t.Content.Contains(term) || (t.CustomerTitle != null && t.CustomerTitle.Contains(term)));
        }
        query = query.SortBy(sort, t => t.CustomerName, t => t.Id, q => q.OrderBy(t => t.SortOrder).ThenBy(t => t.Id));

        ViewData["Search"] = search;
        ViewData["CanReorder"] = string.IsNullOrWhiteSpace(search) && ListSort.Normalize(sort).Length == 0;
        return View(await PagedList<Testimonial>.CreateAsync(query, page, ListSort.NormalizePageSize(pageSize, DefaultPageSize)));
    }

    [HttpPost("save")]
    public async Task<IActionResult> Save(int id, string? customerName, string? customerTitle, string? content, int rating, bool isActive, string? returnUrl)
    {
        customerName = customerName?.Trim();
        content = content?.Trim();
        if (string.IsNullOrEmpty(customerName) || string.IsNullOrEmpty(content))
        {
            TempData["Error"] = "Please enter the customer's name and their review.";
            return Back(returnUrl);
        }

        Testimonial? t;
        if (id == 0)
        {
            t = new Testimonial { SortOrder = (await db.Testimonials.MaxAsync(x => (int?)x.SortOrder) ?? 0) + 1 };
            db.Testimonials.Add(t);
        }
        else
        {
            t = await db.Testimonials.FirstOrDefaultAsync(x => x.Id == id);
            if (t is null)
                return NotFound();
        }
        t.CustomerName = customerName[..Math.Min(customerName.Length, 100)];
        t.CustomerTitle = string.IsNullOrWhiteSpace(customerTitle) ? null : customerTitle.Trim()[..Math.Min(customerTitle.Trim().Length, 120)];
        t.Content = content[..Math.Min(content.Length, 1000)];
        t.Rating = Math.Clamp(rating, 1, 5);
        t.IsActive = isActive;
        await db.SaveChangesAsync();

        TempData["Message"] = id == 0 ? "Review added." : "Review saved.";
        return Back(returnUrl);
    }

    [HttpPost("{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id, string? returnUrl)
    {
        var t = await db.Testimonials.FirstOrDefaultAsync(x => x.Id == id);
        if (t is null)
            return NotFound();
        t.IsActive = !t.IsActive;
        await db.SaveChangesAsync();
        TempData["Message"] = t.IsActive ? "Review shown on the website." : "Review hidden from the website.";
        return Back(returnUrl);
    }

    [HttpPost("order")]
    public async Task<IActionResult> Reorder([FromBody] ReorderRequest request)
    {
        var all = await db.Testimonials.OrderBy(t => t.SortOrder).ThenBy(t => t.Id).ToListAsync();
        if (!DisplayOrder.Apply(all, request.Ids, request.Offset, t => t.Id, (t, order) => t.SortOrder = order))
            return Conflict();
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var t = await db.Testimonials.FirstOrDefaultAsync(x => x.Id == id);
        if (t is null)
            return NotFound();
        db.Testimonials.Remove(t);
        await db.SaveChangesAsync();
        TempData["Message"] = "Review deleted.";
        return Back(returnUrl);
    }

    private IActionResult Back(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
}
