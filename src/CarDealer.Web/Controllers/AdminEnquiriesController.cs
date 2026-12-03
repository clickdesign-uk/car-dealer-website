using CarDealer.Web.Data;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

[Authorize(Roles = AppRoles.AdminOrStaff)]
[Route("admin/enquiries")]
public class AdminEnquiriesController(AppDbContext db, CurrentUser me) : Controller
{
    private const int DefaultPageSize = 15;

    // GET /admin/enquiries?status=New&search=smith&sort=oldest&pageSize=25&page=2   (status=all for everything)
    // Old links: ?all=true shows everything, otherwise only the ones waiting for a reply.
    [HttpGet("")]
    public async Task<IActionResult> Index(string? status, bool all, string? search, string? sort, int? pageSize, int page = 1)
    {
        var query = me.Enquiries(db).AsNoTracking().Include(e => e.Car).Include(e => e.Seller).AsQueryable();

        EnquiryStatus? filter = null;
        if (Enum.TryParse<EnquiryStatus>(status, true, out var parsed) && Enum.IsDefined(parsed))
            filter = parsed;
        var showAll = all || string.Equals(status, "all", StringComparison.OrdinalIgnoreCase);
        if (filter is EnquiryStatus f)
            query = query.Where(e => e.Status == f);
        else if (!showAll)
            query = query.Where(e => e.Status == EnquiryStatus.New);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Name.Contains(term) || e.Email.Contains(term) || (e.Phone != null && e.Phone.Contains(term))
                                     || (e.CarTitle != null && e.CarTitle.Contains(term)) || e.Message.Contains(term));
        }
        query = ListSort.Normalize(sort) switch
        {
            ListSort.Oldest => query.OrderBy(e => e.CreatedAt).ThenBy(e => e.Id),
            ListSort.NameAsc => query.OrderBy(e => e.Name).ThenBy(e => e.Id),
            ListSort.NameDesc => query.OrderByDescending(e => e.Name).ThenByDescending(e => e.Id),
            _ => query.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id),
        };

        ViewData["StatusFilter"] = filter?.ToString() ?? (showAll ? "all" : null);
        ViewData["Search"] = search;
        ViewData["Counts"] = await me.Enquiries(db).GroupBy(e => e.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(await PagedList<Enquiry>.CreateAsync(query, page, ListSort.NormalizePageSize(pageSize, DefaultPageSize)));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var enquiry = await me.Enquiries(db).AsNoTracking()
            .Include(e => e.Car).ThenInclude(c => c!.Photos)
            .Include(e => e.Seller)
            .Include(e => e.Customer)
            .Include(e => e.Notes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id);
        if (enquiry is null)
            return NotFound();

        // Other messages from the same person.
        ViewData["Others"] = await me.Enquiries(db).AsNoTracking()
            .Where(e => e.Id != id && (e.Email == enquiry.Email || (enquiry.CustomerId != null && e.CustomerId == enquiry.CustomerId)))
            .OrderByDescending(e => e.CreatedAt).Take(10).ToListAsync();
        return View(enquiry);
    }

    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, EnquiryStatus status, string? returnUrl)
    {
        var enquiry = await me.Enquiries(db).FirstOrDefaultAsync(e => e.Id == id);
        if (enquiry is null || !Enum.IsDefined(status))
            return NotFound();

        enquiry.SetStatus(status);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Status changed to {status.DisplayName()}.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/notes")]
    public async Task<IActionResult> AddNote(int id, string? note)
    {
        var enquiry = await me.Enquiries(db).FirstOrDefaultAsync(e => e.Id == id);
        if (enquiry is null)
            return NotFound();
        note = note?.Trim();
        if (string.IsNullOrEmpty(note))
        {
            TempData["Error"] = "Type a note first.";
            return RedirectToAction(nameof(Details), new { id });
        }

        db.EnquiryNotes.Add(new EnquiryNote { EnquiryId = id, Note = note[..Math.Min(note.Length, 2000)], AuthorName = me.DisplayName });
        await db.SaveChangesAsync();
        TempData["Message"] = "Note added.";
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>"Mark replied" button: toggles between New and Contacted.</summary>
    [HttpPost("{id:int}/handled")]
    public async Task<IActionResult> ToggleHandled(int id, string? returnUrl)
    {
        var enquiry = await me.Enquiries(db).FirstOrDefaultAsync(e => e.Id == id);
        if (enquiry is null)
            return NotFound();

        enquiry.SetStatus(enquiry.Status == EnquiryStatus.New ? EnquiryStatus.Contacted : EnquiryStatus.New);
        await db.SaveChangesAsync();
        TempData["Message"] = enquiry.Handled ? "Marked as replied." : "Marked as not replied.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    /// <summary>Only administrators delete enquiries (old ones are removed automatically after the retention period).</summary>
    [HttpPost("{id:int}/delete")]
    [AdminOnly]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var enquiry = await me.Enquiries(db).FirstOrDefaultAsync(e => e.Id == id);
        if (enquiry is null)
            return NotFound();

        db.Enquiries.Remove(enquiry);
        await db.SaveChangesAsync();
        TempData["Message"] = "Enquiry deleted.";
        var backToList = Url.IsLocalUrl(returnUrl) && !returnUrl!.StartsWith($"/admin/enquiries/{id}", StringComparison.OrdinalIgnoreCase);
        return backToList ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
    }
}
