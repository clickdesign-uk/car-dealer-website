// Scaffolded from ASP.NET Core Identity (Account.Register) and customised for this site:
// public sign-up for customers (saved cars, My account). Staff logins are added in the admin.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace CarDealer.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Please enter your name.")]
            [StringLength(100)]
            [Display(Name = "Full name")]
            public string FullName { get; set; }

            [Required(ErrorMessage = "Please enter your email.")]
            [EmailAddress(ErrorMessage = "Please enter a valid email.")]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Please enter your phone number.")]
            [Phone(ErrorMessage = "Please enter a valid phone number.")]
            [StringLength(30)]
            [Display(Name = "Phone number")]
            public string PhoneNumber { get; set; }

            [Required(ErrorMessage = "Please choose a password.")]
            [StringLength(100, ErrorMessage = "Use at least {2} characters.", MinimumLength = AppRoles.MinCustomerPasswordLength)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The passwords don't match.")]
            public string ConfirmPassword { get; set; }
        }

        public IActionResult OnGet(string returnUrl = null)
        {
            if (_signInManager.IsSignedIn(User))
                return LocalRedirect("/my-account");
            ReturnUrl = returnUrl;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            if (!ModelState.IsValid)
                return Page();

            var email = Input.Email.Trim().ToLowerInvariant();
            if (await _userManager.FindByEmailAsync(email) is not null)
            {
                ModelState.AddModelError("Input.Email", "An account with this email already exists. Try signing in instead.");
                return Page();
            }

            var user = CreateUser();
            user.FullName = Input.FullName.Trim();
            user.PhoneNumber = Input.PhoneNumber.Trim();
            user.LastLoginAt = DateTime.UtcNow;
            await _userStore.SetUserNameAsync(user, email, CancellationToken.None);
            await _emailStore.SetEmailAsync(user, email, CancellationToken.None);
            var result = await _userManager.CreateAsync(user, Input.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, AppRoles.Customer);
                _logger.LogInformation("Customer {UserId} created an account", user.Id);

                await _signInManager.SignInAsync(user, isPersistent: true);
                TempData["Message"] = $"Welcome, {user.FullName}! Your account is ready. Tap the heart on any car to save it.";
                var back = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                           && !returnUrl.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)
                           && !returnUrl.StartsWith("/Identity", StringComparison.OrdinalIgnoreCase);
                return LocalRedirect(back ? returnUrl : "/my-account");
            }
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            // If we got this far, something failed, redisplay form
            return Page();
        }

        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}
