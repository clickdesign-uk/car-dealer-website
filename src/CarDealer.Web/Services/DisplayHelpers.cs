using System.Globalization;
using CarDealer.Web.Models;

namespace CarDealer.Web.Services;

/// <summary>Small formatting helpers for the admin pages.</summary>
public static class DisplayHelpers
{
    private static readonly CultureInfo Uk = CultureInfo.GetCultureInfo("en-GB");

    public static string Money(this decimal value) => value.ToString("C0", Uk);

    /// <summary>"just now", "5 min ago", "3 hours ago", "yesterday", "4 days ago", or the date.</summary>
    public static string TimeAgo(this DateTime utc)
    {
        var span = DateTime.UtcNow - (utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc);
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalHours < 24) return (int)span.TotalHours == 1 ? "1 hour ago" : $"{(int)span.TotalHours} hours ago";
        if (span.TotalDays < 2) return "yesterday";
        if (span.TotalDays < 30) return $"{(int)span.TotalDays} days ago";
        return utc.ToLocalTime().ToString("d MMM yyyy", Uk);
    }

    public static string UkDate(this DateTime utc, bool withTime = false) =>
        utc.ToLocalTime().ToString(withTime ? "d MMM yyyy, HH:mm" : "d MMM yyyy", Uk);

    public static string Badge(this EnquiryStatus status) => status switch
    {
        EnquiryStatus.New => "text-bg-primary",
        EnquiryStatus.Contacted => "text-bg-info",
        EnquiryStatus.FollowUp => "text-bg-warning",
        EnquiryStatus.Interested => "bg-purple",
        EnquiryStatus.Converted => "text-bg-success",
        _ => "text-bg-secondary",
    };

    public static string Badge(this CarStatus status) => status switch
    {
        CarStatus.Available => "text-bg-success",
        CarStatus.Reserved => "bg-purple",
        CarStatus.Sold => "text-bg-secondary",
        CarStatus.Pending => "text-bg-warning",
        CarStatus.Rejected => "text-bg-danger",
        _ => "text-bg-light border",
    };

    /// <summary>"★★★★☆" for a 1-5 rating.</summary>
    public static string Stars(int rating) => new string('★', Math.Clamp(rating, 0, 5)) + new string('☆', 5 - Math.Clamp(rating, 0, 5));

    /// <summary>Phone number for tel: links (digits and + only).</summary>
    public static string TelLink(string? phone) => new((phone ?? "").Where(c => char.IsDigit(c) || c == '+').ToArray());

    /// <summary>wa.me link for any UK or international number, or null.</summary>
    public static string? WhatsAppLink(string? number, string? message = null) =>
        new DealerOptions { WhatsApp = number }.WhatsAppLink(message);
}
