# Animal Feeding Tracker

Zie wie welk dier al eten gaf, en wat er nog moet gebeuren.

Klaar: inloggen, profiel en instellingen, dieren beheren, voedingsschema's, voedingen registreren, het dashboard, groepen, meldingen en offline gebruik.

- [Architectuur](docs/architectuur.md), [testronde](docs/testronde.md), [huisstijl](docs/design/huisstijl.md), [beslissingen](docs/adr) en [woordenlijst](GLOSSARY.md)
- `backend/`: ASP.NET Core API met SQLite. `frontend/`: React. `infrastructure/`: Docker, lokaal en in `production/` voor online.
- [De app online zetten](docs/online-zetten.md)

## Lokaal starten

Nodig: Docker Desktop, Node.js 24 en pnpm. De [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) is handig, maar niet verplicht.

De commando's zijn voor PowerShell, telkens vanuit de hoofdmap van het project.

**1. Instellingen.** Eén keer kopiëren, daarna in `infrastructure/.env` een eigen wachtwoord voor de Keycloak-beheerder kiezen:

```powershell
Copy-Item infrastructure/.env.example infrastructure/.env
```

**2. Loginserver (Keycloak)**

Heb je al een container `petfeeder-keycloak`, start dan die:

```powershell
docker start petfeeder-keycloak
```

Anders maak je er een:

```powershell
docker compose -f infrastructure/docker-compose.yml up -d keycloak
```

Een Keycloak van vóór 25 december 2026 leest nieuwe instellingen niet vanzelf in. Werk hem één keer bij; je geeft dan de naam en het wachtwoord van de Keycloak-beheerder in. Accounts blijven bestaan. Heet je container anders, pas dan `petfeeder-keycloak` aan.

```powershell
docker cp infrastructure/keycloak-update.sh petfeeder-keycloak:/tmp/keycloak-update.sh
```

```powershell
docker exec -it petfeeder-keycloak bash /tmp/keycloak-update.sh
```

`docker compose` maakt ook de lokale testgebruiker `bob` uit `infrastructure/keycloak/petfeeder-realm.json`. Gebruik dat bestand nooit voor een server op het internet.

**3. API**, op http://localhost:5080. In Docker, zonder .NET te installeren:

```powershell
docker compose -f infrastructure/docker-compose.yml up api
```

Of met de .NET SDK:

```powershell
dotnet run --project backend/PetFeeder.Api
```

Beide manieren hebben een eigen database, dus je profiel en dieren verschillen. Na een wijziging in de code herstart je de API in Docker met `docker compose -f infrastructure/docker-compose.yml up -d --force-recreate api`.

**4. App**, op http://localhost:5173:

```powershell
pnpm --dir frontend install
```

```powershell
pnpm --dir frontend dev
```

## Testen

```powershell
dotnet test backend
```

```powershell
pnpm --dir frontend test
```

Mutatietests van de bedrijfsregels (minstens 80%, vanuit `backend/PetFeeder.Tests`): `dotnet tool restore`, daarna `dotnet stryker`.

## Database wijzigen

Pas de entiteiten aan en maak daarna een migratie, vanuit `backend`:

```powershell
dotnet ef migrations add NaamVanDeWijziging -p PetFeeder.Api -o Infrastructure/Persistence/Migrations
```

De API past nieuwe migraties toe wanneer ze start.

## Een diersoort toevoegen

1. Maak `backend/PetFeeder.Api/Content/species/<code>.json` met de naam, de tips en hun bronnen, in het Nederlands en het Engels. Neem een bestaand bestand als voorbeeld. Schrijf alleen wat in een betrouwbare bron staat.
2. Zet een vierkante tekening in `frontend/public/species/<code>.svg`.
3. Herstart de API. Klopt het bestand niet, dan start ze niet en zegt ze welk bestand fout is.

Pas je een tekst aan? Vergelijk ze met de bron en zet `lastReviewed` op vandaag.
