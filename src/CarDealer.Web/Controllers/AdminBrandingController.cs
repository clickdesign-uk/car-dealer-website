using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CarDealer.Web.Controllers;

[Authorize, OwnerOnly]
[Route("admin/branding")]
public class AdminBrandingController(Branding branding, IOptions<DemoOptions> demo, ILogger<AdminBrandingController> logger) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();

    [HttpPost("logo")]
    [RequestSizeLimit(Branding.MaxLogoBytes + 100_000)]
    public async Task<IActionResult> UploadLogo(IFormFile? logo, CancellationToken ct)
    {
        if (demo.Value.Enabled)
        {
            TempData["Error"] = "The logo can't be changed on the demo site.";
            return RedirectToAction(nameof(Index));
        }
        if (logo is null)
        {
            TempData["Error"] = "Choose an image file first.";
            return RedirectToAction(nameof(Index));
        }
        try
        {
            await branding.SaveLogoAsync(logo, ct);
            logger.LogInformation("Logo updated by {User}", User.Identity?.Name);
            TempData["Message"] = "Logo updated.";
        }
        catch (PhotoRejectedException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("logo/delete")]
    public IActionResult DeleteLogo()
    {
        if (demo.Value.Enabled)
        {
            TempData["Error"] = "The logo can't be changed on the demo site.";
            return RedirectToAction(nameof(Index));
        }
        branding.DeleteLogo();
        TempData["Message"] = "Logo removed. The dealer name is shown instead.";
        return RedirectToAction(nameof(Index));
    }
}
