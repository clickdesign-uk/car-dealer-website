# Car Dealer Website – for UK dealers and local car marketplaces

**A ready-to-use website for UK independent car dealers.** Show your stock, let buyers search and enquire, and manage your cars from your phone on the forecourt.

Built with ASP.NET Core 10 and MySQL. Free and open source (MIT).

> **Version 1.0.0.** See the [changelog](CHANGELOG.md). Please report anything that doesn't work.
>
> **Live demo:** [traffordcars.com](https://traffordcars.com) - browse the sample cars and try the dealer admin (login shown on the login page; resets every night).

---

## Why this one?

Most car website templates are generic. This one is built for how UK dealers actually work:

- **Add a car by number plate.** Type the reg and the make, model, colour, fuel and engine size fill in automatically (DVLA Vehicle Enquiry Service).
- **MOT history on every car page.** Buyers see the full MOT record (DVSA MOT History API), which builds trust.
- **UK details built in.** Prices in £, mileage in miles, ULEZ badge (with a suggestion from fuel type and age).
- **Mobile-first admin.** Add photos, mark cars as reserved or sold in one tap, straight from your phone. Photos are resized and their GPS location removed automatically.
- **Found on Google.** SEO-friendly car pages, vehicle structured data and an automatic sitemap.
- **Compliance basics.** GDPR-friendly enquiry form (old enquiries deleted automatically), a privacy notice, no tracking cookies (so no cookie banner needed), and a slot for FCA finance wording.

## Features

| Area | What you get |
|---|---|
| Stock | Listings with photos, price, mileage, year, fuel, transmission, colour, body type |
| Search | Filter by make, model, price, mileage, year, fuel, transmission |
| Car page | Photo gallery, full spec, MOT history (with mileage check), enquiry form and call button |
| Admin | Login, add/edit/delete cars, number plate lookup, bulk photo upload with auto-resize, reserved/sold status |
| Enquiries | Contact form per car or general, emailed to the dealer and listed in the admin |
| Import / export | CSV stock import (add or update by registration) and export |
| Marketplace (optional) | Turn one site into a local car marketplace: dealer pages, private sellers, advert checking, sales and commission tracking |
| SEO | Page descriptions, canonical links, social sharing tags, schema.org `Car` data, `sitemap.xml`, `robots.txt` |

## Quick start with Docker

The fastest way to try it: you only need [Docker](https://www.docker.com/products/docker-desktop/).

```bash
git clone https://github.com/clickdesign-uk/uk-car-dealer-website.git
cd uk-car-dealer-website
docker compose up --build
```

Open http://localhost:8080. Sample cars are added, and you can log in at `/admin/login` with
`admin@example.com` / `change-me-admin-password`. Change the passwords in `docker-compose.yml`
(or a `.env` file) before using it for real.

## Requirements (without Docker)

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- MySQL 8.0 or later
- Optional: DVLA and DVSA API keys (free) for plate lookup and MOT history

## Getting started

```bash
git clone https://github.com/clickdesign-uk/uk-car-dealer-website.git
cd uk-car-dealer-website/src/CarDealer.Web

# Set your database connection (stored outside the repo)
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Database=car_dealer;User ID=root;Password=yourpassword;"

# Create the database tables
dotnet tool install --global dotnet-ef
dotnet ef database update --project ../CarDealer.Core --startup-project .

# Create your admin login (used on first start)
dotnet user-secrets set "Admin:Email" "you@example.com"
dotnet user-secrets set "Admin:Password" "a-long-password-here"

# Run it
dotnet run
```

Open the URL shown in the terminal (e.g. http://localhost:5xxx). When running locally, six sample cars are added.

## Configuration

Copy the values from `appsettings.Example.json`. In production, set them as environment variables
(`__` replaces `:`), for example:

| Setting | Environment variable | Purpose |
|---|---|---|
| `ConnectionStrings:Default` | `ConnectionStrings__Default` | MySQL connection |
| `Admin:Email` | `Admin__Email` | First admin login (created on first start) |
| `Admin:Password` | `Admin__Password` | First admin password, min 8 characters. Remove after first start |
| `Site:BaseUrl` | `Site__BaseUrl` | Your site's address, e.g. `https://www.example.com` (for sitemap and sharing links) |
| `Dealer:Name` | `Dealer__Name` | Business name shown on the site |
| `Dealer:Tagline` | `Dealer__Tagline` | Short line for the home page and Google |
| `Dealer:Phone` | `Dealer__Phone` | Click-to-call number |
| `Dealer:Email` | `Dealer__Email` | Where enquiries are sent |
| `Dealer:Address` | `Dealer__Address` | Address, lines separated by `\n`. Adds a "Get directions" link |
| `Dealer:OpeningHours` | `Dealer__OpeningHours` | e.g. `Mon-Fri: 9am-6pm\nSat: 9am-5pm\nSun: Closed` |
| `Dealer:WhatsApp` | `Dealer__WhatsApp` | WhatsApp number; shows WhatsApp buttons |
| `Dealer:PrimaryColour` | `Dealer__PrimaryColour` | Brand colour as hex, e.g. `#0b6efd` (default red) |
| `Dealer:LogoUrl` | `Dealer__LogoUrl` | Optional logo address. Usually the logo is uploaded in the admin instead |
| `Dealer:MapUrl` | `Dealer__MapUrl` | Optional Google Maps link (otherwise made from the address) |
| `Dealer:FcaStatement` | `Dealer__FcaStatement` | Finance wording for the footer, if you offer finance |
| `Dvla:ApiKey` | `Dvla__ApiKey` | Number plate lookup |
| `Dvsa:ClientId`, `ClientSecret`, `TenantId`, `ApiKey` | `Dvsa__ClientId` ... | MOT history (all four needed) |
| `Smtp:Host`, `Port`, `Username`, `Password`, `From` | `Smtp__Host` ... | Sending enquiry emails |
| `Enquiries:RetentionMonths` | `Enquiries__RetentionMonths` | Delete enquiries older than this (default 12) |
| `SampleData:Enabled` | `SampleData__Enabled` | Add sample cars to an empty database (always on when developing) |
| `Demo:Enabled` | `Demo__Enabled` | Demo mode: banner, shared login, emails off, hidden from Google, nightly reset |
| `Demo:AdminEmail`, `Demo:AdminPassword` | `Demo__AdminEmail` ... | The shared demo login shown on the login page |
| `Demo:ResetHour`, `Demo:MaxCars` | `Demo__ResetHour` ... | Reset time (UK, default 3am) and car limit (default 40) |
| `Preview:Enabled` | `Preview__Enabled` | Beta preview before launch: banner, hidden from Google, empty site filled with example cars marked "Example". Turn off at launch and the examples are removed |
| `Preview:Message` | `Preview__Message` | Banner text for the beta preview |
| `Marketplace:Enabled` | `Marketplace__Enabled` | Turn the site into a local marketplace (see below) |
| `Marketplace:Area` | `Marketplace__Area` | Town or area name used on the site, e.g. `Bolton` |
| `Marketplace:PrivateSellers` | `Marketplace__PrivateSellers` | Let the public advertise their car at `/sell` (default on) |
| `Marketplace:DealerSignup` | `Marketplace__DealerSignup` | Let dealers apply at `/join` (default on) |
| `Marketplace:DealerCommissionPercent` | `Marketplace__DealerCommissionPercent` | Default commission for new dealers, e.g. `1.5` (default 0) |
| `Marketplace:PrivateCommissionPercent` | `Marketplace__PrivateCommissionPercent` | Default commission for new private sellers (default 0) |
| `Marketplace:PrivateFeeText` | `Marketplace__PrivateFeeText` | Optional line about fees shown to private sellers, e.g. `Free to list. 1% fee only when your car sells.` |

Everything except the database and dealer name is optional: features switch on when their settings are filled in.

### Getting the free UK vehicle API keys

- **DVLA Vehicle Enquiry Service** (make, colour, fuel, engine, year):
  register at https://register-for-ves.driver-vehicle-licensing.api.gov.uk/ and put the key in `Dvla:ApiKey`.
- **DVSA MOT History API** (model and full MOT history):
  register at https://documentation.history.mot.api.gov.uk/mot-history-api/register. DVSA emails you a client ID,
  client secret, API key and a token URL. The tenant ID is the long code in that token URL
  (`https://login.microsoftonline.com/<tenant-id>/oauth2/v2.0/token`).

Check each service's terms of use for how you show the data.

### Sending enquiry emails

Any SMTP service works (your email provider, Microsoft 365, Brevo, Mailgun, Amazon SES...). Use port 587.
If SMTP isn't set up, enquiries are still saved and shown in the admin.

Never commit real passwords or API keys.

## Marketplace mode

Set `Marketplace__Enabled=true` and one site becomes a local car marketplace (think a mini AutoTrader for one town).
Single-dealer sites don't change unless you turn it on.

- **The site owner** keeps their own stock and runs the marketplace: approves dealers, checks private adverts,
  sets each seller's commission and sees every sale.
- **Dealers** apply at `/join` (or the owner adds them). Once approved, their cars go live straight away and they get
  a dealer page at `/dealers/their-name` with logo, hours and directions. They manage only their own cars, enquiries,
  staff logins and CSV imports.
- **Private sellers** sign up at `/sell`, enter their reg, add photos and a price. Each advert (and each change to it)
  waits in **Adverts to check** until the owner approves it, or sends it back with a note. Buyers only see the postcode
  area (e.g. BL3), never an address, and the phone number only if the seller chooses.
- **Enquiries** go straight to the car's seller.
- **Sales and commission**: when a seller marks a car sold they enter the sale price. **Sales & commission** shows
  each month's sales and commission per seller, with a CSV download for invoicing; the owner marks commission as paid.

The marketplace adds `/terms` and extra wording to the privacy notice. Both are starting points - have them checked
before relying on them.

## Releases

Each release is a git tag (`v1.0.0`, `v1.1.0` ...) listed in the [changelog](CHANGELOG.md).

- **Live dealer sites** should run a tagged release, not `main`, so they only change when you choose.
- **Upgrading** a site means changing the tag it uses and redeploying. Database changes are applied automatically on start.
- Version numbers: the last number for fixes (1.0.1), the middle one for new features (1.1.0),
  the first one for changes that need settings updated (2.0.0).

To make a release (maintainers):

```bash
# update <Version> in src/CarDealer.Web/CarDealer.Web.csproj and CHANGELOG.md, merge to main, then:
git checkout main && git pull
git tag v1.0.0
git push origin v1.0.0
```

## Running several dealer sites

One copy of this code can run any number of dealer websites: each one is just its own database and settings.
A typical setup is one small private "site" repository per dealer that holds only the deployment settings
and builds a tagged release of this repository. Everything that's different per dealer - name, logo, colour,
contact details, email and API keys - is configuration, so you never need to fork or edit the code.

## Project structure

```
uk-car-dealer-website/
├── src/CarDealer.Core/     class library: entities, database (EF Core + Identity), migrations, list helpers
├── src/CarDealer.Web/      the website and admin
│   ├── Areas/Identity/     sign in, register, sign out (scaffolded ASP.NET Core Identity pages)
│   ├── Controllers/        pages (public and /admin)
│   ├── Services/           photos, CSV, email, SEO, DVLA/DVSA clients
│   └── Views/              page templates (Bootstrap 5)
├── tests/CarDealer.Tests/  automated tests
├── Dockerfile              production image
├── docker-compose.yml      website + MySQL in one command
└── .github/workflows/      build and test on every push
```

## Roadmap

- [x] Car model, database and migrations
- [x] Public listings page with search and filters
- [x] Car detail page with photo gallery
- [x] Admin login and stock management with photo upload
- [x] Photo resizing and removal of location data (EXIF)
- [x] Number plate lookup (DVLA)
- [x] MOT history (DVSA)
- [x] Enquiry form with email notification
- [x] SEO: page titles, structured data, sitemap
- [x] CSV stock import and export
- [x] Docker setup for one-command install
- [x] Demo site
- [x] Marketplace mode: dealers, private sellers, advert checking, commission tracking
- [ ] Finance calculator
- [ ] Part-exchange valuation form

## Contributing

Issues and pull requests are welcome. Please open an issue first for big changes.
Make sure `dotnet build` and `dotnet test` pass before submitting.

## Need it set up for you?

Don't want to host it yourself? [Click Design](https://github.com/clickdesign-uk) can set up,
brand and host it for your dealership.

## Licence

[MIT](LICENSE). Free to use, change and sell, including commercially.
