# Woordenlijst

De code is Engels, de app is Nederlands of Engels.

| Term | In de app | Betekenis |
|---|---|---|
| UserProfile | Profiel | Iemand die de app gebruikt. Loginnaam en wachtwoord staan bij Keycloak. |
| Group | Groep | Mensen die samen voor dieren zorgen. Heeft altijd minstens één eigenaar. |
| GroupRole | Rol | Owner (Eigenaar), Manager (Beheerder) of Member (Lid). |
| GroupInvitation | Uitnodigingslink | Wie de link heeft, kan 7 dagen lang lid worden. |
| Assigned | Aan de beurt | Wie een voedingsmoment geeft, als dat is afgesproken. |
| Reminder | Herinnering | Melding vooraf, of als er nog niet genoeg gegeven is. |
| Push subscription | Toestel met meldingen | Het geheime adres waarop een browser meldingen ontvangt. |
| Animal | Dier | Privé voor de eigenaar, of gedeeld met één groep. |
| Species | Diersoort | Komt uit een JSON-bestand, niet uit de database. |
| VisibleAnimal | | Een dier samen met wat één gebruiker ermee mag doen. |
| WeightMeasurement | Gewicht | Eén gewicht per dier per dag. |
| FeedingSchedule | Voedingsschema | Eén versie van het schema. Een wijziging start een nieuwe versie. |
| FeedingMoment | Voedingsmoment | Een gepland moment: dagen, tijd en portie. |
| FeedingDay | Vandaag | Wat een dier op één dag moet krijgen en al kreeg, met de status per moment. |
| FeedingStatus | Status | Planned (Nog te voederen), Soon (Binnenkort), Overdue (Te laat), Partial (Gedeeltelijk) of Completed (Voltooid). |
| DoubleFeeding | Waarschuwing | Het dier kreeg deze maaltijd waarschijnlijk al. |
| Portion | Portie | Voer, hoeveelheid en eenheid samen. |
| FeedingRecord | Registratie | Voer dat een dier echt kreeg: een Meal (maaltijd) of Snack (tussendoortje). |
| Outbox | Wachtrij | Registraties die zonder verbinding gemaakt zijn en nog verstuurd moeten worden. Staat alleen op het toestel. |
