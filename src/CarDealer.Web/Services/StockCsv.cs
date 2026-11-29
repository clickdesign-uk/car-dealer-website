using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using CarDealer.Web.Models;

namespace CarDealer.Web.Services;

/// <summary>Reads and writes stock lists as CSV (opens in Excel / Google Sheets).</summary>
public static class StockCsv
{
    public static readonly string[] Columns =
    [
        "Registration", "Make", "Model", "Variant", "Year", "Price", "Mileage", "FuelType", "Transmission",
        "BodyType", "Colour", "EngineSizeCc", "Doors", "Seats", "PreviousOwners", "UlezCompliant",
        "Featured", "Status", "Description",
    ];

    public const int MaxRows = 2000;

    // ------------------------------------------------------------------ export

    public static string Export(IEnumerable<Car> cars)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', Columns));
        foreach (var c in cars)
        {
            string?[] values =
            [
                c.Registration, c.Make, c.Model, c.Variant, Num(c.Year), Num(c.Price), Num(c.Mileage),
                c.FuelType.ToString(), c.Transmission.ToString(), c.BodyType.ToString(), c.Colour,
                Num(c.EngineSizeCc), Num(c.Doors), Num(c.Seats), Num(c.PreviousOwners),
                c.UlezCompliant ? "Yes" : "No", c.Featured ? "Yes" : "No", c.Status.ToString(), c.Description,
            ];
            sb.AppendLine(string.Join(',', values.Select(Escape)));
        }
        return sb.ToString();
    }

    public static string Template() =>
        string.Join(',', Columns) + "\n" +
        "AB19CDE,Ford,Fiesta,1.0 EcoBoost Titanium,2019,9495,32150,Petrol,Manual,Hatchback,Blue,999,5,5,1,Yes,No,Available,\"Full service history, two keys.\"\n";

    private static string? Num(decimal? v) => v?.ToString(CultureInfo.InvariantCulture);
    private static string? Num(int? v) => v?.ToString(CultureInfo.InvariantCulture);

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        // Stop spreadsheet apps running a cell as a formula.
        if (value[0] is '=' or '+' or '-' or '@' && !decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            value = "'" + value;
        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }

    // ------------------------------------------------------------------ parsing

    /// <summary>Splits CSV text into rows of fields (handles quotes, commas and line breaks inside quotes).</summary>
    public static List<string[]> ParseRows(string text)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var start = text.Length > 0 && text[0] == '﻿' ? 1 : 0; // skip Excel's BOM

        for (var i = start; i < text.Length; i++)
        {
            var ch = text[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(ch);
            }
            else if (ch == '"') inQuotes = true;
            else if (ch == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (ch is '\n' or '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(field.ToString()); field.Clear();
                if (row.Count > 1 || row[0].Length > 0) rows.Add([.. row]);
                row.Clear();
            }
            else field.Append(ch);
        }
        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            if (row.Count > 1 || row[0].Length > 0) rows.Add([.. row]);
        }
        return rows;
    }

    public record ImportRow(int LineNumber, Car? Car, List<string> Errors);

    /// <summary>Turns CSV text into cars. The first row must be the column names (any order, any case).</summary>
    public static List<ImportRow> Read(string text)
    {
        var rows = ParseRows(text);
        var result = new List<ImportRow>();
        if (rows.Count == 0)
            return result;

        var header = rows[0].Select(Key).ToArray();
        foreach (var required in new[] { "make", "model", "year", "price", "mileage" })
        {
            if (!header.Contains(required))
            {
                result.Add(new ImportRow(1, null, [$"Missing column: {Columns.First(c => Key(c) == required)}"]));
                return result;
            }
        }

        for (var r = 1; r < rows.Count && r <= MaxRows; r++)
        {
            var values = new Dictionary<string, string>();
            for (var c = 0; c < header.Length && c < rows[r].Length; c++)
                values[header[c]] = rows[r][c].Trim();
            result.Add(ReadCar(r + 1, values));
        }
        if (rows.Count - 1 > MaxRows)
            result.Add(new ImportRow(MaxRows + 2, null, [$"Only the first {MaxRows} rows were read."]));
        return result;
    }

    private static ImportRow ReadCar(int line, Dictionary<string, string> v)
    {
        var errors = new List<string>();
        string? Get(string name) => v.TryGetValue(Key(name), out var s) && s.Length > 0 ? s : null;

        int? Int(string name)
        {
            var s = Get(name);
            if (s is null) return null;
            if (int.TryParse(s.Replace(",", "").Replace(" ", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)) return n;
            errors.Add($"{name} \"{s}\" is not a whole number.");
            return null;
        }

        T Enum<T>(string name, T fallback) where T : struct, System.Enum
        {
            var s = Get(name);
            if (s is null) return fallback;
            if (TryParseEnum<T>(s, out var value)) return value;
            errors.Add($"{name} \"{s}\" should be one of: {string.Join(", ", System.Enum.GetValues<T>())}.");
            return fallback;
        }

        bool Bool(string name)
        {
            var s = Get(name)?.ToLowerInvariant();
            return s is "yes" or "y" or "true" or "1";
        }

        decimal price = 0;
        var priceText = Get("Price");
        if (priceText is null) errors.Add("Price is missing.");
        else if (!decimal.TryParse(priceText.Replace("£", "").Replace(",", "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            errors.Add($"Price \"{priceText}\" is not a number.");

        var reg = Car.NormaliseRegistration(Get("Registration"));
        var car = new Car
        {
            Registration = reg.Length == 0 ? null : reg,
            Make = Get("Make") ?? "",
            Model = Get("Model") ?? "",
            Variant = Get("Variant"),
            Year = Int("Year") ?? 0,
            Price = price,
            Mileage = Int("Mileage") ?? 0,
            FuelType = Enum("FuelType", FuelType.Petrol),
            Transmission = Enum("Transmission", Transmission.Manual),
            BodyType = Enum("BodyType", BodyType.Hatchback),
            Colour = Get("Colour"),
            EngineSizeCc = Int("EngineSizeCc"),
            Doors = Int("Doors"),
            Seats = Int("Seats"),
            PreviousOwners = Int("PreviousOwners"),
            UlezCompliant = Bool("UlezCompliant"),
            Featured = Bool("Featured"),
            Status = Enum("Status", CarStatus.Available),
            Description = Get("Description"),
        };

        if (Get("Year") is null) errors.Add("Year is missing.");
        if (Get("Mileage") is null) errors.Add("Mileage is missing.");

        // Same rules as the add/edit form.
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(car, new ValidationContext(car), results, validateAllProperties: true);
        errors.AddRange(results.Select(r => r.ErrorMessage ?? "Invalid value."));

        return new ImportRow(line, errors.Count == 0 ? car : null, errors.Distinct().ToList());
    }

    /// <summary>Accepts "Petrol", "petrol", "Plug-in hybrid", "PluginHybrid", "plug in hybrid"...</summary>
    public static bool TryParseEnum<T>(string text, out T value) where T : struct, System.Enum
    {
        var wanted = Key(text);
        foreach (var candidate in System.Enum.GetValues<T>())
        {
            if (Key(candidate.ToString()) == wanted || Key(candidate.DisplayName()) == wanted)
            {
                value = candidate;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static string Key(string s) =>
        new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
