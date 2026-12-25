# 2. Keycloak alleen voor inloggen

**Status:** aanvaard

**Context:** wachtwoorden zelf beheren is een risico. Keycloak vraagt wel ongeveer 800 MB geheugen, dus misschien moet het later vervangen worden.

**Beslissing:** Keycloak regelt registratie, login en wachtwoorden. De API kent alleen de `issuer` en de `audience` uit de configuratie. Rollen in groepen (Eigenaar, Beheerder, Lid) staan in onze eigen database.

**Gevolgen:** een andere OpenID Connect-provider vraagt een andere configuratie, een aanpassing van `lib/keycloak.ts` en `AuthProvider.tsx` in de frontend, en een plan om bestaande gebruikers te koppelen. We bewaren geen e-mailadres. Tokens staan alleen in het geheugen van de browser.
