# CB-Dex Web Reservation System

A mobile-friendly reservation site for **Cardbooth** (a Pokémon-themed photobooth) — *"Gotta Snap 'Em All!"*.
Built with **Blazor WebAssembly (`.NET 8`)**, **Tailwind CSS `3.4.17`**, and **Supabase** (PostgreSQL, Auth, Row Level Security, RPCs, and Realtime).

## Project Layout (Standalone Blazor WebAssembly)

- **`Cardbooth/`** (`Microsoft.NET.Sdk.BlazorWebAssembly`): Standalone browser WebAssembly app (`wwwroot/index.html`, `App.razor`, `Program.cs`). Contains customer and vendor pages (`Pages/`), modular `.razor` + `.razor.cs` code-behind components (`Components/`), models (`Models/`), Supabase service implementations (`Services/`), Data rows/mappers/session persistence (`Data/`), and SQL migrations (`database/`).
- **`vercel.json` & `build.sh`**: Static deployment configuration and SPA fallback rewrite rules for **Vercel**.

## Prerequisites & Local Setup

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- [Node.js](https://nodejs.org/) (for building Tailwind CSS)
- A configured [Supabase](https://supabase.com/) project with `Cardbooth/wwwroot/appsettings.json` pointing to your `Supabase:Url` and `Supabase:PublishableKey` (`sb_publishable_...` only — never commit secret/service-role keys).

### 1. Run Supabase SQL Migrations (in order)

Run the scripts in `Cardbooth/database/` in your Supabase **SQL Editor**:
1. `01_schema.sql` — core tables (`vendors`, `vendor_members`, `card_designs`, `booking_requests`, `blocked_dates`, `vendor_notifications`, `site_settings`)
2. `02_seed_core.sql` — initial vendor, site settings, and starter card templates
3. `03_rls.sql` — row-level security policies and minimal `GRANT` permissions
4. `04_functions.sql` — `SECURITY DEFINER` RPCs for booking submission, masked lookup, approval, declining, cancellation, and blocking
5. `05_notifications_realtime.sql` — realtime notification triggers and publication
6. `06_card_design_order.sql` — card catalog sort order
7. `07_categories_custom_colors_icons.sql` — dynamic `card_categories`, custom hex palette columns, and `icon_data_url`
8. `08_operating_hours_and_custom_availability.sql` — configurable Mon–Sat / Sunday hours (`10:00 AM – 10:00 PM`, Sunday `10:00 AM – 9:00 PM`) and `custom_date_hours` overrides

### 2. Build Tailwind CSS & Run Locally

```powershell
npm install
npm run css:build
dotnet run --project Cardbooth
```

Open the local URL printed in the terminal.

## Implemented Features

### Customer (`/` & `/track`)
- Monthly `CalendarGrid` with open, selected, unavailable (grey struck-through + `aria-label`), custom-hours indicators, and past date states.
- `BookingForm` with DataAnnotations + server RPC validation: Philippine mobile format (`09XXXXXXXXX` or `+639XXXXXXXXX`), dynamic per-date operating hours bounds (**10:00 AM – 10:00 PM** Mon–Sat, **10:00 AM – 9:00 PM** every Sunday, plus admin custom date overrides), Cebu quick-fill venues, double-submit protection, and top booking receipt with smooth auto-scroll.
- Interactive 3D-tilt `CardDesignShowcase` and `HolidayPromoDeck` (toggled via `ChristmasMode`).
- Self-service Booking Lookup & QR Ticket (`/track`) with phone number masking.

### Vendor (`/vendor/login` & `/vendor`)
- Supabase Auth login (`/vendor/login`) with `BrowserSessionPersistence`, verified against `vendor_members` and enforced server-side via PostgreSQL RLS.
- **Booking Requests:** Filterable table/cards (`All`, `Pending`, `Approved`, `Declined`) with `Approve` (blocks date), `Decline` (keeps date open), and `Cancel Booking` (restores open date).
- **Blocked Dates:** Interactive `BlockDateForm` calendar to add/remove manual blocks.
- **Card Catalog:** Add/edit/reorder templates, manage dynamic categories, pick custom hex palettes with a Canva-style color wheel, and upload transparent `.png`/`.svg` theme logos.
- **Settings:** Toggle Christmas Mode, edit weekly Mon–Sat and Sunday hours, configure custom availability hours per date, and **Change Admin Password** (re-verifies current password before updating Supabase Auth credentials).

## Deploying to Vercel

1. Connect this GitHub repository in **Vercel** (root directory `.`).
2. `vercel.json` automatically detects `framework: null`, runs `bash ./build.sh` (installs `.NET 8`, builds Tailwind CSS, runs `dotnet publish Cardbooth/Cardbooth.csproj -c Release -o release`), serves `release/wwwroot`, and rewrites client routes (`/vendor`, `/vendor/login`, `/track`) to `/index.html` so sub-page refreshes never return `404`.
3. Ensure `Cardbooth/wwwroot/appsettings.json` contains your live `Supabase:Url` and `Supabase:PublishableKey` (`sb_publishable_...`), and remember free-tier Supabase projects pause after 7 days of inactivity—restore from the Supabase dashboard if paused.
