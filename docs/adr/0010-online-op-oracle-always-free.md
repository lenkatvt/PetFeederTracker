# 10. Online op één server bij Oracle Always Free

**Status:** aanvaard, 25 december 2026

**Context:** de app moet gratis zijn en blijven werken als de pc van de beheerder uit is. Keycloak vraagt te veel geheugen voor de meeste gratis servers.

**Beslissing:**

- Eén kleine ARM-server (1 OCPU, 4 GB) bij Oracle Always Free, met Docker Compose in `infrastructure/production/`.
- Caddy is het enige deel dat het internet bereikt. Het regelt HTTPS en verdeelt één adres: `/` is de app, `/api` de API en `/auth` Keycloak.
- Keycloak gebruikt PostgreSQL, omdat zijn ingebouwde database niet voor echt gebruik bedoeld is. De beheerpagina's zijn alleen via een SSH-tunnel bereikbaar.
- De online realm wordt gemaakt uit dezelfde `petfeeder-realm.json`, zonder testgebruiker en met langere wachtwoorden.
- Elke dag maakt de server een back-up, versleuteld met een publieke sleutel van `age`. De geheime sleutel staat alleen bij de beheerder.

**Gevolgen:**

- Oracle geeft geen garantie: een gratis server kan vol, stilgezet of teruggenomen worden. Daarom moet de beheerder de back-ups zelf ophalen. Alles is gewone Docker, dus verhuizen kan.
- Er is geen mailserver. Een vergeten wachtwoord stelt de beheerder opnieuw in, en e-mailadressen worden niet gecontroleerd.
- Een gebruiker mag 300 verzoeken per minuut doen; daarna antwoordt de API met 429.

De stappen staan in [online-zetten.md](../online-zetten.md).
