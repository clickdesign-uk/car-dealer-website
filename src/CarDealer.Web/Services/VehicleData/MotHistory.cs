using System.Globalization;
using System.Text.Json;

namespace CarDealer.Web.Services.VehicleData;

public record MotDefect(string Text, string Type, bool Dangerous)
{
    public bool IsAdvisory => Type.Equals("ADVISORY", StringComparison.OrdinalIgnoreCase);
}

public record MotTest(
    DateTime? CompletedDate,
    bool Passed,
    DateOnly? ExpiryDate,
    int? Odometer,
    string? OdometerUnit,
    IReadOnlyList<MotDefect> Defects)
{
    public string OdometerText => Odometer is int value
        ? value.ToString("N0", CultureInfo.GetCultureInfo("en-GB")) +
          (string.Equals(OdometerUnit, "km", StringComparison.OrdinalIgnoreCase) ? " km" : " miles")
        : "Not recorded";
}

public record MotHistory(
    string? Make,
    string? Model,
    string? PrimaryColour,
    string? FuelType,
    int? EngineSize,
    DateOnly? FirstUsedDate,
    DateOnly? ManufactureDate,
    IReadOnlyList<MotTest> Tests)
{
    /// <summary>Newest test first.</summary>
    public MotTest? Latest => Tests.Count > 0 ? Tests[0] : null;

    public DateOnly? CurrentExpiry => Tests.Where(t => t.Passed && t.ExpiryDate is not null)
        .Select(t => t.ExpiryDate).FirstOrDefault();

    /// <summary>True if any recorded mileage is lower than an earlier one (same unit) - a possible sign of clocking.</summary>
    public bool MileageWentDown
    {
        get
        {
            var readings = Tests.Where(t => t.Odometer is not null).Reverse().ToList(); // oldest first
            for (var i = 1; i < readings.Count; i++)
            {
                if (string.Equals(readings[i].OdometerUnit, readings[i - 1].OdometerUnit, StringComparison.OrdinalIgnoreCase)
                    && readings[i].Odometer < readings[i - 1].Odometer)
                    return true;
            }
            return false;
        }
    }

    /// <summary>Reads the MOT History API JSON for one vehicle. Tolerant of numbers sent as strings.</summary>
    public static MotHistory Parse(JsonElement root)
    {
        var tests = new List<MotTest>();
        if (root.TryGetProperty("motTests", out var testsEl) && testsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var t in testsEl.EnumerateArray())
            {
                var defects = new List<MotDefect>();
                if (t.TryGetProperty("defects", out var defectsEl) && defectsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var d in defectsEl.EnumerateArray())
                    {
                        var text = Str(d, "text");
                        if (string.IsNullOrWhiteSpace(text))
                            continue;
                        defects.Add(new MotDefect(text.Trim(), Str(d, "type") ?? "", Bool(d, "dangerous")));
                    }
                }

                tests.Add(new MotTest(
                    CompletedDate: DateTimeValue(Str(t, "completedDate")),
                    Passed: string.Equals(Str(t, "testResult"), "PASSED", StringComparison.OrdinalIgnoreCase),
                    ExpiryDate: DateValue(Str(t, "expiryDate")),
                    Odometer: Int(t, "odometerValue"),
                    OdometerUnit: Str(t, "odometerUnit"),
                    Defects: defects));
            }
        }

        return new MotHistory(
            Make: Str(root, "make"),
            Model: Str(root, "model"),
            PrimaryColour: Str(root, "primaryColour"),
            FuelType: Str(root, "fuelType"),
            EngineSize: Int(root, "engineSize"),
            FirstUsedDate: DateValue(Str(root, "firstUsedDate")),
            ManufactureDate: DateValue(Str(root, "manufactureDate")),
            Tests: tests.OrderByDescending(t => t.CompletedDate ?? DateTime.MinValue).ToList());
    }

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v)
            ? v.ValueKind switch
            {
                JsonValueKind.String => v.GetString(),
                JsonValueKind.Number => v.GetRawText(),
                _ => null,
            }
            : null;

    private static int? Int(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v))
            return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n))
            return n;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            return n;
        return null;
    }

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static DateTime? DateTimeValue(string? s) =>
        DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
            ? d : null;

    private static DateOnly? DateValue(string? s)
    {
        if (string.IsNullOrWhiteSpace(s))
            return null;
        string[] formats = ["yyyy-MM-dd", "yyyy.MM.dd", "yyyy-MM-ddTHH:mm:ss.fffZ", "yyyy-MM-ddTHH:mm:ssZ"];
        if (DateOnly.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        return DateTimeValue(s) is DateTime dt ? DateOnly.FromDateTime(dt) : null;
    }
}
