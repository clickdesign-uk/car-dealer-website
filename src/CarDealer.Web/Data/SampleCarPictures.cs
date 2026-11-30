using System.Globalization;

namespace CarDealer.Web.Data;

/// <summary>
/// Simple illustrated "photos" for the sample cars, coloured to match each car, so the demo and a new
/// install don't look empty. Real photos uploaded in the admin replace them.
/// </summary>
public static class SampleCarPictures
{
    private static readonly Dictionary<string, (string Light, string Mid, string Dark)> Paint =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Blue"] = ("#5c8dff", "#2858d6", "#0f2a7a"),
            ["Grey"] = ("#a7b0bf", "#6b7486", "#323a48"),
            ["White"] = ("#ffffff", "#e3e7ee", "#a9b1bf"),
            ["Red"] = ("#ff5c6a", "#d62839", "#7a0f1b"),
            ["Black"] = ("#4a5466", "#1c2638", "#05080f"),
            ["Silver"] = ("#eef1f6", "#bcc3cf", "#6f7887"),
            ["Green"] = ("#5fd39a", "#13a26b", "#0a5236"),
            ["Orange"] = ("#ffb36b", "#f07c1e", "#8a3e05"),
            ["Yellow"] = ("#ffe27a", "#f2b134", "#8a5c00"),
        };

    private static readonly string[] Backdrops =
    [
        "#eef1f6;#dde2ea", "#e9f0fb;#cfdcf2", "#f6efe9;#eadcce", "#edf6f0;#d3e8da",
    ];

    /// <summary>Writes a picture for the car into <paramref name="folder"/> and returns its file name.</summary>
    public static string Write(string folder, string? colour, int variant)
    {
        Directory.CreateDirectory(folder);
        var fileName = $"sample-{variant + 1}.svg";
        File.WriteAllText(Path.Combine(folder, fileName), Svg(colour, variant));
        return fileName;
    }

    public static string Svg(string? colour, int variant)
    {
        var (light, mid, dark) = colour is not null && Paint.TryGetValue(colour, out var p) ? p : Paint["Silver"];
        var bg = Backdrops[Math.Abs(variant) % Backdrops.Length].Split(';');
        var flip = variant % 2 == 1 ? "translate(1200 0) scale(-1 1)" : "";
        return string.Create(CultureInfo.InvariantCulture, $$"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 900" width="1200" height="900" role="img" aria-label="Illustration of a {{(colour ?? "silver").ToLowerInvariant()}} car">
              <defs>
                <linearGradient id="bg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{{bg[0]}}"/><stop offset="1" stop-color="{{bg[1]}}"/></linearGradient>
                <linearGradient id="body" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{{light}}"/><stop offset=".55" stop-color="{{mid}}"/><stop offset="1" stop-color="{{dark}}"/></linearGradient>
                <linearGradient id="glass" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#4d6a96"/><stop offset="1" stop-color="#101a2e"/></linearGradient>
                <radialGradient id="shadow" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#000" stop-opacity=".35"/><stop offset="1" stop-color="#000" stop-opacity="0"/></radialGradient>
                <radialGradient id="rim" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#e9edf3"/><stop offset=".6" stop-color="#9aa3b2"/><stop offset="1" stop-color="#3b4352"/></radialGradient>
              </defs>
              <rect width="1200" height="900" fill="url(#bg)"/>
              <rect y="640" width="1200" height="260" fill="#000" fill-opacity=".04"/>
              <g transform="translate(0 190) {{flip}}">
                <ellipse cx="600" cy="460" rx="540" ry="38" fill="url(#shadow)"/>
                <path d="M80 380c-8-46 10-86 62-104l170-42c40-10 70-26 104-52l78-58c36-26 76-38 120-38h214c50 0 92 16 128 50l82 76c22 20 46 30 76 34l70 10c40 6 66 36 70 76l4 40c2 26-16 46-42 46H130c-26 0-46-16-50-38z" fill="url(#body)"/>
                <path d="M470 152c26-22 56-32 90-32h86l-14 120H382z" fill="url(#glass)"/>
                <path d="M670 120h84c38 0 70 12 98 38l66 62c6 6 2 20-8 20H656z" fill="url(#glass)"/>
                <path d="M650 120l-8 120" stroke="#0b1324" stroke-width="10"/>
                <path d="M120 344h980" stroke="#000" stroke-opacity=".25" stroke-width="3"/>
                <path d="M1060 300l62 8c10 2 16 10 14 20l-2 10-80-6z" fill="#ffe7a3"/>
                <path d="M92 300l46-8 6 34-60 4z" fill="#ff2436"/>
                <circle cx="300" cy="400" r="78" fill="#0b1324"/><circle cx="300" cy="400" r="54" fill="url(#rim)"/><circle cx="300" cy="400" r="14" fill="#1c2638"/>
                <circle cx="920" cy="400" r="78" fill="#0b1324"/><circle cx="920" cy="400" r="54" fill="url(#rim)"/><circle cx="920" cy="400" r="14" fill="#1c2638"/>
              </g>
              <text x="600" y="860" text-anchor="middle" font-family="sans-serif" font-size="30" fill="#6b7486">Sample picture - real photos are added in the admin</text>
            </svg>
            """);
    }
}
