# 4. Foto's als kleine JPEG, zonder locatie

**Status:** aanvaard

**Context:** een foto van een telefoon bevat vaak de plaats waar ze genomen is. In een groep zou iedereen die kunnen lezen. Grote foto's kosten ook schijfruimte en data.

**Beslissing:** de app verkleint elke foto tot hoogstens 1024 pixels en maakt er een JPEG van. De API aanvaardt alleen JPEG tot 2 MB en verwijdert zelf alle metadata, want op de app alleen mag ze niet vertrouwen. Foto's staan als bestand naast de database en zijn enkel op te halen door wie het dier mag zien.

**Gevolgen:** geen extra bibliotheek voor beelden nodig. Een back-up moet ook de fotomap bevatten.
