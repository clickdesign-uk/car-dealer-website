using CarDealer.Web.Models;
using CarDealer.Web.Services;

namespace CarDealer.Web.Data;

/// <summary>Sample cars so the site isn't empty while developing, and for the demo site.</summary>
public static class SeedData
{
    /// <param name="photos">When given, each sample car also gets two illustrated pictures.</param>
    public static void AddSampleCars(AppDbContext db, PhotoStorage? photos = null)
    {
        if (db.Cars.Any())
        {
            // Example cars from an older version: use the current default pictures.
            if (photos is not null)
            {
                foreach (var car in db.Cars.Where(c => c.IsSample).Select(c => new { c.Id, c.Colour }).ToList())
                {
                    for (var i = 0; i < 2; i++)
                    {
                        if (File.Exists(Path.Combine(photos.CarFolder(car.Id), $"sample-{car.Id + i + 1}.svg")))
                            SampleCarPictures.Write(photos.CarFolder(car.Id), car.Colour, car.Id + i);
                    }
                }
            }
            return;
        }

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
            },
            new Car
            {
                Make = "Kia", Model = "Sportage", Variant = "1.6 T-GDi 2", Year = 2022,
                Price = 21995, Mileage = 15400, FuelType = FuelType.Petrol, Transmission = Transmission.Manual,
                BodyType = BodyType.SUV, Colour = "Green", EngineSizeCc = 1598, Doors = 5, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, Featured = true, CreatedAt = now.AddDays(-2).AddHours(-3),
                Description = "Balance of Kia's 7-year warranty, reversing camera, wireless phone charging."
            },
            new Car
            {
                Make = "Audi", Model = "A3", Variant = "Sportback 35 TFSI S line", Year = 2020,
                Price = 18750, Mileage = 29800, FuelType = FuelType.Petrol, Transmission = Transmission.Automatic,
                BodyType = BodyType.Hatchback, Colour = "Grey", EngineSizeCc = 1498, Doors = 5, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, CreatedAt = now.AddDays(-7),
                Description = "Virtual cockpit, LED headlights, Audi service history."
            },
            new Car
            {
                Make = "Tesla", Model = "Model 3", Variant = "Long Range AWD", Year = 2021,
                Price = 24995, Mileage = 34100, FuelType = FuelType.Electric, Transmission = Transmission.Automatic,
                BodyType = BodyType.Saloon, Colour = "White", Doors = 4, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, Featured = true, CreatedAt = now.AddDays(-3).AddHours(-5),
                Description = "Around 360 miles range (WLTP), Autopilot, glass roof, free supercharger connector."
            },
            new Car
            {
                Make = "Skoda", Model = "Octavia", Variant = "Estate 2.0 TDI SE L", Year = 2019,
                Price = 13495, Mileage = 61800, FuelType = FuelType.Diesel, Transmission = Transmission.Automatic,
                BodyType = BodyType.Estate, Colour = "Blue", EngineSizeCc = 1968, Doors = 5, Seats = 5,
                PreviousOwners = 2, UlezCompliant = true, CreatedAt = now.AddDays(-8),
                Description = "Huge boot, Euro 6 diesel, heated seats, full service history."
            },
            new Car
            {
                Make = "Hyundai", Model = "i10", Variant = "1.0 SE Connect", Year = 2021,
                Price = 9250, Mileage = 12900, FuelType = FuelType.Petrol, Transmission = Transmission.Manual,
                BodyType = BodyType.Hatchback, Colour = "Orange", EngineSizeCc = 998, Doors = 5, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, CreatedAt = now.AddDays(-9),
                Description = "Low mileage city car, Apple CarPlay, cheap to run and insure."
            },
            new Car
            {
                Make = "Mercedes-Benz", Model = "C-Class", Variant = "C300e AMG Line", Year = 2021,
                Price = 26495, Mileage = 27300, FuelType = FuelType.PluginHybrid, Transmission = Transmission.Automatic,
                BodyType = BodyType.Saloon, Colour = "Black", EngineSizeCc = 1991, Doors = 4, Seats = 5,
                PreviousOwners = 1, UlezCompliant = true, CreatedAt = now.AddDays(-10),
                Description = "Plug-in hybrid with around 30 miles electric range, leather, Burmester sound."
            });

        foreach (var entry in db.ChangeTracker.Entries<Car>().Where(e => e.State == Microsoft.EntityFrameworkCore.EntityState.Added))
            entry.Entity.IsSample = true;
        db.SaveChanges();

        if (photos is null)
            return;
        foreach (var car in db.Cars.Where(c => !c.Photos.Any()).ToList())
        {
            var folder = photos.CarFolder(car.Id);
            for (var i = 0; i < 2; i++)
            {
                var fileName = SampleCarPictures.Write(folder, car.Colour, car.Id + i);
                db.CarPhotos.Add(new CarPhoto { CarId = car.Id, FileName = fileName, SortOrder = i });
            }
        }
        db.SaveChanges();
    }

    /// <summary>
    /// Marketplace only: a few sample dealers and a private seller, with some of the sample cars given to them,
    /// so the marketplace pages have something to show. Does nothing once any seller exists.
    /// </summary>
    public static void AddSampleSellers(AppDbContext db)
    {
        if (db.Sellers.Any())
            return;

        var now = DateTime.UtcNow;
        var northside = new Seller
        {
            Type = SellerType.Dealer, Status = SellerStatus.Approved, Name = "Northside Motors", Slug = "northside-motors",
            Email = "sales@northside.example", Phone = "01204 000001", Address = "1 Example Road\nBolton", Postcode = "BL1 1AA",
            OpeningHours = "Mon-Fri 9am-6pm | Sat 9am-5pm | Sun closed",
            About = "Family-run dealer specialising in quality small cars. Sample data - not a real business.",
            CreatedAt = now, ApprovedAt = now,
        };
        var valley = new Seller
        {
            Type = SellerType.Dealer, Status = SellerStatus.Approved, Name = "Valley Car Sales", Slug = "valley-car-sales",
            Email = "hello@valley.example", Phone = "01204 000002", Address = "2 Sample Street\nBolton", Postcode = "BL3 2BB",
            OpeningHours = "Mon-Sat 9am-6pm | Sun 10am-4pm",
            About = "SUVs, estates and family cars. Sample data - not a real business.",
            CreatedAt = now, ApprovedAt = now,
        };
        var privateSeller = new Seller
        {
            Type = SellerType.Private, Status = SellerStatus.Approved, Name = "Sam", Slug = "sam",
            Email = "sam@private.example", ShowPhone = false, Postcode = "BL5 3CC", CreatedAt = now, ApprovedAt = now,
        };
        db.Sellers.AddRange(northside, valley, privateSeller);
        db.SaveChanges();

        // Share out the site's own sample cars, leaving a few as the owner's stock.
        var cars = db.Cars.Where(c => c.SellerId == null).OrderBy(c => c.Id).ToList();
        for (var i = 0; i < cars.Count; i++)
        {
            cars[i].SellerId = (i % 4) switch
            {
                1 => northside.Id,
                2 => valley.Id,
                3 when i == 3 => privateSeller.Id,
                3 => northside.Id,
                _ => null,
            };
        }
        db.SaveChanges();
    }

    /// <summary>
    /// Removes the example cars (and their photos and enquiries) and the sample sellers - used when a beta
    /// preview goes live. Real cars and sellers are never touched.
    /// </summary>
    public static int RemoveSampleData(AppDbContext db, PhotoStorage photos)
    {
        var cars = db.Cars.Where(c => c.IsSample).ToList();
        if (cars.Count == 0)
            return 0;

        var ids = cars.Select(c => c.Id).ToList();
        db.Enquiries.RemoveRange(db.Enquiries.Where(e => e.CarId != null && ids.Contains(e.CarId.Value)));
        db.CarPhotos.RemoveRange(db.CarPhotos.Where(p => ids.Contains(p.CarId)));
        db.Cars.RemoveRange(cars);
        db.SaveChanges();
        foreach (var id in ids)
            photos.DeleteAll(id);

        // Sample sellers use made-up ".example" email addresses and have no login.
        var sampleSellers = db.Sellers
            .Where(s => s.Email.EndsWith(".example") && !s.Cars.Any() && !db.Users.Any(u => u.SellerId == s.Id))
            .ToList();
        db.Sellers.RemoveRange(sampleSellers);
        db.SaveChanges();
        return cars.Count;
    }
}
