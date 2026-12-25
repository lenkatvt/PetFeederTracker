# Architectuur (fase 2)

Status: goedgekeurd.

## 1. Overzicht

```
Browser (React-PWA)
   └── één adres (reverse proxy; lokaal de Vite-proxy)
         ├── /      frontend (statische bestanden)
         ├── /api   ASP.NET Core API ── SQLite, foto's, JSON per diersoort
         └── /auth  Keycloak
```

- Eén API en één database. Geen microservices en geen RabbitMQ: één klein team en weinig gebruikers.
- De frontend toont en verzamelt; de backend beslist (rechten, status, dubbel voederen).
- Lokaal draait Keycloak nu op `http://localhost:8190`, zonder `/auth`. Online staat het onder `/auth`.

## 2. Mappenstructuur

```
PetFeederTracker/
├── backend/
│   ├── PetFeeder.Api/
│   │   ├── Controllers/      HTTP in en uit, DTO's
│   │   ├── Services/         één methode per use case, transacties
│   │   ├── Domain/           entiteiten, regels, statusberekening, repository-interfaces
│   │   ├── Infrastructure/   EF Core, repositories, push, foto's, inlezen van JSON
│   │   └── Content/species/  één JSON-bestand per diersoort
│   └── PetFeeder.Tests/      unit-, integratie- en architectuurtests
├── frontend/src/             pages, components, hooks, services, model, lib
├── infrastructure/           docker-compose, Keycloak-realm, reverse proxy
└── docs/                     deze documentatie, adr/, GLOSSARY.md
```

Eén backendproject met mappen in plaats van vier projecten. Een architectuurtest bewaakt dat `Domain` niets weet van EF Core of ASP.NET.

## 3. Databasemodel

```mermaid
erDiagram
    UserProfile ||--o{ GroupMembership : heeft
    Group ||--o{ GroupMembership : heeft
    Group ||--o{ GroupInvitation : heeft
    UserProfile ||--o{ Animal : bezit
    Group |o--o{ Animal : deelt
    Animal ||--o{ WeightMeasurement : heeft
    Animal ||--o{ FeedingSchedule : heeft
    FeedingSchedule ||--|{ FeedingMoment : bevat
    Animal ||--o{ Feeding : kreeg
    FeedingMoment |o--o{ Feeding : vervult
    UserProfile |o--o{ Feeding : registreerde
    UserProfile ||--o{ ReminderSetting : kiest
    Animal ||--o{ ReminderSetting : heeft
    UserProfile ||--o{ PushSubscription : heeft
```

| Tabel | Belangrijkste velden |
|---|---|
| UserProfile | Id, IdentitySubject (id uit het token), DisplayName, PhotoId, Language, Theme, TimeZone |
| Group | Id, Name, TimeZone |
| GroupMembership | GroupId, UserId, Role (Owner, Manager, Member) |
| GroupInvitation | TokenHash, GroupId, ExpiresAt. Intrekken verwijdert de rij |
| Animal | Id, OwnerId, GroupId (leeg = privé), Name, SpeciesCode, BirthDate, Sex, Colors, Breed, Notes, MedicalNotes, PhotoId |
| WeightMeasurement | AnimalId, MeasuredOn, Grams |
| FeedingSchedule | AnimalId, ValidFrom, ValidUntil |
| FeedingMoment | ScheduleId, DaysOfWeek, TimeOfDay, FoodType, Amount, Unit, Notes, AssignedUserId (optioneel) |
| Feeding | Id (gemaakt door de app), AnimalId, FeedingMomentId, PlannedDate, Kind (Meal, Snack), FedByUserId, RegisteredByUserId, FedAt, RegisteredAt, Amount, Unit, FoodType, Notes, DeletedAt |
| ReminderSetting | UserId, AnimalId, MinutesBefore, OverdueAfterMinutes. Leeg betekent geen melding; zonder rij gelden 15 en 30 minuten |
| PushSubscription | Endpoint, UserId, PublicKey, AuthSecret, SavedAt. Hoogstens 10 per gebruiker |
| SentReminder | UserId, AnimalId, PlannedAt, Kind. Voorkomt dubbele meldingen en verdwijnt na drie dagen |

Bewuste keuzes:

- **Een gewijzigd schema krijgt een nieuwe versie.** Anders verandert de geschiedenis van vorige week mee.
- **Gewicht is een lijst metingen.** Een grafiek kan later zonder migratie; het profiel toont de laatste meting.
- **We bewaren geen e-mailadres.** Dat staat in Keycloak en we hebben het niet nodig.
- **Tijdstippen staan in UTC**, geplande tijden in de tijdzone van de groep of eigenaar. Zo klopt het ook bij de zomertijd.
- **SQLite** draait in WAL-modus met één API-instantie. Sorteren en optellen van `decimal` doen we in C#, omdat SQLite dat type niet echt kent.

## 4. Statusberekening

Per gepland moment telt de backend alle gekoppelde maaltijden op. Snacks tellen niet mee.

| Status van een moment | Voorwaarde |
|---|---|
| Voltooid | minstens 90% van de geplande hoeveelheid gegeven |
| Gedeeltelijk | meer dan 0, minder dan 90% |
| Achterstallig | niets gegeven en de tijd is voorbij |
| Binnenkort | niets gegeven, gepland binnen 60 minuten |
| Nog te voederen | niets gegeven, later vandaag |

De dag is voltooid als alle momenten van die dag voltooid zijn. 90% en 60 minuten zijn instellingen, geen vaste waarden in de code.

**Dubbel voederen:** is het moment al voltooid of gaf iemand minder dan 60 minuten geleden eten, dan antwoordt de API met `409` en wie dat was. De gebruiker kan bevestigen en alsnog registreren.

- Twee soorten voer op hetzelfde tijdstip zijn twee momenten. Die geven geen waarschuwing over elkaar.
- Snacks geven geen waarschuwing en tellen er ook niet voor mee.
- De controle en het opslaan gebeuren in één transactie. Tikken twee mensen tegelijk, dan krijgt één van hen de waarschuwing.
- De instellingen staan in `appsettings.json` onder `Feeding`.

## 5. API-endpoints

| Methode en pad | Doel |
|---|---|
| `GET, PUT, DELETE /api/me` | Profiel en voorkeuren, account verwijderen |
| `PUT, DELETE /api/me/photo` | Profielfoto |
| `GET /api/users/{id}/photo` | Foto van jezelf of van iemand uit je groepen |
| `GET /api/me/export` | Eigen gegevens als JSON, met foto's |
| `GET /api/feedings/recent` | De laatste vijf registraties van alle zichtbare dieren |
| `GET, POST /api/animals` | Mijn zichtbare dieren, toevoegen |
| `GET, PUT, DELETE /api/animals/{id}` | Profiel van een dier |
| `PUT, GET /api/animals/{id}/photo` | Foto, alleen voor wie het dier mag zien |
| `PUT /api/animals/{id}/group` | Delen met een groep of weer privé maken |
| `GET /api/schedules` | Huidige schema's van alle zichtbare dieren |
| `GET, PUT /api/animals/{id}/schedule` | Voedingsschema. Zonder beurten opslaan beëindigt het schema |
| `GET /api/feeding-days?date=` | Wat elk zichtbaar dier vandaag of op die dag moet krijgen en al kreeg, met status en de eerstvolgende beurt |
| `GET, POST /api/animals/{id}/feedings` | Geschiedenis (per pagina), registreren |
| `DELETE /api/feedings/{id}` | Ongedaan maken |
| `GET, PUT /api/animals/{id}/reminder` | Mijn reminder voor dit dier |
| `GET, POST /api/groups` | Mijn groepen, aanmaken |
| `PUT, DELETE /api/groups/{id}` | Naam wijzigen, groep verwijderen |
| `PUT, DELETE /api/groups/{id}/members/{userId}` | Rol wijzigen, verwijderen of zelf vertrekken |
| `POST, DELETE /api/groups/{id}/invitations` | Uitnodigingslink maken, alle links intrekken |
| `POST /api/invitations/view` | Zien voor welke groep een link is |
| `POST /api/invitations/accept` | Uitnodiging aannemen |
| `GET /api/species`, `GET /api/species/{code}` | Diersoorten en hun informatie |
| `PUT, DELETE /api/push-subscriptions` | Pushmeldingen aan of uit op dit toestel |
| `GET /api/push-subscriptions/key` | Publieke sleutel van de server |
| `POST /api/push-subscriptions/test` | Testmelding sturen |

Fouten komen terug als `ProblemDetails`.

## 6. Login en rechten

- Login via Keycloak met Authorization Code en PKCE. Tokens staan alleen in het geheugen van de browser.
- De API controleert handtekening, uitgever en audience (`petfeeder-api`) van elk token.
- De API kent alleen "een uitgever" en "een audience" uit de configuratie; de frontend gebruikt Keycloak op één plaats. Overstappen op een andere loginprovider blijft dus klein werk.
- De **weergavenaam** wijzig je in onze app. Het **wachtwoord** wijzig je op de pagina van Keycloak. De API heeft zo geen beheerdersrechten op Keycloak nodig.
- Rollen per groep staan in onze database, niet in Keycloak.

| Actie | Lid | Beheerder | Eigenaar |
|---|---|---|---|
| Dieren en geschiedenis bekijken | ja | ja | ja |
| Voeding registreren, eigen registratie ongedaan maken | ja | ja | ja |
| Dieren en schema's aanpassen, andermans registratie verbeteren | nee | ja | ja |
| Mensen uitnodigen (ze worden altijd eerst lid) | nee | ja | ja |
| Rollen wijzigen, groep verwijderen | nee | nee | ja |

Een privédier is alleen zichtbaar voor de eigenaar. Alleen de eigenaar van een dier deelt of verwijdert het. Wie de groep verlaat of eruit gehaald wordt, neemt de eigen dieren mee; die worden weer privé. Wat je niet mag zien geeft `404`, wat je wel ziet maar niet mag doen `403`.

Bij het verwijderen van een account verdwijnen alle eigen dieren, ook de gedeelde, met hun schema's, geschiedenis en foto's. Registraties bij dieren van anderen blijven staan zonder naam. De enige eigenaar van een groep met andere leden maakt eerst iemand anders eigenaar of verwijdert de groep. De login verwijdert de gebruiker daarna zelf op de pagina van Keycloak ([ADR 8](adr/0008-login-verwijderen-bij-keycloak.md)).

## 7. Informatie per diersoort (JSON)

```json
{
  "code": "tortoise",
  "name": { "nl": "Landschildpad", "en": "Tortoise" },
  "lastReviewed": "2026-12-25",
  "sections": {
    "general": [], "feeding": [], "attention": [], "care": [],
    "avoid": [
      { "text": { "nl": "...", "en": "..." }, "sourceIds": ["huisdierwijzer"] }
    ]
  },
  "sources": [{ "id": "huisdierwijzer", "title": "...", "publisher": "...", "url": "https://..." }]
}
```

- De API leest en controleert alle bestanden bij het opstarten. Een ontbrekende vertaling, sectie of bron stopt het opstarten met een duidelijke fout.
- Een nieuwe diersoort is een nieuw bestand en een tekening. Geen databasewijziging.
- Elke uitspraak verwijst naar een bron. `lastReviewed` is de dag waarop de teksten het laatst met de bronnen vergeleken zijn.
- De frontend vraagt alleen informatie op voor de soort van een dier dat de gebruiker mag zien.
- Boven de tips staat dat ze geen advies van een dierenarts vervangen. Bij "Niet geven" staat het nummer van het Antigifcentrum.

### Keuzes waar bronnen elkaar tegenspreken

| Soort | Keuze | Waarom |
|---|---|---|
| Kip | Geen etensresten | De Huisdierwijzer raadt ze aan, maar volgens OVAM en LICG zijn ze verboden, ook voor particulieren. |
| Degoe | Geen fruit, en geen getal voor de korrels | Degoes krijgen snel suikerziekte. Over de hoeveelheid korrels verschillen de bronnen. |
| Fret | Alleen frettenvoer | Kittenvoer is volgens RSPCA Australia alleen een noodoplossing. |
| Hamster | Eén per kooi | Alleen voor sommige dwerghamsters noemt één bron samenleven mogelijk. |

## 8. Offline

1. De service worker bewaart de app zelf; eerder geladen gegevens staan in IndexedDB.
2. Een registratie zonder internet krijgt een eigen id en komt in een wachtrij, zichtbaar als "wacht op synchronisatie".
3. Zodra er internet en een geldige login is, wordt de wachtrij verstuurd. Hetzelfde id twee keer versturen maakt geen dubbele registratie.
4. Voederden twee mensen offline hetzelfde dier, dan blijven beide registraties staan, want beide zijn echt gebeurd. Wie de registratie verstuurt, krijgt een waarschuwing.
5. Uitloggen wist de lokale gegevens. Staan er nog registraties in de wachtrij, dan waarschuwt de app eerst.

6. Weigert de server een registratie, bijvoorbeeld omdat het dier verwijderd is, dan ziet de gebruiker dat.

Alleen registreren werkt offline. Dieren en schema's aanpassen kan enkel online. Zo'n formulier opent pas met de nieuwste gegevens, zodat niemand ongemerkt het werk van een ander overschrijft.

Offline berekent de app zelf de status van vandaag, met de klok van het toestel (`frontend/src/model/offlineDays.ts`). De regels zijn dezelfde als onder `Feeding` in `appsettings.json`; wie ze daar wijzigt, wijzigt ze ook hier. Keuzes en gevolgen staan in [ADR 9](adr/0009-offline-met-een-eigen-service-worker.md).

## 9. Reminders

Een achtergrondtaak in de API kijkt elke minuut welke reminders nodig zijn en verstuurt Web Push. Is het dier intussen gevoederd, dan vervalt de reminder.

- Iedereen kiest per dier zelf: vooraf (standaard 15 minuten) en als er nog niet genoeg gegeven is (standaard na 30 minuten).
- Is iemand aan de beurt, dan krijgt alleen die persoon de melding vooraf. De melding dat er iets ontbreekt gaat naar iedereen.
- Een melding die meer dan 15 minuten te laat zou zijn, bijvoorbeeld na een storing, wordt niet meer verstuurd.
- Uitloggen zet de meldingen op dat toestel uit.
- De API maakt bij de eerste start een sleutelpaar in `Push:KeyFile`. Neem dat bestand mee in de back-up: zonder dat moet iedereen meldingen opnieuw aanzetten. Zet online `Push:Subject` op een adres waarop de beheerder bereikbaar is.

Dit vraagt een server die altijd aanstaat, en op iPhone een geïnstalleerde app (iOS 16.4 of nieuwer).

## 10. Extra's in dit voorstel

| Extra | Wanneer |
|---|---|
| Voederen met één tik, met "Ongedaan maken" | Eerste versie |
| Snacks apart registreren | Eerste versie |
| Waarschuwing bij dubbel voederen | Eerste versie |
| Uitnodigen via link | Bij groepen |
| Voederbeurt aan iemand toewijzen ("Femke didn't feed ekko yet") | Bij groepen |
| "Friends" toont de mensen uit je groepen, zonder vriendschapsverzoeken | Bij groepen |
| Locatiegegevens uit foto's verwijderen | Eerste versie |

## 11. Hosting

Gekozen: Oracle Always Free, zie [ADR 10](adr/0010-online-op-oracle-always-free.md). De vergelijking:

| Optie | Werkt als jouw pc uit is | Keycloak past | Opmerking |
|---|---|---|---|
| Je eigen pc | nee | ja | Goed om te testen |
| Oude laptop, mini-pc of Raspberry Pi die aan blijft | ja | ja, vanaf 4 GB | Geen abonnement, wel stroom |
| Oracle Always Free | ja | ja | Niet gegarandeerd: vaak vol, inactieve servers kunnen worden teruggenomen |
| Google Cloud e2-micro | ja | nee, 1 GB geheugen | Alleen in de VS; andere login nodig |

Tailscale Funnel kan bij de eerste drie een gratis HTTPS-adres geven, zonder domeinnaam.
Moet Keycloak weg, dan is het gratis plan van Auth0 de eerste vervanger.

In elke optie hoort een dagelijkse back-up van de SQLite-database, de foto's en de Keycloak-gegevens.

## 12. Vast te leggen beslissingen (ADR)

1. SQLite met één API-instantie.
2. Keycloak voor login, groepsrollen in onze database.
3. Offline registraties: beide bewaren in plaats van de laatste laten winnen.
4. PWA met Web Push vanuit de eigen API.
