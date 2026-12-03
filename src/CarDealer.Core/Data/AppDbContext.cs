using CarDealer.Core.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Core.Data;

/// <summary>
/// The website's database: cars, sellers, enquiries and content, plus the ASP.NET Core Identity tables
/// (AspNetUsers, AspNetRoles...) for administrators, staff and customers.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>(options)
{
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<CarPhoto> CarPhotos => Set<CarPhoto>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<Seller> Sellers => Set<Seller>();
    public DbSet<CarBrand> CarBrands => Set<CarBrand>();
    public DbSet<CarModel> CarModels => Set<CarModel>();
    public DbSet<CarVariant> CarVariants => Set<CarVariant>();
    public DbSet<SavedCar> SavedCars => Set<SavedCar>();
    public DbSet<Feature> Features => Set<Feature>();
    public DbSet<CarFeature> CarFeatures => Set<CarFeature>();
    public DbSet<Testimonial> Testimonials => Set<Testimonial>();
    public DbSet<EnquiryNote> EnquiryNotes => Set<EnquiryNote>();
    public DbSet<SiteSettings> SiteSettings => Set<SiteSettings>();

    /// <summary>Logins with any of the given roles.</summary>
    public IQueryable<ApplicationUser> UsersInRoles(params string[] roles) =>
        Users.Where(u => UserRoles.Any(ur => ur.UserId == u.Id && Roles.Any(r => r.Id == ur.RoleId && roles.Contains(r.Name!))));

    /// <summary>Administrators and staff (the dealer's own, and marketplace sellers' logins).</summary>
    public IQueryable<ApplicationUser> StaffUsers() => UsersInRoles(AppRoles.Admin, AppRoles.Staff);

    /// <summary>Members of the public with an account.</summary>
    public IQueryable<ApplicationUser> CustomerUsers() => UsersInRoles(AppRoles.Customer);

    /// <summary>Logins that are administrators.</summary>
    public IQueryable<ApplicationUser> AdminUsers() => UsersInRoles(AppRoles.Admin);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite (used by the automated tests) can't sort, sum or compare decimal columns, so prices are stored as
        // numbers there. MySQL (the real database) keeps exact decimals.
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // Identity tables

        modelBuilder.Entity<ApplicationUser>(e =>
        {
            e.HasIndex(u => u.CreatedAt);
            // A seller's logins go when the seller is deleted.
            e.HasOne(u => u.Seller).WithMany().HasForeignKey(u => u.SellerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CarBrand>().HasIndex(b => b.Name).IsUnique();
        modelBuilder.Entity<CarModel>(e =>
        {
            e.HasIndex(m => new { m.BrandId, m.Name }).IsUnique();
            e.HasOne(m => m.Brand).WithMany(b => b.Models).HasForeignKey(m => m.BrandId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CarVariant>(e =>
        {
            e.HasIndex(v => new { v.ModelId, v.Name }).IsUnique();
            e.HasOne(v => v.Model).WithMany(m => m.Variants).HasForeignKey(v => v.ModelId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SavedCar>(e =>
        {
            e.HasKey(s => new { s.CustomerId, s.CarId });
            e.HasOne(s => s.Customer).WithMany(c => c.SavedCars).HasForeignKey(s => s.CustomerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.Car).WithMany().HasForeignKey(s => s.CarId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Feature>(e =>
        {
            e.Property(f => f.Group).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(f => f.Name).IsUnique();
            e.HasIndex(f => f.SortOrder);
        });

        modelBuilder.Entity<CarFeature>(e =>
        {
            e.HasKey(cf => new { cf.CarId, cf.FeatureId });
            e.HasOne(cf => cf.Car).WithMany(c => c.Features).HasForeignKey(cf => cf.CarId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(cf => cf.Feature).WithMany(f => f.Cars).HasForeignKey(cf => cf.FeatureId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Testimonial>(e =>
        {
            e.Property(t => t.Content).HasColumnType("text");
            e.HasIndex(t => t.SortOrder);
        });

        modelBuilder.Entity<EnquiryNote>(e =>
        {
            e.Property(n => n.Note).HasColumnType("text");
            e.HasOne(n => n.Enquiry).WithMany(q => q.Notes).HasForeignKey(n => n.EnquiryId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SiteSettings>(e =>
        {
            e.Property(s => s.AboutText).HasColumnType("text");
            e.Property(s => s.AboutHighlights).HasColumnType("text");
        });

        modelBuilder.Entity<Car>(e =>
        {
            e.Property(c => c.Price).HasPrecision(10, 2);
            e.Property(c => c.Description).HasColumnType("text");

            // Store enums as readable text ("Petrol") rather than numbers.
            e.Property(c => c.FuelType).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Transmission).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.BodyType).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

            e.HasIndex(c => c.Registration).IsUnique();
            e.Property(c => c.IsActive).HasDefaultValue(true).HasSentinel(true);
            e.HasIndex(c => c.Status);
            e.HasIndex(c => c.Make);
            e.HasIndex(c => c.Price);

            e.HasMany(c => c.Photos)
             .WithOne(p => p.Car)
             .HasForeignKey(p => p.CarId)
             .OnDelete(DeleteBehavior.Cascade);

            e.Property(c => c.SoldPrice).HasPrecision(10, 2);
            e.Property(c => c.CommissionAmount).HasPrecision(10, 2);
            e.HasIndex(c => c.SoldAt);
            // A seller can't be deleted while they still have cars.
            e.HasOne(c => c.Seller).WithMany(s => s.Cars).HasForeignKey(c => c.SellerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Seller>(e =>
        {
            e.Property(s => s.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(s => s.CommissionPercent).HasPrecision(5, 2);
            e.Property(s => s.About).HasColumnType("text");
            e.HasIndex(s => s.Slug).IsUnique();
            e.HasIndex(s => s.Status);
        });

        modelBuilder.Entity<CarPhoto>(e =>
        {
            e.HasIndex(p => new { p.CarId, p.SortOrder });
        });

        modelBuilder.Entity<Enquiry>(e =>
        {
            e.Property(x => x.Message).HasColumnType("text");
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.Handled);
            // Deleting a car keeps its enquiries (CarTitle still says which car it was).
            e.HasOne(x => x.Car).WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Status);
            // Deleting a customer's account keeps their enquiries for the dealer.
            e.HasOne(x => x.Customer).WithMany(c => c.Enquiries).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
