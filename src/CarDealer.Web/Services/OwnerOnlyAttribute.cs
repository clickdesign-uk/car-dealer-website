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
