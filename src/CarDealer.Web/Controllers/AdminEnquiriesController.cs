using CarDealer.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

[Authorize]
[Route("admin/enquiries")]
public class AdminEnquiriesController(AppDbContext db) : Controller
{
    // GET /admin/enquiries?all=true
    [HttpGet("")]
    public async Task<IActionResult> Index(bool all = false)
    {
        var query = db.Enquiries.AsNoTracking().Include(e => e.Car).AsQueryable();
        if (!all)
            query = query.Where(e => !e.Handled);

        ViewData["All"] = all;
        return View(await query.OrderByDescending(e => e.CreatedAt).Take(500).ToListAsync());
    }

    [HttpPost("{id:int}/handled")]
    public async Task<IActionResult> ToggleHandled(int id, bool all = false)
    {
        var enquiry = await db.Enquiries.FindAsync(id);
        if (enquiry is null)
            return NotFound();

        enquiry.Handled = !enquiry.Handled;
        await db.SaveChangesAsync();
        TempData["Message"] = enquiry.Handled ? "Marked as replied." : "Marked as not replied.";
        return RedirectToAction(nameof(Index), new { all });
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id, bool all = false)
    {
        var enquiry = await db.Enquiries.FindAsync(id);
        if (enquiry is null)
            return NotFound();

        db.Enquiries.Remove(enquiry);
        await db.SaveChangesAsync();
        TempData["Message"] = "Enquiry deleted.";
        return RedirectToAction(nameof(Index), new { all });
    }
}
