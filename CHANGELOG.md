# Changelog

All notable changes. Dealer sites are pinned to a release tag (e.g. `v1.0.0`); see "Releases" in the README.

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
