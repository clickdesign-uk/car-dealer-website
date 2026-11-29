using CarDealer.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<CarPhoto> CarPhotos => Set<CarPhoto>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
            e.HasIndex(c => c.Status);
            e.HasIndex(c => c.Make);
            e.HasIndex(c => c.Price);

            e.HasMany(c => c.Photos)
             .WithOne(p => p.Car)
             .HasForeignKey(p => p.CarId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CarPhoto>(e =>
        {
            e.HasIndex(p => new { p.CarId, p.SortOrder });
        });

        modelBuilder.Entity<AdminUser>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Enquiry>(e =>
        {
            e.Property(x => x.Message).HasColumnType("text");
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.Handled);
            // Deleting a car keeps its enquiries (CarTitle still says which car it was).
            e.HasOne(x => x.Car).WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
