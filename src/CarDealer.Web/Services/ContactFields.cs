using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CarDealer.Web.Services;

/// <summary>Checks the WhatsApp and opening hours boxes (_WhatsAppInput, _OpeningHoursEditor) and turns them into the saved text.</summary>
public static class ContactFields
{
    public static string? ReadWhatsApp(this ModelStateDictionary state, string field, string? code, string? number)
    {
        var (value, error) = WhatsAppNumber.Read(code, number);
        if (error is not null)
            state.AddModelError(field, error);
        return value;
    }

    /// <param name="maxLength">Size of the database column.</param>
    public static string? ReadOpeningHours(this ModelStateDictionary state, OpeningHoursForm hours, int maxLength)
    {
        foreach (var error in hours.Errors())
            state.AddModelError("hours", error);
        var text = hours.ToText();
        if (text?.Length > maxLength)
            state.AddModelError("hours", "Opening hours: please shorten the note.");
        return text;
    }
}
