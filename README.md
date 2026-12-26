# OrderFlow

Beställningssystem för restauranger med fokus på avhämtning. Kunden beställer från menyn och betalar vid
avhämtning. Personalen ser beställningarna och markerar dem som klara.

Byggt med ASP.NET Core (.NET 10), EF Core, PostgreSQL, React, TypeScript och Vite.
Exempelrestaurangen, Pizzeria Halvmånen, är påhittad.

## Förutsättningar

Instruktionerna gäller Windows 11 och PowerShell.

| Verktyg | Version | Installera |
| --- | --- | --- |
| .NET SDK | 10 | `winget install Microsoft.DotNet.SDK.10` |
| Node.js | 22.12 eller senare | `winget install OpenJS.NodeJS.LTS` |
| Docker Desktop | aktuell | `winget install Docker.DockerDesktop` |

Öppna ett nytt PowerShell-fönster efter installationen och starta Docker Desktop.

## Första gången

Kör allt från projektets rot.

**1. Skapa ett databaslösenord.** Det sparas i `.env` (läses av Docker Compose) och i .NET User Secrets (läses av
backend). Ingen av dem checkas in.

```powershell
$dbPassword = [guid]::NewGuid().ToString('N')
(Get-Content .env.example) -replace '^POSTGRES_PASSWORD=.*', "POSTGRES_PASSWORD=$dbPassword" | Set-Content .env
dotnet user-secrets set "ConnectionStrings:OrderFlow" "Host=localhost;Port=5432;Database=orderflow;Username=orderflow;Password=$dbPassword" --project backend/OrderFlow.Api
```

**2. Starta databasen.**

```powershell
docker compose up -d --wait
```

**3. Skapa en personalanvändare.** Kommandot skapar även tabellerna och menyn. Det frågar efter ett lösenord på
minst 12 tecken.

```powershell
dotnet run --project backend/OrderFlow.Api -- create-staff personal
```

Kör samma kommando igen för att byta lösenord på en befintlig användare.

**4. Installera frontendens paket.**

```powershell
npm install --prefix frontend
```

## Starta applikationen

```powershell
docker compose up -d
```

```powershell
# Fönster 1
cd backend/OrderFlow.Api
dotnet run
```

```powershell
# Fönster 2
cd frontend
npm run dev
```

- Kundsida: <http://localhost:5173>
- Personalsida: <http://localhost:5173/admin>

Backend lyssnar på `http://localhost:5080`. Vite skickar vidare allt under `/api` dit.

Stoppa servrarna med Ctrl+C och databasen med `docker compose down`. Data ligger kvar i en Docker-volym.

## Anpassa restaurangen

| Vad | Var |
| --- | --- |
| Namn, adress, telefon, öppettider, uppskattad tillagningstid | `Restaurant` i `backend/OrderFlow.Api/appsettings.json` |
| Kategorier, produkter och priser | `backend/OrderFlow.Api/menu.json` |
| Färger och typsnitt | Variablerna överst i `frontend/src/index.css` |
| Symbolen | `frontend/src/HalfMoon.tsx` och `frontend/public/favicon.svg` |

Starta om backend efter ändringar i de två första filerna.

`menu.json` är menyns källa och synkas till databasen när backend startar i utvecklingsläge. Ändringar direkt i
databasens menytabeller skrivs över. Produkter känns igen på `slug`, så behåll den när du byter namn eller pris. En
produkt som tas bort ur filen döljs, och gamla beställningar behåller sina namn och priser.

## Databasmigreringar

I utvecklingsläge körs migreringar automatiskt när backend startar. I andra miljöer är det avstängt och styrs av
`Database:InitializeOnStartup`.

```powershell
dotnet tool restore
dotnet ef migrations add <Namn> --project backend/OrderFlow.Api --output-dir Data/Migrations
dotnet ef database update --project backend/OrderFlow.Api
```

## Tester och kontroller

```powershell
dotnet test
npm run build --prefix frontend
npm run lint --prefix frontend
```

Integrationstesterna startar en egen tillfällig PostgreSQL-container. Docker Desktop måste vara igång, men din lokala
databas påverkas inte.

## Felsökning

- **`fail: ... __EFMigrationsHistory` första gången backend startar:** ofarligt. EF Core letar efter
  migreringshistoriken innan tabellen finns.
- **`password authentication failed`:** lösenordet i User Secrets skiljer sig från det som databasen skapades med. Att
  ändra `.env` ändrar inte en befintlig databas. För att börja om, kör `docker compose down -v` och sedan alla steg
  under *Första gången*. **Kommandot raderar alla lokala beställningar och användare.**
- **Port 5432 är upptagen:** ändra `POSTGRES_PORT` i `.env` och `Port` i connection string.
- **Inloggningen nekas trots rätt lösenord:** kontot låses i fem minuter efter fem misslyckade försök.
