using System.Net;
using System.Net.Http.Json;
using CarDealer.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Tests;

/// <summary>
/// Checks the whole website end to end, the way people use it: browsing, customer accounts (ASP.NET Core Identity),
/// saved cars and enquiries, the admin with its Admin / Staff roles, website settings, features, reviews,
/// enquiry handling, lists and photo ordering. Runs against an in-memory copy of the site (see <see cref="TestWebsite"/>).
/// </summary>
public class WebsiteFunctionalityTests(TestWebsite site) : IClassFixture<TestWebsite>
{
    private const string CustomerPassword = "customer-pass-123";
    private const string StaffPassword = "staff-password-123";

    // ---------------------------------------------------------------- public website

    [Theory]
    [InlineData("/")]
    [InlineData("/cars")]
    [InlineData("/cars?Sort=price-asc")]
    [InlineData("/contact")]
    [InlineData("/Home/Privacy")]
    [InlineData("/sitemap.xml")]
    [InlineData("/robots.txt")]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task Public_pages_load(string url)
    {
        var response = await site.NewVisitor().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Car_pages_show_the_car_with_save_and_share_buttons()
    {
        var car = await site.ListedCarAsync();
        var html = await TestWebsite.PageAsync(site.NewVisitor(), $"/cars/{car.Id}/{car.Slug}");

        Assert.Contains(car.Make, html);
        Assert.Contains($"data-car-id=\"{car.Id}\"", html);
        Assert.Contains("data-share-url", html);
    }

    // ---------------------------------------------------------------- sign in and roles (Identity)

    [Fact]
    public async Task Admin_pages_ask_visitors_to_sign_in()
    {
        var response = await site.NewVisitor().GetAsync("/admin/cars");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Identity/Account/Login", TestWebsite.Where(response));
    }

    [Fact]
    public async Task Old_admin_login_address_goes_to_the_identity_login()
    {
        var response = await site.NewVisitor().GetAsync("/admin/login");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Identity/Account/Login", TestWebsite.Where(response));
    }

    [Fact]
    public async Task The_first_administrator_is_created_from_configuration_and_lands_in_the_admin()
    {
        Assert.True(await site.IsInRoleAsync(TestWebsite.AdminEmail, AppRoles.Admin));

        var client = site.NewVisitor();
        var response = await TestWebsite.SignInAsync(client, TestWebsite.AdminEmail, site.AdminPassword);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/admin", TestWebsite.Where(response));
    }

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/cars")]
    [InlineData("/admin/cars/new")]
    [InlineData("/admin/cars?sort=price&pageSize=10")]
    [InlineData("/admin/enquiries")]
    [InlineData("/admin/enquiries?status=all&sort=oldest")]
    [InlineData("/admin/customers")]
    [InlineData("/admin/features")]
    [InlineData("/admin/reviews")]
    [InlineData("/admin/settings")]
    [InlineData("/admin/about")]
    [InlineData("/admin/brands")]
    [InlineData("/admin/models")]
    [InlineData("/admin/variants")]
    [InlineData("/admin/branding")]
    [InlineData("/admin/users")]
    [InlineData("/admin/import")]
    [InlineData("/admin/account/password")]
    public async Task Administrators_can_open_every_admin_page(string url)
    {
        var admin = await site.SignedInAdminAsync();
        var response = await admin.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_passwords_are_rejected_and_lock_the_account_after_five_tries()
    {
        var email = TestWebsite.Unique("lockout");
        await site.CreateUserAsync(email, CustomerPassword, AppRoles.Customer);
        var client = site.NewVisitor();

        var first = await TestWebsite.SignInAsync(client, email, "not-the-password");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode); // the form again, with an error
        Assert.Contains("Email or password is incorrect", await first.Content.ReadAsStringAsync());

        HttpResponseMessage last = first;
        for (var i = 0; i < 4; i++)
            last = await TestWebsite.SignInAsync(client, email, "not-the-password");

        Assert.Equal(HttpStatusCode.Redirect, last.StatusCode);
        Assert.Contains("Lockout", TestWebsite.Where(last));
    }

    // ---------------------------------------------------------------- customers

    [Fact]
    public async Task Customers_can_register_save_cars_and_see_their_enquiries()
    {
        var email = TestWebsite.Unique("buyer");
        var client = site.NewVisitor();

        // Register (Identity scaffolded page): signed in straight away with the Customer role.
        var registered = await TestWebsite.PostFormAsync(client, "/Identity/Account/Register", "/Identity/Account/Register", new()
        {
            ["Input.FullName"] = "Jo Buyer",
            ["Input.Email"] = email,
            ["Input.PhoneNumber"] = "07700 900123",
            ["Input.Password"] = CustomerPassword,
            ["Input.ConfirmPassword"] = CustomerPassword,
        });
        Assert.Equal(HttpStatusCode.Redirect, registered.StatusCode);
        Assert.Equal("/my-account", TestWebsite.Where(registered));
        Assert.True(await site.IsInRoleAsync(email, AppRoles.Customer));
        Assert.False(await site.IsInRoleAsync(email, AppRoles.Staff));

        // Save a car with the heart button.
        var car = await site.ListedCarAsync();
        var saved = await TestWebsite.PostJsonAsync(client, "/cars", $"/saved/{car.Id}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.True((await saved.Content.ReadFromJsonAsync<SavedResult>())!.Saved);

        // The enquiry form is filled in for them, and the enquiry is linked to their account.
        var contactPage = await TestWebsite.PageAsync(client, $"/contact?carId={car.Id}");
        Assert.Contains("value=\"Jo Buyer\"", contactPage);
        var sent = await TestWebsite.PostFormAsync(client, $"/contact?carId={car.Id}", "/contact", new()
        {
            ["CarId"] = car.Id.ToString(),
            ["Name"] = "Jo Buyer",
            ["Email"] = email,
            ["Phone"] = "07700 900123",
            ["Message"] = "Is this car still available?",
            ["Website"] = "",
        });
        Assert.Equal(HttpStatusCode.Redirect, sent.StatusCode);

        var enquiry = await site.WithDbAsync(db => db.Enquiries.Include(e => e.Customer).SingleAsync(e => e.Email == email));
        Assert.Equal(email, enquiry.Customer!.Email);
        Assert.Equal(EnquiryStatus.New, enquiry.Status);

        // My account shows both.
        var savedPage = await TestWebsite.PageAsync(client, "/my-account/saved");
        Assert.Contains($"data-car-id=\"{car.Id}\"", savedPage);
        var enquiriesPage = await TestWebsite.PageAsync(client, "/my-account/enquiries");
        Assert.Contains("Is this car still available?", enquiriesPage);

        // Pressing the heart again removes it.
        var unsaved = await TestWebsite.PostJsonAsync(client, "/cars", $"/saved/{car.Id}/toggle", null);
        Assert.False((await unsaved.Content.ReadFromJsonAsync<SavedResult>())!.Saved);
    }

    [Fact]
    public async Task Visitors_must_sign_in_to_save_cars_or_open_my_account()
    {
        var client = site.NewVisitor();
        var car = await site.ListedCarAsync();

        var save = await TestWebsite.PostJsonAsync(client, "/cars", $"/saved/{car.Id}/toggle", null);
        Assert.Equal(HttpStatusCode.Unauthorized, save.StatusCode);

        var account = await client.GetAsync("/my-account");
        Assert.Equal(HttpStatusCode.Redirect, account.StatusCode);
        Assert.StartsWith("/Identity/Account/Login", TestWebsite.Where(account));
    }

    [Fact]
    public async Task Customers_can_never_open_the_admin()
    {
        var email = TestWebsite.Unique("nosy");
        await site.CreateUserAsync(email, CustomerPassword, AppRoles.Customer);
        var customer = await site.SignedInAsync(email, CustomerPassword);

        foreach (var url in new[] { "/admin", "/admin/cars", "/admin/customers", "/admin/settings" })
        {
            var response = await customer.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith("/Identity/Account/AccessDenied", TestWebsite.Where(response));
        }
    }

    [Fact]
    public async Task Customers_can_update_their_profile_and_password()
    {
        var email = TestWebsite.Unique("profile");
        await site.CreateUserAsync(email, CustomerPassword, AppRoles.Customer);
        var customer = await site.SignedInAsync(email, CustomerPassword);

        var profile = await TestWebsite.PostFormAsync(customer, "/my-account/profile", "/my-account/profile", new()
        {
            ["Profile.FullName"] = "Sam Changed",
            ["Profile.Phone"] = "07700 900999",
            ["Profile.Postcode"] = "bl1 1aa",
        });
        Assert.Equal(HttpStatusCode.Redirect, profile.StatusCode);
        var user = await site.WithDbAsync(db => db.Users.SingleAsync(u => u.Email == email));
        Assert.Equal("Sam Changed", user.FullName);
        Assert.Equal("BL1 1AA", user.Postcode);

        const string newPassword = "a-brand-new-password";
        var changed = await TestWebsite.PostFormAsync(customer, "/my-account/profile", "/my-account/password", new()
        {
            ["Password.CurrentPassword"] = CustomerPassword,
            ["Password.NewPassword"] = newPassword,
            ["Password.ConfirmPassword"] = newPassword,
        });
        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await TestWebsite.SignInAsync(site.NewVisitor(), email, newPassword)).StatusCode);
    }

    [Fact]
    public async Task Administrators_can_deactivate_a_customer_who_is_then_signed_out()
    {
        var email = TestWebsite.Unique("deactivate");
        var user = await site.CreateUserAsync(email, CustomerPassword, AppRoles.Customer);
        var customer = await site.SignedInAsync(email, CustomerPassword);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync("/my-account")).StatusCode);

        var admin = await site.SignedInAdminAsync();
        var response = await TestWebsite.PostFormAsync(admin, $"/admin/customers/{user.Id}", $"/admin/customers/{user.Id}/active",
            new() { ["active"] = "false" });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Signed out on their next page, and can't sign in again.
        Assert.Equal(HttpStatusCode.Redirect, (await customer.GetAsync("/my-account")).StatusCode);
        var again = await TestWebsite.SignInAsync(site.NewVisitor(), email, CustomerPassword);
        Assert.Contains("deactivated", await again.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Administrators_can_delete_a_customer_and_keep_their_enquiries()
    {
        var email = TestWebsite.Unique("delete");
        var user = await site.CreateUserAsync(email, CustomerPassword, AppRoles.Customer);
        await site.WithDbAsync(async db =>
        {
            db.Enquiries.Add(new Enquiry { Name = "To be kept", Email = email, Message = "Hello", CustomerId = user.Id });
            return await db.SaveChangesAsync();
        });

        var admin = await site.SignedInAdminAsync();
        var response = await TestWebsite.PostFormAsync(admin, "/admin/customers", $"/admin/customers/{user.Id}/delete", new());
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        Assert.False(await site.WithDbAsync(db => db.Users.AnyAsync(u => u.Id == user.Id)));
        var kept = await site.WithDbAsync(db => db.Enquiries.SingleAsync(e => e.Email == email));
        Assert.Null(kept.CustomerId);
    }

    // ---------------------------------------------------------------- staff and administrators

    [Fact]
    public async Task Administrators_add_staff_logins_with_a_role()
    {
        var admin = await site.SignedInAdminAsync();
        var email = TestWebsite.Unique("newstaff");

        var response = await TestWebsite.PostFormAsync(admin, "/admin/users", "/admin/users", new()
        {
            ["FullName"] = "New Staff",
            ["Email"] = email,
            ["Password"] = StaffPassword,
            ["IsAdmin"] = "false",
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(await site.IsInRoleAsync(email, AppRoles.Staff));
        Assert.False(await site.IsInRoleAsync(email, AppRoles.Admin));
        // The new login can sign in and lands in the admin.
        var signIn = await TestWebsite.SignInAsync(site.NewVisitor(), email, StaffPassword);
        Assert.Equal("/admin", TestWebsite.Where(signIn));
    }

    [Fact]
    public async Task Staff_can_work_with_cars_but_not_admin_only_pages_or_deleting()
    {
        var email = TestWebsite.Unique("staff");
        await site.CreateUserAsync(email, StaffPassword, AppRoles.Staff);
        var staff = await site.SignedInAsync(email, StaffPassword);

        foreach (var url in new[] { "/admin", "/admin/cars", "/admin/cars/new", "/admin/enquiries", "/admin/features", "/admin/customers" })
            Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync(url)).StatusCode);

        foreach (var url in new[] { "/admin/settings", "/admin/users", "/admin/reviews", "/admin/branding" })
        {
            var response = await staff.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith("/admin/dashboard", TestWebsite.Where(response));
        }

        // No sales figures on the dashboard.
        Assert.DoesNotContain("Total sales value", await TestWebsite.PageAsync(staff, "/admin"));

        // Deleting a car is for administrators only.
        var car = await site.ListedCarAsync();
        await TestWebsite.PostFormAsync(staff, $"/admin/cars/{car.Id}", $"/admin/cars/{car.Id}/delete", new());
        Assert.True(await site.WithDbAsync(db => db.Cars.AnyAsync(c => c.Id == car.Id)));

        // Staff logins can't save cars as a customer would.
        var save = await TestWebsite.PostJsonAsync(staff, "/cars", $"/saved/{car.Id}/toggle", null);
        Assert.Equal(HttpStatusCode.Forbidden, save.StatusCode);
    }

    [Fact]
    public async Task Administrators_see_sales_figures_on_the_dashboard()
    {
        var admin = await site.SignedInAdminAsync();
        var html = await TestWebsite.PageAsync(admin, "/admin");
        Assert.Contains("Total sales value", html);
        Assert.Contains("dashboard-data", html);
    }

    [Fact]
    public async Task Changing_a_role_applies_on_the_next_page()
    {
        var email = TestWebsite.Unique("promote");
        var user = await site.CreateUserAsync(email, StaffPassword, AppRoles.Staff);
        var staff = await site.SignedInAsync(email, StaffPassword);
        Assert.Equal(HttpStatusCode.Redirect, (await staff.GetAsync("/admin/settings")).StatusCode);

        var admin = await site.SignedInAdminAsync();
        await TestWebsite.PostFormAsync(admin, "/admin/users", $"/admin/users/{user.Id}/edit",
            new() { ["fullName"] = "Promoted", ["isAdmin"] = "true" });

        Assert.True(await site.IsInRoleAsync(email, AppRoles.Admin));
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/admin/settings")).StatusCode);
    }

    [Fact]
    public async Task Staff_can_change_their_own_password()
    {
        var email = TestWebsite.Unique("ownpassword");
        await site.CreateUserAsync(email, StaffPassword, AppRoles.Staff);
        var staff = await site.SignedInAsync(email, StaffPassword);
        const string newPassword = "another-long-password";

        var response = await TestWebsite.PostFormAsync(staff, "/admin/account/password", "/admin/account/password", new()
        {
            ["CurrentPassword"] = StaffPassword,
            ["NewPassword"] = newPassword,
            ["ConfirmPassword"] = newPassword,
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await TestWebsite.SignInAsync(site.NewVisitor(), email, newPassword)).StatusCode);
    }

    // ---------------------------------------------------------------- website content

    [Fact]
    public async Task Website_settings_change_the_site()
    {
        var admin = await site.SignedInAdminAsync();
        var response = await TestWebsite.PostFormAsync(admin, "/admin/settings", "/admin/settings", new()
        {
            ["Name"] = "Test Motors",
            ["BannerTitle"] = "Great cars in Testville",
            ["FacebookUrl"] = "https://facebook.com/testmotors",
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var visitor = site.NewVisitor();
        var home = await TestWebsite.PageAsync(visitor, "/");
        Assert.Contains("Test Motors", home);
        Assert.Contains("Great cars in Testville", home);
        Assert.Contains("https://facebook.com/testmotors", home);
    }

    [Fact]
    public async Task Website_settings_reject_unsafe_links()
    {
        var admin = await site.SignedInAdminAsync();
        var response = await TestWebsite.PostFormAsync(admin, "/admin/settings", "/admin/settings", new()
        {
            ["InstagramUrl"] = "javascript:alert(1)",
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // the form again, with the error
        Assert.Contains("https://", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Features_can_be_added_ticked_on_cars_and_shown_on_the_website()
    {
        var admin = await site.SignedInAdminAsync();
        var name = "Heated steering " + Guid.NewGuid().ToString("N")[..6];
        var response = await TestWebsite.PostFormAsync(admin, "/admin/features", "/admin/features/save", new()
        {
            ["id"] = "0", ["name"] = name, ["icon"] = "bi-snow", ["group"] = "Comfort", ["isActive"] = "true",
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(name, await TestWebsite.PageAsync(admin, "/admin/cars/new"));

        var car = await site.ListedCarAsync();
        await site.WithDbAsync(async db =>
        {
            var feature = await db.Features.SingleAsync(f => f.Name == name);
            db.CarFeatures.Add(new CarFeature { CarId = car.Id, FeatureId = feature.Id });
            return await db.SaveChangesAsync();
        });
        Assert.Contains(name, await TestWebsite.PageAsync(site.NewVisitor(), $"/cars/{car.Id}/{car.Slug}"));
    }

    [Fact]
    public async Task Features_can_be_put_in_order_by_dragging()
    {
        var admin = await site.SignedInAdminAsync();
        var firstTwo = await site.WithDbAsync(db => db.Features.OrderBy(f => f.SortOrder).ThenBy(f => f.Name).Select(f => f.Id).Take(2).ToListAsync());

        var response = await TestWebsite.PostJsonAsync(admin, "/admin/features", "/admin/features/order",
            new { ids = new[] { firstTwo[1], firstTwo[0] }, offset = 0 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var nowFirst = await site.WithDbAsync(db => db.Features.OrderBy(f => f.SortOrder).ThenBy(f => f.Name).Select(f => f.Id).FirstAsync());
        Assert.Equal(firstTwo[1], nowFirst);
    }

    [Fact]
    public async Task Reviews_added_in_the_admin_appear_on_the_home_page()
    {
        var admin = await site.SignedInAdminAsync();
        var text = "Brilliant service " + Guid.NewGuid().ToString("N")[..6];

        var response = await TestWebsite.PostFormAsync(admin, "/admin/reviews", "/admin/reviews/save", new()
        {
            ["id"] = "0", ["customerName"] = "Pat", ["customerTitle"] = "Bought a Golf", ["content"] = text, ["rating"] = "5", ["isActive"] = "true",
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        // Shown reviews: the newest is last in the display order, and the home page shows up to six.
        await site.WithDbAsync(async db =>
        {
            var review = await db.Testimonials.SingleAsync(t => t.Content == text);
            review.SortOrder = 0;
            return await db.SaveChangesAsync();
        });
        Assert.Contains(text, await TestWebsite.PageAsync(site.NewVisitor(), "/"));
    }

    // ---------------------------------------------------------------- enquiries, lists and photos

    [Fact]
    public async Task Enquiries_have_a_status_and_internal_notes()
    {
        var enquiryId = await site.WithDbAsync(async db =>
        {
            var e = new Enquiry { Name = "Status Test", Email = TestWebsite.Unique("status"), Message = "Can I test drive it?" };
            db.Enquiries.Add(e);
            await db.SaveChangesAsync();
            return e.Id;
        });
        var admin = await site.SignedInAdminAsync();
        Assert.Contains("Can I test drive it?", await TestWebsite.PageAsync(admin, $"/admin/enquiries/{enquiryId}"));

        await TestWebsite.PostFormAsync(admin, $"/admin/enquiries/{enquiryId}", $"/admin/enquiries/{enquiryId}/status", new() { ["status"] = "Interested" });
        await TestWebsite.PostFormAsync(admin, $"/admin/enquiries/{enquiryId}", $"/admin/enquiries/{enquiryId}/notes", new() { ["note"] = "Booked for Saturday." });

        var saved = await site.WithDbAsync(db => db.Enquiries.Include(e => e.Notes).SingleAsync(e => e.Id == enquiryId));
        Assert.Equal(EnquiryStatus.Interested, saved.Status);
        Assert.True(saved.Handled);
        Assert.Equal("Booked for Saturday.", Assert.Single(saved.Notes).Note);
    }

    [Fact]
    public async Task Admin_lists_search_sort_and_page()
    {
        var admin = await site.SignedInAdminAsync();
        var total = await site.WithDbAsync(db => db.Cars.CountAsync());

        var html = await TestWebsite.PageAsync(admin, "/admin/cars?sort=price&pageSize=10");
        Assert.Contains($"{total} car", html);
        if (total > 10)
            Assert.Contains("page=2", html);

        var car = await site.ListedCarAsync();
        var search = await TestWebsite.PageAsync(admin, "/admin/cars?search=" + Uri.EscapeDataString(car.Model));
        Assert.Contains(car.Model, search);
    }

    [Fact]
    public async Task Photos_can_be_put_in_order_by_dragging()
    {
        var car = await site.WithDbAsync(db => db.Cars.Include(c => c.Photos).FirstAsync(c => c.Photos.Count >= 2));
        var ids = car.Photos.OrderBy(p => p.SortOrder).Select(p => p.Id).Reverse().ToArray();
        var admin = await site.SignedInAdminAsync();

        var response = await TestWebsite.PostJsonAsync(admin, $"/admin/cars/{car.Id}", $"/admin/cars/{car.Id}/photos/order", new { ids });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = await site.WithDbAsync(db => db.CarPhotos.Where(p => p.CarId == car.Id).OrderBy(p => p.SortOrder).Select(p => p.Id).ToListAsync());
        Assert.Equal(ids, order);
    }

    private sealed record SavedResult(bool Saved, int Count);
}
