# 5. Een dag wordt berekend uit de schemaversies

**Status:** aanvaard

**Context:** de status van een moment hangt af van de klok, de hoeveelheid en het schema. Een schema kan midden op de dag wijzigen.

**Beslissing:** we bewaren geen status. `FeedingDay` berekent de dag telkens opnieuw. Een moment hoort bij de versie die gold op het geplande tijdstip. Een maaltijd voor een oud moment telt mee voor het nieuwe moment met hetzelfde tijdstip, voer en dezelfde eenheid.

**Gevolgen:** na een wijziging in de namiddag blijft de ochtend kloppen. Wie iets te vroeg voedert en daarna het schema aanpast, krijgt niet de vraag om nog eens te voederen. Een nieuw schema geldt vanaf dat moment: beurten van eerder die dag tellen niet als te laat.
