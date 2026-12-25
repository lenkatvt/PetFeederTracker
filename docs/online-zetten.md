# De app online zetten op Oracle Always Free

Commando's met `PC` voer je uit in PowerShell op je eigen pc. Commando's met `SERVER` voer je uit nadat je met SSH bent ingelogd.

Vervang overal `SERVER-IP` door het openbare IP-adres van je server.

## 1. Sleutels maken (PC)

**Een sleutel om op de server in te loggen.** Kies een wachtwoordzin als erom gevraagd wordt.

```powershell
ssh-keygen -t ed25519 -f "$HOME\.ssh\petfeeder"
```

Toon het openbare deel. Dat heb je in stap 2 nodig.

```powershell
Get-Content "$HOME\.ssh\petfeeder.pub"
```

**Een sleutel voor de back-ups.**

```powershell
winget install FiloSottile.age
```

Open een nieuw PowerShell-venster.

```powershell
age-keygen -o "$HOME\petfeeder-backup.key"
```

Je ziet een regel met `Public key: age1...`. Die heb je in stap 5 nodig.

Bewaar het bestand `petfeeder-backup.key` ook op een tweede plaats, zoals een USB-stick of je wachtwoordkluis. **Zonder dat bestand kan niemand een back-up openen.** Zet het nooit op de server.

## 2. De server maken (Oracle)

Klik nergens op **Upgrade**: dan kun je kosten krijgen, en terugkeren kan niet.

1. Ga naar **Compute > Instances** en klik op **Create instance**.
2. **Name:** `petfeeder`.
3. **Image:** klik op **Change image**, kies **Ubuntu** en dan **Canonical Ubuntu 24.04**, zonder "Minimal".
4. **Shape:** klik op **Change shape**, kies **Ampere** en dan `VM.Standard.A1.Flex`. Zet **OCPU** op `1` en **geheugen** op `4` GB. Er moet *Always Free-eligible* bij staan.
5. **Networking:** laat een nieuw netwerk (VCN) en een nieuw **public subnet** maken. Zet het openbare IPv4-adres aan.
6. **SSH keys:** kies **Paste public keys** en plak de regel uit stap 1 die met `ssh-ed25519` begint.
7. **Boot volume:** laat de standaardgrootte staan.
8. Klik op **Create** en wacht tot de status **Running** is. Noteer het openbare IP-adres.

Krijg je **Out of capacity**? Er is dan tijdelijk geen plaats. Probeer het later opnieuw.

## 3. De poorten openzetten (Oracle)

1. Klik op de pagina van je server op het **subnet** en daarna op de **security list**.
2. Voeg twee **ingress rules** toe:

| Source CIDR | IP protocol | Destination port |
|---|---|---|
| `0.0.0.0/0` | TCP | `80` |
| `0.0.0.0/0` | TCP | `443` |

3. Pas de bestaande regel voor poort `22` aan. Zet bij **Source CIDR** je eigen internetadres met `/32` erachter, zodat alleen jij kunt inloggen. Verandert je internetadres, dan pas je deze regel opnieuw aan.

Zet geen andere poorten open.

## 4. Een webadres kiezen

1. Log in op [duckdns.org](https://www.duckdns.org).
2. Kies een naam, bijvoorbeeld `mijn-dieren`. Je adres wordt dan `mijn-dieren.duckdns.org`.
3. Vul bij **current ip** het IP-adres van je server in en klik op **update ip**.

Kies het adres goed: het later veranderen is lastig, omdat iedereen dan opnieuw moet inloggen en meldingen moet aanzetten.

## 5. De app installeren

Log in op de server. Typ `yes` als er gevraagd wordt of je de server vertrouwt.

```powershell
ssh -i "$HOME\.ssh\petfeeder" ubuntu@SERVER-IP
```

Haal de app op en bereid de server voor (SERVER). Dit duurt enkele minuten.

```bash
git clone https://github.com/lenkatvt/PetFeederTracker.git
cd PetFeederTracker/infrastructure/production
sudo ./server.sh
exit
```

Log opnieuw in met hetzelfde `ssh`-commando. Vul daarna je webadres, je e-mailadres en de **publieke** back-upsleutel in (SERVER).

```bash
cd PetFeederTracker/infrastructure/production
./setup.sh
docker compose up -d --build
```

De eerste keer duurt dit een hele tijd. Kijk daarna of alles draait:

```bash
docker compose ps
```

Open je webadres in de browser, maak een account en voeg een dier toe.

Iedereen die het adres kent, kan een account maken, maar ziet alleen zijn eigen dieren en groepen. Heeft iedereen een account? Zet registreren dan uit via [Accounts beheren](#accounts-beheren): **Realm settings > Login > User registration**.

## 6. De eerste back-up ophalen (PC)

De server maakt vijf minuten na de start en daarna elke dag een versleutelde back-up en bewaart er veertien. **Haal ze elke week op**, want als Oracle de server weghaalt, zijn de back-ups op de server ook weg.

```powershell
New-Item -ItemType Directory -Force "$HOME\petfeeder-backups"
```

```powershell
scp -i "$HOME\.ssh\petfeeder" "ubuntu@SERVER-IP:PetFeederTracker/infrastructure/production/backups/*.age" "$HOME\petfeeder-backups"
```

Meteen een extra back-up maken kan ook (SERVER):

```bash
docker compose exec backup backup.sh
```

## Een back-up terugzetten

Dit vervangt alle gegevens op de server.

1. Open de back-up op je pc. Vervang `BESTAND` door de naam van de back-up.

```powershell
age -d -i "$HOME\petfeeder-backup.key" -o "$HOME\petfeeder.tar.gz" "$HOME\petfeeder-backups\BESTAND"
```

2. Zet hem op de server.

```powershell
scp -i "$HOME\.ssh\petfeeder" "$HOME\petfeeder.tar.gz" ubuntu@SERVER-IP:
```

3. Zet de gegevens terug (SERVER) en wis daarna het geopende bestand.

```bash
cd PetFeederTracker/infrastructure/production
./restore.sh ~/petfeeder.tar.gz
rm ~/petfeeder.tar.gz
```

4. Wis het geopende bestand ook op je pc.

```powershell
Remove-Item "$HOME\petfeeder.tar.gz"
```

Verhuis je naar een nieuwe server, doe dan eerst stap 2 tot 5 (zonder een account te maken) en gebruik **hetzelfde webadres**. Na het terugzetten geldt voor de Keycloak-beheerder weer het oude wachtwoord.

## De app vernieuwen (SERVER)

Dit maakt eerst een back-up. Doe het bij een nieuwe versie, en minstens elke maand voor de beveiligingsupdates van Keycloak en de rest. Ubuntu werkt zichzelf bij en herstart zo nodig om 3.30 uur (servertijd).

```bash
cd PetFeederTracker/infrastructure/production
./update.sh
```

## Accounts beheren

De app verstuurt geen e-mail. Is iemand zijn wachtwoord kwijt, dan stel jij als beheerder een tijdelijk wachtwoord in.

1. Open een tunnel naar de server en laat het venster openstaan (PC).

```powershell
ssh -i "$HOME\.ssh\petfeeder" -L 8190:localhost:8190 ubuntu@SERVER-IP
```

2. Open `http://localhost:8190/auth/admin` in je browser. De lokale Keycloak op je pc gebruikt dezelfde poort, dus stop die eerst.
3. Log in als `admin`. Het wachtwoord staat op de server achter `KEYCLOAK_ADMIN_PASSWORD` in `.env`.
4. Kies links de realm **petfeeder**, open **Users**, kies de persoon en ga naar **Credentials > Reset password**.

Het beheer is vanaf het internet niet bereikbaar.

## Als er iets misgaat (SERVER)

```bash
docker compose ps
docker compose logs --tail 50 web api keycloak backup
```

- **Geen HTTPS-certificaat:** controleer of poort 80 en 443 openstaan en of het webadres naar het juiste IP-adres wijst.
- **`BACK-UP MISLUKT` bij `backup`:** lees de regel erboven en kijk met `df -h` of de schijf vol is.
