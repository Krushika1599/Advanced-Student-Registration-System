# Student Registration System

A working ASP.NET Web Forms (.NET Framework 4.8, C#) application: student self-registration
with email OTP verification, cascading Country/State/District dropdowns, photo upload,
duplicate email/mobile checks, and an admin-facing student list with search, sort, paging,
print, and Excel export.

## What's included and working

- `Database/Database.sql` — creates `StudentRegistrationDB`, the `Students` table with all
  constraints/indexes, and inserts 50 sample records.
- `Default.aspx` (+ `.cs` / `.designer.cs`) — registration form: validation, Email OTP
  verify/resend, cascading Country → State → District dropdowns (from `JS/locations.json`,
  no external API), intl-tel-input mobile field, photo upload with client + server side
  type/size validation, duplicate email/mobile checks, dashboard stat cards.
- `StudentList.aspx` (+ `.cs` / `.designer.cs`) — GridView with search (name/ID, email,
  country, course, date), column sorting, paging, delete (with confirm), view details modal,
  edit link, print-friendly layout, and Excel export via ClosedXML.
- `Success.aspx` — animated confirmation page showing the generated Student ID.
- `Helpers/` — `OTPGenerator.cs`, `StudentIdGenerator.cs`, `EmailHelper.cs`, `ExcelExporter.cs`.
- `EmailTemplates/` — HTML templates for the OTP email and the admin notification email.
- `CSS/style.css`, `JS/custom.js`, `JS/locations.json` — Bootstrap 5 based glassmorphism UI,
  gradients, toasts, loading spinner, dark mode toggle, search highlighting.
- `Web.config` — connection string, SMTP settings (placeholders), upload limits, custom errors.
- `Global.asax`, `Error.aspx` — basic app-level error handling and a friendly error page.

## Setup

1. Run `Database/Database.sql` in SQL Server Management Studio (SQL Server 2022).
2. Open `StudentRegistrationSystem.csproj` in Visual Studio 2022.
3. In `Web.config`, update:
   - `connectionStrings` → your SQL Server instance name.
   - `appSettings` → your real SMTP username/app password and admin email.
4. Restore NuGet packages (`Tools → NuGet Package Manager → Restore`, or run
   `Install-Package ClosedXML` in the Package Manager Console if the reference doesn't resolve —
   the `.csproj` HintPaths assume a standard NuGet package layout, and VS will fix the paths
   automatically on restore).
5. Set `Default.aspx` as the start page and run (F5).

## Scope note — please read

The original spec's "Additional Features" list (login page + admin dashboard, forgot
password/change password, activity log, QR code + downloadable ID card generation, PDF
profile export, Excel *import*, dark-mode persistence, auto-save drafts, per-student print,
charts widget, etc.) amounts to a second, separate application on top of the registration
system itself. Building all of it, fully working and tested, isn't realistic in a single
pass — so this delivery focuses on a complete, compiling **core system**: registration with
OTP + validations, the database, and the searchable/sortable/exportable/printable student
list, all working end to end.

If you tell me which 2–3 of those extra features matter most to you, I can build those next
as a solid follow-up (e.g. a login/admin-dashboard layer, or QR code + ID card generation,
are each a reasonably scoped addition on their own).
