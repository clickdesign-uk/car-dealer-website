using System.Net;

namespace CarDealer.Web.Data;

/// <summary>
/// The default studio pictures for the example cars: one neutral car in a photo studio, from either side.
/// The same drawing is used for the home banner (images/hero-car.svg) and cars without photos (images/no-photo.svg).
/// Real photos uploaded in the admin replace them.
/// </summary>
public static class SampleCarPictures
{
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
        var (wall, floor) = variant % 2 == 0 ? ("#dfe4ea", "#cbd3dc") : ("#d6dde6", "#c1cad5");
        var flip = variant % 2 == 0 ? "" : " transform=\"translate(1200 0) scale(-1 1)\"";
        return $$"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 900" width="1200" height="900" role="img" aria-label="Default picture of a {{WebUtility.HtmlEncode((colour ?? "silver").ToLowerInvariant())}} car">
            <defs><linearGradient id="wall" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#f7f8fa"/><stop offset="1" stop-color="{{wall}}"/></linearGradient><linearGradient id="floor" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{{floor}}"/><stop offset="1" stop-color="#f1f4f7"/></linearGradient></defs>
            <rect width="1200" height="900" fill="url(#wall)"/><rect y="600" width="1200" height="300" fill="url(#floor)"/>
            <g{{flip}}>{{CarShapes}}</g>
            </svg>
            """;
    }

    /// <summary>The car itself, standing at about y = 675 in a 1200 wide picture, facing right.</summary>
    public const string CarShapes = """

        <defs>
          <linearGradient id="paint" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#66717f"/><stop offset=".42" stop-color="#2d3541"/><stop offset=".5" stop-color="#3d4756"/><stop offset="1" stop-color="#10151d"/></linearGradient>
          <linearGradient id="window" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#8d9aab"/><stop offset=".45" stop-color="#28313e"/><stop offset="1" stop-color="#0c1118"/></linearGradient>
          <linearGradient id="shine" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".5" stop-color="#fff" stop-opacity=".9"/><stop offset="1" stop-color="#fff" stop-opacity=".1"/></linearGradient>
          <radialGradient id="ground"><stop offset="0" stop-color="#0b1018" stop-opacity=".55"/><stop offset=".7" stop-color="#0b1018" stop-opacity=".2"/><stop offset="1" stop-color="#0b1018" stop-opacity="0"/></radialGradient>
          <radialGradient id="alloy" gradientUnits="userSpaceOnUse" cx="0" cy="0" r="60"><stop offset="0" stop-color="#f1f4f7"/><stop offset="1" stop-color="#98a3b1"/></radialGradient>
          <g id="spoke"><path d="M-7-12-12-50M7-12 12-50" stroke="url(#alloy)" stroke-width="8" stroke-linecap="round"/></g>
          <g id="wheel"><circle r="80" fill="#0c1016"/><circle r="58" fill="#1b222c"/><circle r="56" fill="none" stroke="url(#alloy)" stroke-width="5"/><use href="#spoke"/><use href="#spoke" transform="rotate(72)"/><use href="#spoke" transform="rotate(144)"/><use href="#spoke" transform="rotate(216)"/><use href="#spoke" transform="rotate(288)"/><circle r="14" fill="#c9d1db"/><circle r="7" fill="#1b222c"/></g>
        </defs>
        <ellipse cx="605" cy="672" rx="550" ry="30" fill="url(#ground)"/>
        <path d="M236 600a94 94 0 0 1 188 0zM786 600a94 94 0 0 1 188 0z" fill="#05080c"/>
        <path d="M118 560C106 528 108 474 128 446C140 428 176 416 232 408C292 346 372 302 470 292C560 283 660 288 730 318C776 338 820 372 862 404C950 412 1032 426 1072 456C1096 476 1100 524 1094 566C1090 586 1078 592 1058 592L974 594A94 94 0 0 0 786 594L424 596A94 94 0 0 0 236 594L148 590C130 588 122 578 118 560Z" fill="url(#paint)"/>
        <path d="M286 408C336 352 402 320 478 313L552 310L558 408ZM574 310C640 310 694 318 730 338C764 356 794 380 820 406L580 408Z" fill="url(#window)"/>
        <path d="M232 408C292 346 372 302 470 292C560 283 660 288 730 318C776 338 820 372 862 404" fill="none" stroke="url(#shine)" stroke-width="5"/>
        <path d="M134 462C320 438 820 436 1066 468" fill="none" stroke="url(#shine)" stroke-width="3" opacity=".7"/>
        <path d="M562 412C558 470 562 540 576 584M820 410C822 440 812 470 800 492M300 412C290 440 300 470 322 500" fill="none" stroke="#05080c" stroke-opacity=".55" stroke-width="2.5"/>
        <path d="M440 566L770 564" stroke="#8d9aab" stroke-opacity=".5" stroke-width="3"/>
        <path d="M506 452h38M742 450h38" stroke="#aeb8c5" stroke-width="5" stroke-linecap="round"/>
        <path d="M792 396c10-16 40-16 46-2c2 12-8 18-24 18c-16 0-28-4-22-16z" fill="#1b222c"/>
        <path d="M1000 446C1034 448 1062 456 1078 474C1052 480 1022 472 1000 446Z" fill="#f4f8ff"/>
        <path d="M120 474C144 462 172 458 196 460C178 478 148 486 118 488Z" fill="#c81e30"/>
        <use href="#wheel" x="330" y="594"/><use href="#wheel" x="880" y="594"/>
        """;
}
