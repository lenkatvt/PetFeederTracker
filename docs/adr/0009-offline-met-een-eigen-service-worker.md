# 9. Offline met een eigen service worker en een wachtrij

**Status:** aanvaard, 25 december 2026

**Context:** in een stal of kelder is er niet altijd internet. De app moet dan openen, tonen wat er te doen is en voedingen registreren.

**Beslissing:**

- `public/sw.js` bewaart de app zelf. De build vult de lijst van bestanden in (`vite.config.ts`). Tijdens het ontwikkelen wordt niets bewaard.
- `react-query-persist-client` (MIT) en `idb-keyval` (Apache-2.0) bewaren geladen gegevens maximaal een week in IndexedDB.
- Registraties zonder verbinding komen in een aparte wachtrij. De app verstuurt die zolang ze open is.

We kozen niet voor `vite-plugin-pwa` met Workbox. Dat brengt tientallen pakketten mee, terwijl we al een eigen service worker voor meldingen hebben.

**Gevolgen:**

- Alleen wie op dit toestel ingelogd was, kan offline verder. Tokens worden nooit bewaard, alleen het id van de gebruiker.
- Uitloggen wist de gegevens en de wachtrij, en kan alleen met internet. Eindigt de sessie vanzelf, dan verdwijnen de gegevens, maar blijft de wachtrij staan tot dezelfde persoon weer inlogt.
- Is de app gesloten, dan wordt er niets verstuurd. De service worker heeft geen login, en iOS ondersteunt versturen op de achtergrond niet.
- Een nieuwe versie van de app begint met een lege opslag, omdat ze andere gegevens kan verwachten. De wachtrij blijft wel staan.
