# Changelog

All notable changes. Dealer sites are pinned to a release tag (e.g. `v1.0.0`); see "Releases" in the README.

## Unreleased

Customer accounts and a fuller admin. Sign-in now uses ASP.NET Core Identity. The database is updated automatically on start (migration `IdentityAndAdminTools`): existing admin logins are moved across with their passwords and stay administrators.

### Buyers
- Customer accounts: sign up and sign in with ASP.NET Core Identity (`/Identity/Account/Login`), **Saved cars** (heart button on every car), **My account** with their
  enquiries, profile and password. Enquiry forms are filled in for signed-in customers. Customers can never open the admin.
- Car pages show the car's **features** (equipment) and have Save and Share buttons.
- **About** page (`/about`) and home page **reviews**, both written in the admin.
- Phone tab bar: Home, Cars, Saved, Contact, Account.
- Top bar with opening times and social links, an account dropdown, and "Top manufacturers" on the home page.
- Filters by brand, model, variant, year, price, fuel, gearbox, body, engine, mileage, colour and ULEZ, applied without reloading.
- New neutral default pictures for the banner, example cars and cars without photos.

### Admin
- Saving a car or seller goes back to the list with a "saved" message; a new car can be saved with or without going on to photos.
- **Opening hours** are set with a row per day (open / closed, from, to) instead of typed text. Existing text is read in; anything that isn't a day is kept as a note.
- **WhatsApp** numbers have a country code list and are checked; validation problems are listed at the top of the page.
- "Are you sure?" questions use a window on the page instead of the browser's pop-up.
- **Created** date on cars, sellers, customers, staff logins, features and reviews.
- Staff and seller passwords need at least 8 characters (was 12).
- Example cars no longer show the "not for sale" notice on their page.
- **Brands, models and variants** with dropdowns on the car form (migration `CatalogueAndActiveListings`); renaming one renames it on the cars.
- **Deactivate / activate a listing** without changing its status.
- **About us page** editor (text, highlight cards, photo) and a banner photo upload under Logo & branding.
- Prices accept pence.
- **Dashboard** at `/admin`: stock, sales and enquiry figures, charts and recent activity.
- **Administrator / staff roles** for logins. Only administrators manage logins, delete cars, enquiries and customers,
  deactivate customers, edit reviews, website settings and branding, and see sales figures. Existing logins stay administrators.
- **Customers** list and details (search, active filter, deactivate, delete).
- **Features** list (equipment with icons and groups, drag to reorder) ticked on each car.
- **Website settings**: name, contact details, colour, home page banner, Google text, social links, footer and About page.
  Empty fields fall back to the `Dealer` configuration.
- **Enquiries**: status (New, Contacted, Follow-up, Interested, Sold to them, Closed), internal notes, details page with
  email / call / WhatsApp reply buttons, other enquiries from the same person.
- Search, sort, page size and pages on cars, enquiries, customers, features, reviews and staff logins; tables become cards on phones.
- Photos: drag to reorder existing photos (first = main); new photos are previewed and can be put in order before uploading.
- Cars record who added and last changed them.

## 1.1.0 - 2026-11-30

Optional **marketplace mode** (`Marketplace__Enabled=true`). Nothing changes for single-dealer sites.

### Marketplace
- Dealers: sign-up at `/join` with owner approval, dealer list at `/dealers` and a page for each dealer
  (logo, address, hours, directions, "About us", all their cars, message form).
- Private sellers: sign-up at `/sell`, simplified "My adverts" admin. Adverts are checked by the site owner before
  going live (and again after changes); the owner can approve or send back with a note, and the seller is emailed.
- Each car shows who is selling it; enquiries, calls and WhatsApp go to that seller.
- Search filters for "Dealers only / Private sellers" and by dealer. Home page shows local dealers and
  "Sell your car" / "List your dealership".
- Sales and commission: sale price recorded when a car is marked sold, commission worked out from each seller's rate,
  monthly report per seller with CSV export, "mark paid".
- Owner admin: Dealers & sellers (approve, suspend, commission, details, logo), Adverts to check, list cars for any seller.
- Sellers only see and manage their own cars, enquiries, logins and imports. Suspended sellers are signed out and their
  cars hidden.
- Terms page and marketplace wording in the privacy notice (drafts - get them checked).

### Beta preview
- `Preview__Enabled=true`: "BETA" banner, hidden from search engines, and an empty site is filled with example cars
  (and sample dealers on a marketplace). Example cars are labelled "Example" and can't be enquired about.
  Turn the preview off at launch and the example cars are removed automatically; real cars are never touched.

### Upgrading
- Database changes are applied automatically on start (new `Sellers` table and columns).

## 1.0.0 - 2026-11-30

First release for live dealer websites.

### Website
- Car listings with search, filters, sorting and pages.
- Car pages with photo gallery, full specification, MOT history (DVSA) with a mileage check, and enquiry form.
- Home page with search, featured and latest cars, browse by make, and contact section.
- Contact page, privacy notice, SEO (descriptions, canonical links, social tags, schema.org `Car` data, sitemap, robots.txt).
- Mobile-friendly design with an app-style tab bar on phones.
- Dealer branding from settings: brand colour, logo, tagline, address with "Get directions", opening hours, WhatsApp, FCA wording.

### Dealer admin
- Add and edit cars, with number plate lookup (DVLA + DVSA).
- Photo upload: resized automatically, rotated the right way up, location data (EXIF) removed.
- Quick Available / Reserved / Sold / Draft status.
- Enquiries inbox with "mark replied", plus email notifications over SMTP.
- CSV stock import (add or update by registration) and export.
- Staff logins: add and remove logins, reset passwords, change your own password.
  Removing a login or changing a password signs that person out everywhere.
- Logo upload.

### Running it
- Docker and docker compose setup.
- Demo mode for a public demo site (shared login, nightly reset, emails off, hidden from search engines).
- Old enquiries deleted automatically after 12 months.
