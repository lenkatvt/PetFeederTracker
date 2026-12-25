# 8. Gebruikers verwijderen hun login zelf bij Keycloak

**Status:** aanvaard, 25 december 2026

**Context:** wie zijn account verwijdert, moet ook zijn login kwijtraken. Die staat bij Keycloak, niet in onze database.

**Beslissing:** de API wist eerst alle gegevens in de app. Daarna opent de app de ingebouwde pagina van Keycloak (`delete_account`), waar de gebruiker het wachtwoord opnieuw ingeeft en bevestigt.

We gaven de API geen sleutel om gebruikers in Keycloak te beheren. Lekt zo'n sleutel, dan zijn alle accounts in gevaar, en een andere loginserver kiezen wordt moeilijker.

**Gevolgen:**

- Stopt iemand op de pagina van Keycloak, dan zijn de gegevens weg maar bestaat de lege login nog. Bij een volgende login begint die persoon opnieuw, en kan het account opnieuw verwijderd worden.
- Keycloak heeft de actie `delete_account` en de rol `delete-account` nodig. Nieuwe servers krijgen die uit `petfeeder-realm.json`, bestaande met `keycloak-update.sh`.
- Bij het registreren vraagt Keycloak alleen nog een gebruikersnaam, e-mailadres en wachtwoord. De app gebruikt geen voor- en achternaam.
