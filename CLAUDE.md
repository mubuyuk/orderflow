# OrderFlow

Ordering system for restaurants, focused on pickup. It is also a learning project for Azure, infrastructure, CI/CD,
security and operations, so prefer simple, readable code over advanced architecture.

## Stack

- Backend: ASP.NET Core minimal APIs on .NET 10, EF Core, PostgreSQL (Npgsql), ASP.NET Core Identity
- Frontend: React, TypeScript, Vite. Plain CSS, no router or state library
- Tests: xUnit, `WebApplicationFactory` and Testcontainers (real PostgreSQL)
- Docker Compose runs PostgreSQL only. Backend and frontend run directly on the machine

## Architecture

One monolithic backend, one frontend, one installation per restaurant. Vite serves the frontend in development. When
published, the backend serves it from `wwwroot`.

- `backend/OrderFlow.Api/Domain`: entities. `Order.Create` calculates the total
- `backend/OrderFlow.Api/Services`: `OrderService` (validation and order logic), contracts, restaurant options
- `backend/OrderFlow.Api/Endpoints`: `/api/*` (public), `/api/auth/*`, `/api/admin/*` (staff)
- `backend/OrderFlow.Api/Security`: Identity, cookies, CSRF filter, rate limits, `create-staff` command
- `backend/OrderFlow.Api/Data`: DbContext, migrations, menu sync
- `frontend/src/customer`, `frontend/src/admin`: the two pages. `main.tsx` picks one from the URL
- `frontend/src/api.ts`: all HTTP calls and API types

## Rules

- The backend calculates all prices from the database. Never accept a price from the client.
- Order lines store a copy of the product name and unit price. Never read them from `Products` for an existing order.
- Staff endpoints belong in the `/api/admin` group, which requires login. Every staff endpoint that changes something
  also needs `AntiforgeryFilter`. Add new ones to `SecurityTests`.
- Every account is a staff account. Adding customer accounts would require roles or policies first.
- `menu.json` is the source of truth for the menu and is matched by `slug`. The restaurant profile is in
  `appsettings.json`. Neither belongs in code.
- Only `/` and `/admin` return the frontend. Do not add a catch-all fallback, because unknown `/api` routes must return
  404. Map new pages explicitly in `Program.cs` and add them to `FrontendHostingTests`.
- No secrets in the repository. Use `.env` for Compose and .NET User Secrets for the backend.
- Use only fictional customer data, for example phone number 070-174 06 05.
- Code and identifiers are in English. All text shown to users is in Swedish.
- `api.ts` types are written by hand. Update them together with the backend contracts.

## Out of scope for now

Azure resources, Bicep, CI/CD, application Dockerfiles, online payment, delivery, customer accounts, SMS and email,
SignalR, product administration, multi-tenancy.

Avoid microservices, CQRS, MediatR, generic repositories and unnecessary abstractions or dependencies.

## Commands

Run from the repository root in PowerShell. First-time setup is in `README.md`.

```powershell
docker compose up -d                              # PostgreSQL
dotnet run --project backend/OrderFlow.Api        # API on http://localhost:5080
npm run dev --prefix frontend                     # App on http://localhost:5173

dotnet test                                       # Requires Docker
npm run build --prefix frontend                   # Type-check and build
npm run lint --prefix frontend

dotnet publish backend/OrderFlow.Api -c Release -o ./publish    # Backend and frontend. Requires Node.js

dotnet tool restore
dotnet ef migrations add <Name> --project backend/OrderFlow.Api --output-dir Data/Migrations
```

Stop `dotnet run` before building or testing on Windows, because the running process locks the build output.

## Working style

- Run the tests, the frontend build and lint before reporting work as done.
- Add tests for changes to pricing, validation, order status or access control.
- Do not commit or push unless asked.
