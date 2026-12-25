# Testronde vóór het online zetten (25 december 2026)

Getest met een aparte, lege kopie van de app (eigen Keycloak en database) en vier testgebruikers.

## Resultaat

| Onderdeel | Hoe | Resultaat |
| --- | --- | --- |
| Rechten | 172 verzoeken als eigenaar, beheerder, lid, buitenstaander en zonder login | Niemand komt bij gegevens van een ander |
| Foute invoer | Ruim 230 verzoeken met onzin, te grote bestanden en vreemde adressen | Eén serverfout gevonden en hersteld |
| WCAG 2.2 AA | axe op alle pagina's, licht en donker, Nederlands en Engels | Geen meldingen meer |
| Schermen | 320, 768 en 1280 pixels breed, en tekst op 200% | Past, na een herstelling (zie onder) |
| Toetsenbord | Alle tabstops op vier drukke pagina's, en een dialoogvenster | Focus overal zichtbaar en niet bedekt door het menu |
| Offline | Volledig scenario in Edge, en ruim 80 keer van offline naar online | Voedingen worden bewaard en verstuurd |
| Pakketten | `pnpm audit` en `dotnet list package --vulnerable --include-transitive` | Geen bekende lekken, alle licenties zijn vrij te gebruiken |

## Hersteld

- Een schema met een lege beurt gaf een serverfout (500). Nu is het een gewone foutmelding (400).
- Een geboortedatum vóór 1900, zoals het jaar 0020, wordt geweigerd.
- Elke pagina heeft een eigen titel (`PageTitle`). Een nieuwe pagina begint bovenaan en krijgt de focus (`usePageFocus`), zodat een schermlezer haar aankondigt.
- Als de loginserver nooit antwoordt, bleef de app op "Even laden…" staan. Nu gaat ze na 10 seconden offline verder, en probeert ze het zelf opnieuw.
- Knoppen en velden hebben dezelfde duidelijke focusrand als de rest.
- Knoppen, keuzes, statussen en het menu lopen bij grote tekst door op een volgende regel.
- De dagknoppen op de voedingspagina bevatten hun zichtbare tekst ook in hun naam, voor wie met de stem bedient.

## Niet getest

- Met een echte schermlezer (NVDA, TalkBack, VoiceOver). Automatische controles vinden niet alles.
- Op een echte telefoon, en in Safari en Firefox.

## Te doen bij het online zetten

- Het aantal verzoeken per gebruiker begrenzen (zit in ASP.NET Core).
- Beveiligingsheaders instellen, waaronder een Content Security Policy.
- Alleen HTTPS, en een productierealm zonder testgebruikers.
- Back-ups van de database en van de sleutel voor meldingen.

## Aanvulling bij de diersoorten (25 december 2026)

De meting van tekst op 200% in de testronde klopte niet: de browser zoomde vanzelf uit, waardoor te brede pagina's niet opvielen. Een strengere meting vond negen bestaande pagina's waar op een smal scherm iets buiten beeld stak. Dat is hersteld. Daarna pasten alle gemeten pagina's op 320 en 375 pixels, met gewone en dubbele tekstgrootte, in beide talen.
