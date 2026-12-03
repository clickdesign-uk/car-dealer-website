using CarDealer.Web.Models;
using CarDealer.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Controllers;

/// <summary>A customer's own account: saved cars, their enquiries, profile and password.</summary>
[Authorize(Roles = AppRoles.Customer)]
[Route("my-account")]
public class MyAccountController(AppDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    [HttpGet("")]
    public Task<IActionResult> Index() => Render("overview");

    [HttpGet("saved")]
    public Task<IActionResult> Saved() => Render("saved");

    [HttpGet("enquiries")]
    public Task<IActionResult> Enquiries() => Render("enquiries");

    [HttpGet("profile")]
    public Task<IActionResult> Profile() => Render("profile");

    [HttpPost("profile")]
    public async Task<IActionResult> Profile([Bind(Prefix = "Profile")] CustomerProfileViewModel form, string? whatsAppCode)
    {
        ModelState.Remove("Profile.Email");
        var whatsApp = ModelState.ReadWhatsApp("Profile.WhatsApp", whatsAppCode, form.WhatsApp);
        if (!ModelState.IsValid)
            return await Render("profile", form);
        var customer = await users.GetUserAsync(User);
        if (customer is null)
            return Challenge();

        customer.FullName = form.FullName.Trim();
        customer.PhoneNumber = form.Phone.Trim();
        customer.WhatsApp = whatsApp;
        customer.Address = Clean(form.Address);
        customer.City = Clean(form.City);
        customer.Postcode = Clean(form.Postcode)?.ToUpperInvariant();
        await users.UpdateAsync(customer);
        await signIn.RefreshSignInAsync(customer); // the new name shows straight away

        TempData["Message"] = "Your details have been saved.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] CustomerPasswordViewModel form)
    {
        if (!ModelState.IsValid)
            return await Render("profile", passwordForm: form);
        var customer = await users.GetUserAsync(User);
        if (customer is null)
            return Challenge();

        var result = await users.ChangePasswordAsync(customer, form.CurrentPassword, form.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(e.Code == "PasswordMismatch" ? "Password.CurrentPassword" : string.Empty,
                    e.Code == "PasswordMismatch" ? "Your current password is incorrect." : e.Description);
            return await Render("profile", passwordForm: form);
        }

        // The new security stamp signs out other devices; keep this one signed in.
        await signIn.RefreshSignInAsync(customer);
        TempData["Message"] = "Your password has been changed. Other devices have been signed out.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost("saved/{carId:int}/remove")]
    public async Task<IActionResult> RemoveSaved(int carId)
    {
        var id = int.Parse(users.GetUserId(User)!);
        await db.SavedCars.Where(s => s.CustomerId == id && s.CarId == carId).ExecuteDeleteAsync();
        TempData["Message"] = "Removed from your saved cars.";
        return RedirectToAction(nameof(Saved));
    }

    private async Task<IActionResult> Render(string tab, CustomerProfileViewModel? profileForm = null, CustomerPasswordViewModel? passwordForm = null)
    {
        var customer = await users.GetUserAsync(User);
        if (customer is null)
            return Challenge();

        // Saved cars that are still on the website (sold ones stay, marked as sold), newest saved first.
        var savedIds = await db.SavedCars.AsNoTracking().Where(s => s.CustomerId == customer.Id)
            .OrderByDescending(s => s.CreatedAt).Select(s => s.CarId).ToListAsync();
        var savedCars = (await CarQuery.Viewable(db.Cars.AsNoTracking())
                .Where(c => savedIds.Contains(c.Id))
                .Include(c => c.Photos).Include(c => c.Seller)
                .AsSplitQuery()
                .ToListAsync())
            .OrderBy(c => savedIds.IndexOf(c.Id)).ToList();

        var model = new MyAccountViewModel
        {
            Tab = tab,
            Customer = customer,
            Profile = profileForm ?? new CustomerProfileViewModel
            {
                FullName = customer.FullName, Phone = customer.PhoneNumber ?? "", WhatsApp = customer.WhatsApp,
                Address = customer.Address, City = customer.City, Postcode = customer.Postcode,
            },
            Password = passwordForm ?? new CustomerPasswordViewModel(),
            SavedCars = savedCars,
            Enquiries = await db.Enquiries.AsNoTracking()
                .Where(e => e.CustomerId == customer.Id)
                .OrderByDescending(e => e.CreatedAt).Take(50)
                .Include(e => e.Car)
                .ToListAsync(),
        };
        model.Profile.Email = customer.Email;
        ViewData["Title"] = "My account";
        ViewData["NoIndex"] = true;
        return View("Index", model);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>The heart button on car cards and car pages.</summary>
[Route("saved")]
public class SavedCarsController(AppDbContext db, CurrentCustomer current, CurrentUser staff) : Controller
{
    // POST /saved/5/toggle  -> { saved: true, count: 3 }  (401 with a sign-in link when not signed in as a customer)
    [HttpPost("{carId:int}/toggle")]
    public async Task<IActionResult> Toggle(int carId)
    {
        if (staff.IsStaff)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Staff logins can't save cars. Sign out and use a customer account." });
        if (current.Id is not int customerId)
        {
            var back = Uri.TryCreate(Request.Headers.Referer.ToString(), UriKind.Absolute, out var u) ? u.PathAndQuery : "/cars";
            return Unauthorized(new { login = "/Identity/Account/Login?ReturnUrl=" + Uri.EscapeDataString(back) });
        }

        var existing = await db.SavedCars.FirstOrDefaultAsync(s => s.CustomerId == customerId && s.CarId == carId);
        bool saved;
        if (existing is not null)
        {
            db.SavedCars.Remove(existing);
            saved = false;
        }
        else
        {
            var listed = await CarQuery.Viewable(db.Cars).AnyAsync(c => c.Id == carId);
            if (!listed)
                return NotFound();
            db.SavedCars.Add(new SavedCar { CustomerId = customerId, CarId = carId });
            saved = true;
        }
        await db.SaveChangesAsync();
        var count = await db.SavedCars.CountAsync(s => s.CustomerId == customerId);
        return Json(new { saved, count });
    }
}
