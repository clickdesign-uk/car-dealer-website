using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CarDealer.Web.Services;

/// <summary>
/// Admin pages only the site owner (and their staff) may use: marketplace settings, sellers,
/// approvals and commission. Dealers and private sellers are sent back to their cars.
/// </summary>
public class OwnerOnlyAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var me = context.HttpContext.RequestServices.GetRequiredService<CurrentUser>();
        if (!me.IsOwner)
            context.Result = new RedirectToActionResult("Index", "AdminCars", null);
    }
}

/// <summary>
/// Actions only an administrator may use (not staff): managing logins, deleting, deactivating customers,
/// reviews and website settings. With <see cref="OwnerOnly"/>, only the site's own administrators.
/// Staff are sent back with a message.
/// </summary>
public class AdminOnlyAttribute : ActionFilterAttribute
{
    public bool OwnerOnly { get; set; }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var me = context.HttpContext.RequestServices.GetRequiredService<CurrentUser>();
        if (OwnerOnly && !me.IsOwner)
        {
            context.Result = new RedirectToActionResult("Index", "AdminCars", null);
            return;
        }
        if (me.IsAdmin)
            return;

        if (context.Controller is Controller c)
            c.TempData["Error"] = "Only administrators can do that. Ask an administrator if you need it done.";
        var referer = context.HttpContext.Request.Headers.Referer.ToString();
        var local = Uri.TryCreate(referer, UriKind.Absolute, out var u) && u.Host == context.HttpContext.Request.Host.Host
            ? u.PathAndQuery
            : null;
        context.Result = HttpMethods.IsGet(context.HttpContext.Request.Method) || local is null
            ? new RedirectToActionResult("Index", "AdminDashboard", null)
            : new LocalRedirectResult(local);
    }
}
