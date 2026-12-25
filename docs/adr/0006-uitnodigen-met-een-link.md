# 6. Uitnodigen met een link

**Status:** aanvaard, 25 december 2026

**Context:** mensen moeten samen voor dieren kunnen zorgen. E-mails versturen vraagt een maildienst en het bewaren van adressen van mensen die de app nog niet gebruiken. Zoeken op naam laat vreemden elkaar vinden.

**Beslissing:** een eigenaar of beheerder maakt een link en stuurt die zelf door, bijvoorbeeld via WhatsApp.

- De link werkt 7 dagen en voor meerdere mensen. Je kunt alle links intrekken.
- De code in de link is willekeurig (256 bits). De database bewaart alleen een hash.
- De code staat achter het `#`. Browsers sturen dat deel niet naar servers, dus ze komt niet in logbestanden terecht.
- Wie de link gebruikt, ziet eerst de naam van de groep en kiest dan zelf.
- Iedereen begint als lid. Een eigenaar kan daarna de rol wijzigen, zodat een doorgestuurde link nooit beheerrechten geeft.
- Haalt een eigenaar iemand uit de groep, dan stoppen alle open links. Anders kon die persoon meteen terugkomen.

**Gevolg:** wie de link in handen krijgt, kan lid worden zolang hij werkt. De app waarschuwt daarvoor, en de ledenlijst toont wie erin zit.
