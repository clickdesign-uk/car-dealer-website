// Scaffolded from ASP.NET Core Identity (Account.Login) and customised for this site:
// one sign-in page for administrators, staff, marketplace sellers and customers.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _db;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, AppDbContext db, ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _db = db;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        /// <summary>True when the address points into the admin (the page is then worded as the staff sign-in).</summary>
        public bool ForAdmin => ReturnUrl?.StartsWith("/admin", StringComparison.OrdinalIgnoreCase) == true;

        [TempData]
        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Please enter your email.")]
            [EmailAddress(ErrorMessage = "Please enter a valid email.")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Please enter your password.")]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [Display(Name = "Keep me signed in")]
            public bool RememberMe { get; set; } = true;
        }

        public async Task<IActionResult> OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
                ModelState.AddModelError(string.Empty, ErrorMessage);

            ReturnUrl = returnUrl;
            if (_signInManager.IsSignedIn(User))
                return LocalRedirect(Destination(User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Staff), returnUrl));

            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            Input = new InputModel();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            if (!ModelState.IsValid)
                return Page();

            var user = await _userManager.FindByEmailAsync(Input.Email.Trim());
            if (user is not null && !user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "This account has been deactivated. Please contact us if you think this is a mistake.");
                return Page();
            }
            if (user?.SellerId is int sellerId && await _db.Sellers.AnyAsync(s => s.Id == sellerId && s.Status == SellerStatus.Suspended))
            {
                ModelState.AddModelError(string.Empty, "This account has been suspended. Please contact us.");
                return Page();
            }

            // Wrong passwords count towards a 15-minute lockout after 5 attempts.
            var result = user is null
                ? Microsoft.AspNetCore.Identity.SignInResult.Failed
                : await _signInManager.PasswordSignInAsync(user, Input.Password, Input.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                user!.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);
                var isStaff = await _userManager.IsInRoleAsync(user, AppRoles.Admin) || await _userManager.IsInRoleAsync(user, AppRoles.Staff);
                _logger.LogInformation("User {UserId} signed in ({Kind})", user.Id, isStaff ? "staff" : "customer");
                return LocalRedirect(Destination(isStaff, returnUrl));
            }
            if (result.IsLockedOut)
            {
                _logger.LogWarning("User {UserId} locked out after failed sign-ins", user?.Id);
                return RedirectToPage("./Lockout");
            }

            _logger.LogWarning("Failed sign-in attempt");
            ModelState.AddModelError(string.Empty, "Email or password is incorrect.");
            Input.Password = "";
            return Page();
        }

        /// <summary>Staff go to the admin (or the admin page they asked for); customers go back to the website.</summary>
        private string Destination(bool isStaff, string returnUrl)
        {
            var local = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && !returnUrl.StartsWith("/Identity", StringComparison.OrdinalIgnoreCase);
            var intoAdmin = local && returnUrl.StartsWith("/admin", StringComparison.OrdinalIgnoreCase);
            if (isStaff)
                return intoAdmin ? returnUrl : "/admin";
            return local && !intoAdmin ? returnUrl : "/my-account";
        }
    }
}
