# OrderFlow

OrderFlow is an ordering system for restaurants, focused on pickup. Customers order from the menu in the browser and pay
when they collect the food. Staff log in to see incoming orders and mark them as ready.

The backend is built with ASP.NET Core (.NET 10), EF Core and PostgreSQL, and the frontend with React, TypeScript and
Vite. The user interface is in Swedish, and the example restaurant, Pizzeria Halvmånen, is fictional.

## Features

**Customers** can:

- Browse the menu, opening hours and allergy information
- Add products to a cart and order with a name and phone number, without an account
- Get a confirmation with an order number, the total and an estimated pickup time

**Staff** can:

- Log in to a separate staff page
- Follow incoming orders in a list that refreshes automatically
- Mark orders as ready and review recently completed ones

## Getting Started

For local development, PostgreSQL runs in Docker. The backend and frontend run directly on your computer.

The instructions are written for Windows 11 and PowerShell. Run all commands from the repository root.

### Prerequisites

| Tool | Version | Install |
| --- | --- | --- |
| .NET SDK | 10 | `winget install Microsoft.DotNet.SDK.10` |
| Node.js | 22.12 or later | `winget install OpenJS.NodeJS.LTS` |
| Docker Desktop | Current | `winget install Docker.DockerDesktop` |

Open a new PowerShell window after the installation and start Docker Desktop.

### First-time setup

**1. Create a database password.** It is saved in `.env` for Docker Compose and in .NET User Secrets for the backend.
Neither is checked in.

```powershell
$dbPassword = [guid]::NewGuid().ToString('N')
(Get-Content .env.example) -replace '^POSTGRES_PASSWORD=.*', "POSTGRES_PASSWORD=$dbPassword" | Set-Content .env
dotnet user-secrets set "ConnectionStrings:OrderFlow" "Host=localhost;Port=5432;Database=orderflow;Username=orderflow;Password=$dbPassword" --project backend/OrderFlow.Api
```

**2. Start the database.**

```powershell
docker compose up -d --wait
```

**3. Create a staff account.** This also creates the tables and the menu. Choose a password of at least 12 characters
when asked.

```powershell
dotnet run --project backend/OrderFlow.Api -- create-staff personal
```

`personal` is the username. Run the command again to change the password.

**4. Install the frontend packages.**

```powershell
npm ci --prefix frontend
```

### Run the application

Start the database and the backend:

```powershell
docker compose up -d --wait
dotnet run --project backend/OrderFlow.Api
```

Start the frontend in a second window:

```powershell
npm run dev --prefix frontend
```

- Customer page: <http://localhost:5173>
- Staff page: <http://localhost:5173/admin>

The API listens on `http://localhost:5080`, and Vite forwards requests under `/api` to it.

Stop the servers with Ctrl+C and the database with `docker compose down`. The data is kept in a Docker volume.

## Configuration

| What | Where |
| --- | --- |
| Restaurant details, opening hours and estimated pickup time | `Restaurant` in `backend/OrderFlow.Api/appsettings.json` |
| Categories, products and prices | `backend/OrderFlow.Api/menu.json` |
| Colors and fonts | The variables at the top of `frontend/src/index.css` |
| Symbol | `frontend/src/HalfMoon.tsx` and `frontend/public/favicon.svg` |

Restart the backend after changing either JSON file. In development mode, the menu in the database is then updated from
`menu.json`, and any changes made directly in the menu tables are overwritten.

Products are matched by `slug`, so keep it when you change a name or price. Products removed from the file are hidden
from the menu. Existing orders keep their original names and prices.

## Security

- Staff accounts use ASP.NET Core Identity and cookie authentication. There is no public registration.
- Login, logout and staff actions that change data require a CSRF token.
- Accounts are locked for five minutes after five failed login attempts.
- Login attempts and orders are rate limited per IP address.
- The backend validates all orders and calculates prices from the database.

The application is set up for local development and has not been prepared for production use.

## Database Migrations

Existing migrations are applied automatically when the backend starts in development mode.
In other environments, this is controlled by `Database:InitializeOnStartup`, which is disabled by default.

When you change the data model, create a new migration with a descriptive name that reflects the change.
For example, `AddOrderNotes` would be appropriate after adding a notes field to the `Order` entity.

```powershell
dotnet tool restore
dotnet ef migrations add AddOrderNotes --project backend/OrderFlow.Api --output-dir Data/Migrations
```

To apply pending migrations manually:

```powershell
dotnet ef database update --project backend/OrderFlow.Api
```

## Testing

The backend tests use xUnit. Integration tests run against a temporary PostgreSQL container started by Testcontainers,
so Docker Desktop must be running. Your local database is not affected.

Stop the backend first, because the running process locks the build output on Windows.

```powershell
dotnet test
npm run build --prefix frontend
npm run lint --prefix frontend
```

## Publishing

Stop the frontend development server first, because publishing reinstalls the frontend packages.

```powershell
dotnet publish backend/OrderFlow.Api -c Release -o ./publish
```

This requires Node.js and builds the frontend into `publish/wwwroot`. The published application serves both the frontend
and the API, and needs only the ASP.NET Core 10 runtime. Start it from inside the `publish` folder with
`dotnet OrderFlow.Api.dll`.

Outside development mode, User Secrets are not loaded, so set the connection string with the environment variable
`ConnectionStrings__OrderFlow`. Login requires HTTPS.

## Troubleshooting

- **`fail: ... __EFMigrationsHistory` on first start:** Harmless. EF Core looks for the migration history before the
  table exists.
- **`password authentication failed`:** The password in User Secrets does not match the one the database was created
  with. Changing `.env` does not update an existing database. To start over, run `docker compose down -v` and repeat the
  [first-time setup](#first-time-setup). **This deletes all local orders and accounts.**
- **Port 5432 is in use:** Change `POSTGRES_PORT` in `.env` and `Port` in the connection string in User Secrets.
- **Login fails with the correct password:** The account may be locked. Wait five minutes and try again.
