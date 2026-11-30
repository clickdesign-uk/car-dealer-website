# Changelog

All notable changes. Dealer sites are pinned to a release tag (e.g. `v1.0.0`); see "Releases" in the README.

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
