# OrderFlow

OrderFlow is an ordering system for restaurants, focused on pickup. Customers order from the menu in the browser and pay
when they collect the food. Staff log in to see incoming orders and mark them as ready.

The backend is built with ASP.NET Core (.NET 10) and EF Core, and the frontend with React, TypeScript and Vite. Data is
stored in PostgreSQL (default) or SQL Server, including Azure SQL Database. The user interface is in Swedish, and the example
restaurant, Pizzeria Halvmånen, is fictional.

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

For local development, the database runs in Docker. The backend and frontend run directly on your computer. The steps
below use PostgreSQL. To use SQL Server instead, complete them first and then see [Using SQL Server](#using-sql-server).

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

### Using SQL Server

SQL Server is an alternative to PostgreSQL. Each installation uses one database, chosen at startup. Switching does not
move any data, so each database has its own orders and staff accounts. The container needs an x64 computer and at least
2 GB of memory, and its Developer edition is only licensed for development and testing.

**1. Create a password.** SQL Server requires upper case, lower case and digits, so `Aa1` is added.

```powershell
$sqlPassword = [guid]::NewGuid().ToString('N') + 'Aa1'
$settings = @(Get-Content .env | Where-Object { $_ -notmatch '^MSSQL_SA_PASSWORD=' })
$settings + "MSSQL_SA_PASSWORD=$sqlPassword" | Set-Content .env
dotnet user-secrets set "ConnectionStrings:OrderFlowSqlServer" "Server=127.0.0.1,1433;Database=orderflow;User ID=sa;Password=$sqlPassword;TrustServerCertificate=True" --project backend/OrderFlow.Api
```

Use `127.0.0.1` rather than `localhost`, which can time out because the container only listens on IPv4.
`TrustServerCertificate=True` is only for the local container. Never use it against Azure.

**2. Start SQL Server.** PostgreSQL does not have to run.

```powershell
docker compose up -d --wait sqlserver
```

**3. Select it, create a staff account and start the backend.** The setting applies to the current PowerShell window.

```powershell
$env:Database__Provider = 'SqlServer'
dotnet run --project backend/OrderFlow.Api -- create-staff personal
dotnet run --project backend/OrderFlow.Api
```

Go back to PostgreSQL with `Remove-Item Env:Database__Provider`. Stop SQL Server with `docker compose stop sqlserver`.

## Configuration

| What | Where |
| --- | --- |
| Database: `PostgreSql` (default) or `SqlServer` | `Database:Provider`, or the environment variable `Database__Provider` |
| Connection string for PostgreSQL | `ConnectionStrings:OrderFlow` in User Secrets |
| Connection string for SQL Server and Azure SQL | `ConnectionStrings:OrderFlowSqlServer` in User Secrets |
| Restaurant details, opening hours and estimated pickup time | `Restaurant` in `backend/OrderFlow.Api/appsettings.json` |
| Categories, products and prices | `backend/OrderFlow.Api/menu.json` |
| Colors and fonts | The variables at the top of `frontend/src/index.css` |
| Symbol | `frontend/src/HalfMoon.tsx` and `frontend/public/favicon.svg` |

The backend does not start if the provider is unknown or its connection string is missing.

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

PostgreSQL and SQL Server have separate migrations, in `Data/Migrations` and `Data/Migrations/SqlServer`. **Every change
to the data model needs one migration for each**, with the same descriptive name. For example, `AddOrderNotes` would be
appropriate after adding a notes field to the `Order` entity.

```powershell
dotnet tool restore
dotnet ef migrations add AddOrderNotes --project backend/OrderFlow.Api --context OrderFlowDbContext --output-dir Data/Migrations -- --Database:Provider PostgreSql
dotnet ef migrations add AddOrderNotes --project backend/OrderFlow.Api --context SqlServerOrderFlowDbContext --output-dir Data/Migrations/SqlServer -- --Database:Provider SqlServer
```

The commands need the connection string of the selected database in User Secrets, but do not connect to it. Review both
migrations and run the tests against both databases. A test fails if a migration is missing. Never edit a migration that
has already been applied.

To apply pending migrations manually:

```powershell
dotnet ef database update --project backend/OrderFlow.Api --context OrderFlowDbContext -- --Database:Provider PostgreSql
dotnet ef database update --project backend/OrderFlow.Api --context SqlServerOrderFlowDbContext -- --Database:Provider SqlServer
```

Order numbers start at 1001 and are unique, but both databases can skip numbers, for example after a restart.

## Testing

The backend tests use xUnit. Integration tests run against a temporary database container started by Testcontainers,
so Docker Desktop must be running. Your local database is not affected.

Stop the backend first, because the running process locks the build output on Windows.

```powershell
dotnet test                              # PostgreSQL
$env:TEST_DATABASE = 'SqlServer'
dotnet test                              # The same tests against SQL Server
Remove-Item Env:TEST_DATABASE

npm run build --prefix frontend
npm run lint --prefix frontend
```

## Continuous Integration

GitHub Actions runs three jobs for pull requests and pushes to `main`. All of them must pass before merging.

- **Backend** builds the solution and runs the tests against PostgreSQL and then SQL Server.
- **Frontend** runs lint and build.
- **Publish** publishes the application, checks its contents and saves it as the artifact `orderflow-web` for 7 days.

## Publishing

Stop the frontend development server first, because publishing reinstalls the frontend packages.

```powershell
dotnet publish backend/OrderFlow.Api -c Release -o ./publish
```

This requires Node.js and builds the frontend into `publish/wwwroot`. The published application serves both the frontend
and the API, and needs only the ASP.NET Core 10 runtime. Start it from inside the `publish` folder with
`dotnet OrderFlow.Api.dll`.

The same published application works with both databases. Outside development mode, User Secrets are not loaded, so use
environment variables. Login requires HTTPS.

| Database | `Database__Provider` | Connection string |
| --- | --- | --- |
| PostgreSQL | `PostgreSql` (default) | `ConnectionStrings__OrderFlow` |
| SQL Server or Azure SQL | `SqlServer` | `ConnectionStrings__OrderFlowSqlServer` |

## Troubleshooting

- **`fail: ... __EFMigrationsHistory` on first start:** Harmless. EF Core looks for the migration history before the
  table exists.
- **`password authentication failed`:** The password in User Secrets does not match the one the database was created
  with. Changing `.env` does not update an existing database. To start over, run `docker compose down -v` and repeat the
  [first-time setup](#first-time-setup). **This deletes all local orders and accounts
  in both PostgreSQL and SQL Server.**
- **Port 5432 is in use:** Change `POSTGRES_PORT` in `.env` and `Port` in the connection string in User Secrets.
- **SQL Server stops right after it starts:** `MSSQL_SA_PASSWORD` in `.env` is missing or too weak. See
  `docker compose logs sqlserver`.
- **Port 1433 is in use:** Change `MSSQL_PORT` in `.env` and the port in the connection string in User Secrets.
- **Login fails with the correct password:** The account may be locked. Wait five minutes and try again.
