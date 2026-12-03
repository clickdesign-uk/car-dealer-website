namespace CarDealer.Core.Models;

/// <summary>
/// WhatsApp numbers are typed as a country code and a number, and saved as "+44 7700900123".
/// Older numbers without a country code ("07700 900123") are treated as UK numbers.
/// </summary>
public static class WhatsAppNumber
{
    public const string DefaultCode = "44";

    /// <summary>Dialling codes offered in the list: the UK first, then by name.</summary>
    public static readonly IReadOnlyList<(string Code, string Country)> Countries =
    [
        ("44", "United Kingdom"),
        ("93", "Afghanistan"), ("355", "Albania"), ("213", "Algeria"), ("54", "Argentina"), ("61", "Australia"), ("43", "Austria"),
        ("973", "Bahrain"), ("880", "Bangladesh"), ("32", "Belgium"), ("55", "Brazil"), ("359", "Bulgaria"),
        ("86", "China"), ("57", "Colombia"), ("385", "Croatia"), ("357", "Cyprus"), ("420", "Czechia"),
        ("45", "Denmark"), ("20", "Egypt"), ("372", "Estonia"), ("251", "Ethiopia"), ("358", "Finland"), ("33", "France"),
        ("49", "Germany"), ("233", "Ghana"), ("350", "Gibraltar"), ("30", "Greece"), ("852", "Hong Kong"), ("36", "Hungary"),
        ("354", "Iceland"), ("91", "India"), ("62", "Indonesia"), ("98", "Iran"), ("964", "Iraq"), ("353", "Ireland"), ("972", "Israel"), ("39", "Italy"),
        ("81", "Japan"), ("962", "Jordan"), ("254", "Kenya"), ("965", "Kuwait"), ("371", "Latvia"), ("961", "Lebanon"), ("218", "Libya"), ("370", "Lithuania"), ("352", "Luxembourg"),
        ("60", "Malaysia"), ("356", "Malta"), ("52", "Mexico"), ("212", "Morocco"), ("977", "Nepal"), ("31", "Netherlands"), ("64", "New Zealand"), ("234", "Nigeria"), ("47", "Norway"),
        ("968", "Oman"), ("92", "Pakistan"), ("970", "Palestine"), ("63", "Philippines"), ("48", "Poland"), ("351", "Portugal"),
        ("974", "Qatar"), ("40", "Romania"), ("7", "Russia / Kazakhstan"), ("966", "Saudi Arabia"), ("381", "Serbia"), ("65", "Singapore"), ("421", "Slovakia"), ("386", "Slovenia"),
        ("252", "Somalia"), ("27", "South Africa"), ("82", "South Korea"), ("34", "Spain"), ("94", "Sri Lanka"), ("249", "Sudan"), ("46", "Sweden"), ("41", "Switzerland"), ("963", "Syria"),
        ("255", "Tanzania"), ("66", "Thailand"), ("216", "Tunisia"), ("90", "Türkiye"), ("256", "Uganda"), ("380", "Ukraine"), ("971", "United Arab Emirates"), ("1", "United States / Canada"),
        ("84", "Vietnam"), ("967", "Yemen"), ("263", "Zimbabwe"),
    ];

    /// <summary>Splits a saved number for the form. Codes that aren't in the list stay in the number ("+998 901234567").</summary>
    public static (string Code, string Number) Split(string? saved)
    {
        var value = (saved ?? "").Trim();
        if (value.Length == 0)
            return (DefaultCode, "");
        var digits = Digits(value);
        if (!IsInternational(value))
            return (DefaultCode, digits.StartsWith('0') ? digits[1..] : value);
        if (value.StartsWith("00", StringComparison.Ordinal))
            digits = digits[2..];
        var code = Countries.Select(c => c.Code).FirstOrDefault(c => digits.StartsWith(c, StringComparison.Ordinal));
        return code is null ? ("", "+" + digits) : (code, digits[code.Length..]);
    }

    /// <summary>
    /// Checks what was typed. Nothing typed = no number and no error. A number typed in full (+44...) is accepted
    /// whatever the list says.
    /// </summary>
    public static (string? Value, string? Error) Read(string? code, string? number)
    {
        const string invalid = "Enter a valid WhatsApp number without the country code, e.g. 7700 900123.";
        var typed = (number ?? "").Trim();
        if (typed.Length == 0)
            return (null, null);
        if (typed.Any(c => !char.IsAsciiDigit(c) && !" +-().".Contains(c)))
            return (null, invalid);

        var national = Digits(typed);
        if (IsInternational(typed))
        {
            (code, national) = Split(typed);
            if (code.Length == 0) // a country that isn't in the list
            {
                var all = Digits(national);
                return all.Length is >= 8 and <= 15 ? ("+" + all, null) : (null, invalid);
            }
        }
        else if (Countries.All(c => c.Code != code))
            return (null, "Choose the country code for the WhatsApp number.");

        if (national.StartsWith('0'))
            national = national[1..]; // 07700... is dialled +44 7700...
        var ok = code == DefaultCode ? national.Length == 10 : national.Length >= 6 && national.Length + code!.Length <= 15;
        return ok ? ($"+{code} {national}", null) : (null, invalid);
    }

    private static bool IsInternational(string value) => value.StartsWith('+') || value.StartsWith("00", StringComparison.Ordinal);

    private static string Digits(string value) => new(value.Where(char.IsAsciiDigit).ToArray());
}
