# 1. SQLite, met één draaiende API

**Status:** aanvaard

**Context:** de app moet gratis te hosten zijn en is bedoeld voor gezinnen en kleine groepen.

**Beslissing:** alle gegevens staan in één SQLite-bestand. Er draait altijd precies één API die dat bestand gebruikt. Die past bij het opstarten zelf de migraties toe.

**Gevolgen:** geen databaseserver nodig, en een back-up is een kopie van één bestand. Een tweede API ernaast starten kan niet. Bedragen met decimalen tellen we op in C#, omdat SQLite ze als tekst bewaart.
