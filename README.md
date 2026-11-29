# Cardbooth Web Reservation System

A mobile-friendly reservation site for a Pokémon-themed photobooth ("cardbooth" — *be your own card*).
Built with Blazor WebAssembly (`.NET 8`), Tailwind CSS `3.4.17`, and interface-based services ready for Supabase integration.

## Solution Layout (Why Two Projects?)

- **`Cardbooth/`** (`Microsoft.NET.Sdk.Web`): The ASP.NET Core server host. Serves the outer HTML shell (`App.razor`), static files (`wwwroot/css/tailwind.css`), and route host (`Routes.razor`). No custom backend API or database secrets live here.
- **`Cardbooth.Client/`** (`Microsoft.NET.Sdk.BlazorWebAssembly`): The browser WebAssembly app. Contains all interactive pages (`Pages/Customer/`, `Pages/Vendor/`), components (`Components/Customer/`, `Components/Vendor/`, `Components/Shared/`), domain/form models (`Models/`), and services (`Services/`).

## Prerequisites & Local Setup

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- [Node.js](https://nodejs.org/) (only required when editing Tailwind styles; the built `Cardbooth/wwwroot/css/tailwind.css` is committed so `dotnet run` works without Node)

### Build Tailwind CSS (when editing `.razor`, `.cs`, or `Styles/tailwind.css`)

```powershell
npm install
npm run css:build
```

For live CSS rebuilds during development:

```powershell
npm run css:watch
```

### Run the Application

```powershell
dotnet run --project Cardbooth
```

Open the local URL printed in the terminal.

## Implemented Features (Tier 1 & Tier 2)

### Customer (`/`)
- Monthly `CalendarGrid` with open, selected, unavailable (struck-through + `aria-label`), and past date states.
- `BookingForm` with DataAnnotations validation: required fields, Philippine mobile number format (`09XXXXXXXXX` or `+639XXXXXXXXX`), operating hours bounds, and submit-time availability re-check.
- Cebu quick-fill venue suggestions (`3F, Ayala Malls Central Bloc, IT Park (CR8 Cebu)`, `USC AS Building`, `USC Talamban Campus`).
- Visual CSS-only card template picker and live `CardTemplatePreview` grouped into **Standard Themes**, **Holiday Special (Christmas)**, and **Pokémon Type Themes**.
- Seasonal Christmas strip and announcement banner controlled by `SiteSettings.ChristmasMode`.

### Vendor (`/vendor/login`, `/vendor`)
- Placeholder login screen (`/vendor/login`) and route-guarded dashboard (`/vendor`) with sign-out.
- Request list (desktop table + mobile cards) with status filter (`All`, `Pending`, `Approved`, `Declined`) and text+symbol `StatusBadge`.
- `Approve` (blocks date; disabled on already-blocked dates without auto-declining other pending requests), `Decline` (keeps date open), and `Cancel Booking` (sets approved request to `Declined` and removes its block).
- `BlockDateForm` to block manual dates (rest days/maintenance) and unblock manual blocks.

## Assumptions & Fake Services

- **Operating Hours:** Assumed `8:00 AM` to `10:00 PM` (`BookingRules.OpenTime` / `BookingRules.CloseTime`), subject to vendor confirmation.
- **Minimum Notice:** `BookingRules.MinNoticeDays = 0` (past dates disabled; today bookable).
- **Single-Day Availability:** One booth, one event per date.
- **Temporary In-Memory Backend:** `FakeCardboothStore` and `Fake*` services (`FakeAvailabilityService`, `FakeBookingService`, `FakeBlockService`, `FakeAuthService`) are marked with `// TODO:` comments for manual Supabase replacement. The placeholder vendor login provides UI navigation only, not real security.

## References & Inspirations

- **UI Layout & Card Design Inspiration:** Reference wireframes/mockups provided by the owner (calendar/date-picker states, split reservation layout, trading card anatomy). All card graphics in the app are original CSS-only placeholders; no Pokémon-owned images or third-party assets are included.
- **Code Style & Structure:** `vnnvncnt3/Vestige` (one-folder-per-page `.razor` + `.razor.cs` code-behind pattern; adapted to Blazor WebAssembly).
- **Request Triage Patterns:** `kworuu/civic-guard` (request table and approve/reject workflow concepts).
- **Calendar Component Ideas:** `tossnet/Blazor-Calendar` (MIT, monthly parameter/event inspiration; `CalendarGrid` is custom-built for `.NET 8`).
- **3D Card Hover Tilt & Glare Ideas:** `joshmurr/css-card` and the provided card-carousel hover snippet (CSS variable pointer-tracking tilt and perspective concepts; rewritten from scratch with touch/pointer support, accessible rotate buttons, and `prefers-reduced-motion`).
