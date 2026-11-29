# Car Dealer Website

**A ready-to-use website for UK independent car dealers.** Show your stock, let buyers search and enquire, and manage your cars from your phone on the forecourt.

Built with ASP.NET Core 10 and MySQL. Free and open source (MIT).

> 🚧 **Work in progress.** Features are being built — see the roadmap below.

---

## Why this one?

Most car website templates are generic. This one is built for how UK dealers actually work:

- **Add a car by number plate.** Type the reg and the make, model, colour, fuel and engine size fill in automatically (DVLA Vehicle Enquiry Service).
- **MOT history on every car page.** Buyers see the full MOT record (DVSA MOT History API), which builds trust.
- **UK details built in.** Prices in £, mileage in miles, ULEZ / Clean Air Zone badge, road tax band.
- **Mobile-first admin.** Add photos, mark cars as reserved or sold in one tap, straight from your phone.
- **Found on Google.** SEO-friendly car pages, vehicle structured data and an automatic sitemap.
- **Compliance basics.** GDPR-friendly enquiry form, cookie consent, privacy policy page and a slot for FCA finance wording.

## Features

| Area | What you get |
|---|---|
| Stock | Listings with photos, price, mileage, year, fuel, transmission, colour, body type |
| Search | Filter by make, model, price, mileage, year, fuel, transmission |
| Car page | Photo gallery, full spec, MOT history, enquiry and call buttons |
| Admin | Login, add/edit/delete cars, bulk photo upload, reserved/sold status |
| Enquiries | Contact form per car, emailed to the dealer and saved in the admin |
| Import | CSV stock import |

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- MySQL 8.0 or later
- Optional: DVLA and DVSA API keys (free) for plate lookup and MOT history

## Getting started

```bash
git clone https://github.com/clickdesign-uk/car-dealer-website.git
cd car-dealer-website/src/CarDealer.Web

# Set your database connection (stored outside the repo)
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Database=car_dealer;User ID=root;Password=yourpassword;"

# Create the database tables
dotnet tool install --global dotnet-ef
dotnet ef database update

# Create your admin login (used on first start)
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "a-long-password-here"

# Run it
dotnet run
```

Open the URL shown in the terminal (e.g. https://localhost:5001).

## Configuration

Copy the values from `appsettings.Example.json`. In production, set them as environment variables
(`__` replaces `:`), for example:

| Setting | Environment variable | Purpose |
|---|---|---|
| `ConnectionStrings:Default` | `ConnectionStrings__Default` | MySQL connection |
| `Admin:Email` | `Admin__Email` | First admin login (created on first start) |
| `Admin:Password` | `Admin__Password` | First admin password, min 12 characters. Remove after first start |
| `Dealer:Name` | `Dealer__Name` | Business name shown on the site |
| `Dealer:Phone` | `Dealer__Phone` | Click-to-call number |
| `Dealer:Email` | `Dealer__Email` | Where enquiries are sent |
| `Dvla:ApiKey` | `Dvla__ApiKey` | Number plate lookup |
| `Dvsa:ApiKey` | `Dvsa__ApiKey` | MOT history |

Never commit real passwords or API keys.

## Project structure

```
car-dealer-website/
├── src/CarDealer.Web/      the website and admin
├── tests/CarDealer.Tests/  automated tests
└── .github/workflows/      build and test on every push
```

## Roadmap

- [x] Car model, database and migrations
- [x] Public listings page with search and filters
- [x] Car detail page with photo gallery
- [x] Admin login and stock management with photo upload
- [ ] Photo resizing and removal of location data (EXIF)
- [ ] Number plate lookup (DVLA)
- [ ] MOT history (DVSA)
- [ ] Enquiry form with email notification
- [ ] SEO: page titles, structured data, sitemap
- [ ] CSV stock import
- [ ] Docker setup for one-command install
- [ ] Demo site

## Contributing

Issues and pull requests are welcome. Please open an issue first for big changes.
Make sure `dotnet build` and `dotnet test` pass before submitting.

## Need it set up for you?

Don't want to host it yourself? [Click Design](https://github.com/clickdesign-uk) can set up,
brand and host it for your dealership.

## Licence

[MIT](LICENSE). Free to use, change and sell, including commercially.
