#!/bin/bash
# Asks for the settings of the online app once, and invents the passwords. See ../../docs/online-zetten.md.
set -euo pipefail
cd "$(dirname "$0")"
[ ! -e .env ] || { echo "Er is al een .env. Die blijft zoals hij is."; exit 1; }

read -rp "Webadres zonder https://, bijvoorbeeld mijn-dieren.duckdns.org: " domain
[[ $domain =~ ^[a-z0-9-]+(\.[a-z0-9-]+)+$ ]] || { echo "Dit is geen geldig webadres."; exit 1; }
read -rp "Je e-mailadres, voor berichten over het certificaat en de meldingen: " email
[[ $email =~ ^[^[:space:]@\$\'\"]+@[^[:space:]@\$\'\"]+$ ]] || { echo "Dit is geen geldig e-mailadres."; exit 1; }
read -rp "Publieke sleutel voor de back-ups (begint met age1): " key
[[ $key =~ ^age1[a-z0-9]{58}$ ]] || { echo "Dit is geen publieke sleutel van age. Plak nooit de geheime sleutel."; exit 1; }

umask 077
mkdir -p backups
cat > .env <<SETTINGS
APP_DOMAIN=$domain
ADMIN_EMAIL=$email
BACKUP_KEY=$key
KEYCLOAK_ADMIN_PASSWORD=$(openssl rand -hex 24)
KEYCLOAK_DB_PASSWORD=$(openssl rand -hex 24)
SETTINGS
echo "Klaar. De instellingen en wachtwoorden staan in $(pwd)/.env. Deel dat bestand met niemand."
