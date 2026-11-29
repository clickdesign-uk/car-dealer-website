using CarDealer.Web.Models;

namespace CarDealer.Web.Data;

/// <summary>Sample cars so the site isn't empty while developing. Only runs in Development.</summary>
public static class SeedData
{
    public static void AddSampleCars(AppDbContext db)
    {
        if (db.Cars.Any())
            return;

        var now = DateTime.UtcNow;
        db.Cars.AddRange(
            new Car
            {
                Make = "Ford", Model = "Fiesta", Variant = "1.0 EcoBoost Titanium", Year = 2019,
                Price = 9495, Mileage = 32150, FuelType = FuelType.Petrol, Transmission = Transmission.Manual,
                BodyType = BodyType.Hatchback, Colour = "Blue", EngineSizeCc = 999, Doors = 5, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, Featured = true, CreatedAt = now.AddDays(-1),
                Description = "Full service history, two keys, 12 months MOT.\nSat nav, Bluetooth, cruise control."
            },
            new Car
            {
                Make = "Volkswagen", Model = "Golf", Variant = "1.5 TSI Life", Year = 2021,
                Price = 15995, Mileage = 24800, FuelType = FuelType.Petrol, Transmission = Transmission.Manual,
                BodyType = BodyType.Hatchback, Colour = "Grey", EngineSizeCc = 1498, Doors = 5, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, CreatedAt = now.AddDays(-2),
                Description = "One owner from new, main dealer history. Digital cockpit, adaptive cruise."
            },
            new Car
            {
                Make = "Nissan", Model = "Qashqai", Variant = "1.3 DIG-T N-Connecta", Year = 2020,
                Price = 14250, Mileage = 38900, FuelType = FuelType.Petrol, Transmission = Transmission.Automatic,
                BodyType = BodyType.SUV, Colour = "White", EngineSizeCc = 1332, Doors = 5, Seats = 5,
                PreviousOwners = 2, UlezCompliant = true, CreatedAt = now.AddDays(-3),
                Description = "Panoramic roof, 360 camera, Apple CarPlay and Android Auto."
            },
            new Car
            {
                Make = "Toyota", Model = "Yaris", Variant = "1.5 Hybrid Design", Year = 2021,
                Price = 13750, Mileage = 18400, FuelType = FuelType.Hybrid, Transmission = Transmission.Automatic,
                BodyType = BodyType.Hatchback, Colour = "Red", EngineSizeCc = 1490, Doors = 5, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, CreatedAt = now.AddDays(-4),
                Description = "Low running costs, Toyota warranty remaining."
            },
            new Car
            {
                Make = "BMW", Model = "3 Series", Variant = "320d M Sport", Year = 2018,
                Price = 16495, Mileage = 54300, FuelType = FuelType.Diesel, Transmission = Transmission.Automatic,
                BodyType = BodyType.Saloon, Colour = "Black", EngineSizeCc = 1995, Doors = 4, Seats = 5,
                PreviousOwners = 2, UlezCompliant = true, CreatedAt = now.AddDays(-5),
                Description = "Euro 6 diesel, heated leather seats, full BMW service history."
            },
            new Car
            {
                Make = "Vauxhall", Model = "Corsa", Variant = "1.2 SE", Year = 2016,
                Price = 5295, Mileage = 61200, FuelType = FuelType.Petrol, Transmission = Transmission.Manual,
                BodyType = BodyType.Hatchback, Colour = "Silver", EngineSizeCc = 1229, Doors = 3, Seats = 5,
                PreviousOwners = 3, UlezCompliant = true, Status = CarStatus.Reserved, CreatedAt = now.AddDays(-6),
                Description = "Ideal first car, cheap to insure."
            });

        db.SaveChanges();
    }
}
