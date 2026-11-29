using System.Text.Json;
using CarDealer.Web.Models;
using CarDealer.Web.Services;
using CarDealer.Web.Services.VehicleData;
using SkiaSharp;
using Xunit;

namespace CarDealer.Tests;

public class StockCsvTests
{
    [Fact]
    public void Parses_quotes_commas_and_line_breaks()
    {
        var rows = StockCsv.ParseRows("a,b,c\r\n1,\"two, too\",\"say \"\"hi\"\"\nthere\"\n");
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { "1", "two, too", "say \"hi\"\nthere" }, rows[1]);
    }

    [Fact]
    public void Skips_excel_bom_and_blank_lines()
    {
        var rows = StockCsv.ParseRows("﻿Make,Model\n\nFord,Fiesta\n");
        Assert.Equal(2, rows.Count);
        Assert.Equal("Make", rows[0][0]);
    }

    [Fact]
    public void Reads_a_car_with_friendly_values()
    {
        var csv = "make,model,year,price,mileage,fuel type,transmission,status,ulez compliant,registration\n" +
                  "Ford,Fiesta,2019,\"£9,495\",\"32,150\",plug-in hybrid,automatic,reserved,yes,ab19 cde\n";
        var row = Assert.Single(StockCsv.Read(csv));
        Assert.Empty(row.Errors);
        var car = row.Car!;
        Assert.Equal(9495m, car.Price);
        Assert.Equal(32150, car.Mileage);
        Assert.Equal(FuelType.PluginHybrid, car.FuelType);
        Assert.Equal(Transmission.Automatic, car.Transmission);
        Assert.Equal(CarStatus.Reserved, car.Status);
        Assert.True(car.UlezCompliant);
        Assert.Equal("AB19CDE", car.Registration);
    }

    [Fact]
    public void Reports_bad_rows_with_line_numbers()
    {
        var csv = "Make,Model,Year,Price,Mileage,FuelType\nFord,Fiesta,old,9495,1000,Steam\n";
        var row = Assert.Single(StockCsv.Read(csv));
        Assert.Null(row.Car);
        Assert.Equal(2, row.LineNumber);
        Assert.Contains(row.Errors, e => e.Contains("Year"));
        Assert.Contains(row.Errors, e => e.Contains("FuelType"));
    }

    [Fact]
    public void Missing_required_column_is_reported()
    {
        var row = Assert.Single(StockCsv.Read("Make,Model,Year\nFord,Fiesta,2019\n"));
        Assert.Contains("Missing column", row.Errors[0]);
    }

    [Fact]
    public void Export_then_import_round_trips()
    {
        var original = new Car
        {
            Registration = "AB19CDE", Make = "Ford", Model = "Fiesta", Variant = "1.0, Titanium", Year = 2019,
            Price = 9495, Mileage = 32150, FuelType = FuelType.Diesel, Description = "Line one\nLine \"two\"",
        };
        var row = Assert.Single(StockCsv.Read(StockCsv.Export([original])));
        Assert.Empty(row.Errors);
        Assert.Equal("1.0, Titanium", row.Car!.Variant);
        Assert.Equal("Line one\nLine \"two\"", row.Car.Description);
        Assert.Equal(FuelType.Diesel, row.Car.FuelType);
    }

    [Theory]
    [InlineData("=SUM(A1)", "'=SUM(A1)")]
    [InlineData("-5", "-5")]
    [InlineData("a,b", "\"a,b\"")]
    public void Escape_is_spreadsheet_safe(string input, string expected) =>
        Assert.Equal(expected, StockCsv.Escape(input));
}

public class VehicleLookupTests
{
    [Theory]
    [InlineData("PETROL", FuelType.Petrol)]
    [InlineData("DIESEL", FuelType.Diesel)]
    [InlineData("ELECTRICITY", FuelType.Electric)]
    [InlineData("HYBRID ELECTRIC", FuelType.Hybrid)]
    [InlineData("ELECTRIC DIESEL", FuelType.Hybrid)]
    [InlineData("STEAM", FuelType.Other)]
    public void Maps_dvla_fuel_names(string dvla, FuelType expected) =>
        Assert.Equal(expected, VehicleLookupService.MapFuel(dvla));

    [Theory]
    [InlineData("FORD", "Ford")]
    [InlineData("MERCEDES-BENZ", "Mercedes-Benz")]
    [InlineData("BMW", "BMW")]
    [InlineData("LAND ROVER", "Land Rover")]
    public void Tidies_names(string input, string expected) =>
        Assert.Equal(expected, VehicleLookupService.TidyName(input));

    [Fact]
    public void Ulez_estimates()
    {
        Assert.True(VehicleLookupService.EstimateUlez(FuelType.Petrol, 2010, null));
        Assert.True(VehicleLookupService.EstimateUlez(FuelType.Diesel, 2018, null));
        Assert.False(VehicleLookupService.EstimateUlez(FuelType.Diesel, 2012, null));
        Assert.Null(VehicleLookupService.EstimateUlez(FuelType.Diesel, 2015, null));
        Assert.False(VehicleLookupService.EstimateUlez(FuelType.Diesel, 2016, "EURO 5"));
        Assert.True(VehicleLookupService.EstimateUlez(FuelType.Electric, null, null));
    }

    [Fact]
    public void Parses_mot_history()
    {
        const string json = """
        {
          "registration": "AB19CDE", "make": "FORD", "model": "FIESTA", "fuelType": "Petrol",
          "engineSize": "999", "firstUsedDate": "2019-03-01",
          "motTests": [
            { "completedDate": "2023-03-01T10:00:00.000Z", "testResult": "PASSED", "expiryDate": "2024-02-29",
              "odometerValue": "25000", "odometerUnit": "MI",
              "defects": [ { "text": "Tyre worn close to legal limit", "type": "ADVISORY", "dangerous": false } ] },
            { "completedDate": "2024-02-20T10:00:00.000Z", "testResult": "PASSED", "expiryDate": "2025-02-28",
              "odometerValue": 24000, "odometerUnit": "MI", "defects": [] },
            { "completedDate": "2022-03-01T10:00:00.000Z", "testResult": "FAILED", "odometerValue": "15000", "odometerUnit": "MI" }
          ]
        }
        """;
        using var doc = JsonDocument.Parse(json);
        var mot = MotHistory.Parse(doc.RootElement);

        Assert.Equal("FIESTA", mot.Model);
        Assert.Equal(999, mot.EngineSize);
        Assert.Equal(3, mot.Tests.Count);
        Assert.Equal(2024, mot.Latest!.CompletedDate!.Value.Year);          // newest first
        Assert.Equal(new DateOnly(2025, 2, 28), mot.CurrentExpiry);
        Assert.False(mot.Tests[2].Passed);
        Assert.True(mot.Tests[1].Defects[0].IsAdvisory);
        Assert.True(mot.MileageWentDown);                                     // 25,000 then 24,000
        Assert.Equal("24,000 miles", mot.Latest.OdometerText);
    }
}

public class ImageProcessorTests
{
    private static byte[] MakeImage(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
            canvas.Clear(SKColors.Red);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }

    [Fact]
    public void Shrinks_big_photos_and_saves_as_jpeg()
    {
        var output = ImageProcessor.ToWebJpeg(MakeImage(800, 400, SKEncodedImageFormat.Jpeg), maxSize: 200);
        Assert.NotNull(output);
        Assert.Equal(".jpg", PhotoStorage.DetectImageExtension(output));
        using var result = SKBitmap.Decode(output);
        Assert.Equal(200, result.Width);
        Assert.Equal(100, result.Height);
    }

    [Fact]
    public void Keeps_small_photos_at_their_size()
    {
        var output = ImageProcessor.ToWebJpeg(MakeImage(120, 80, SKEncodedImageFormat.Png));
        using var result = SKBitmap.Decode(output);
        Assert.Equal(120, result.Width);
        Assert.Equal(80, result.Height);
    }

    [Fact]
    public void Rejects_non_images() =>
        Assert.Null(ImageProcessor.ToWebJpeg("not an image at all"u8.ToArray()));
}

public class StructuredDataTests
{
    [Fact]
    public void Car_json_ld_has_price_and_cannot_break_out_of_script_tag()
    {
        var car = new Car { Id = 1, Make = "Ford", Model = "</script><b>", Year = 2019, Price = 9495, Mileage = 100 };
        var json = StructuredData.ForCar(car, "https://example.com/cars/1/x", ["https://example.com/a.jpg"], "Demo Motors");
        Assert.DoesNotContain("</script>", json);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("Car", doc.RootElement.GetProperty("@type").GetString());
        Assert.Equal(9495m, doc.RootElement.GetProperty("offers").GetProperty("price").GetDecimal());
        Assert.Equal("GBP", doc.RootElement.GetProperty("offers").GetProperty("priceCurrency").GetString());
    }
}
