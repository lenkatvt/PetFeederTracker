# 3. Een portie is een waarde

**Status:** aanvaard

**Context:** een registratie neemt vaak de portie van het schema over. Als EF Core een portie als eigen entiteit ("owned") bewaart, mag hetzelfde object niet bij twee records horen en mislukt het opslaan.

**Beslissing:** `Portion` is een onveranderlijke record en wordt bewaard als `ComplexProperty`, in kolommen van de rij zelf.

**Gevolgen:** porties kunnen vrij gedeeld en vergeleken worden. Een wijziging aan het schema verandert nooit een registratie uit het verleden.
