# 7. Meldingen via Web Push vanuit de eigen API

**Status:** aanvaard, 25 december 2026

**Context:** gebruikers willen een herinnering als het tijd is om te voederen, ook als de app dicht is. Dat moet gratis zijn, en zo weinig mogelijk gegevens delen.

**Beslissing:** de API verstuurt zelf Web Push, de open standaard van browsers. Er komt geen extra dienst of account bij.

- `Lib.Net.Http.WebPush` (MIT) versleutelt en ondertekent de berichten met de cryptografie van .NET. `WebPush` viel af omdat het van het verouderde Portable.BouncyCastle afhangt.
- De inhoud is versleuteld: de pushdienst van Google, Mozilla, Apple of Microsoft ziet wel dat er een bericht is, maar niet wat erin staat.
- De API stuurt alleen naar bekende pushdiensten (`Push:Hosts`) en volgt geen doorverwijzingen. Anders kon een gebruiker de server verzoeken laten sturen naar andere computers in zijn netwerk.
- Het versturen wordt eerst genoteerd en dan gedaan. Valt de server net dan uit, dan mist er één melding, in plaats van dat ze elke minuut terugkomt.
- De teksten van meldingen staan in de API, omdat de app dicht kan zijn. Alle andere teksten blijven in de frontend.

**Gevolgen:** er komen alleen meldingen als de server draait. Op een iPhone of iPad werkt het pas als de app op het beginscherm staat. Een browser met een andere pushdienst moet eerst aan de lijst worden toegevoegd.
