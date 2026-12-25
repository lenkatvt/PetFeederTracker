#!/bin/bash
# Puts back a back-up that you decrypted on your own computer: ./restore.sh back-up.tar.gz
set -euo pipefail
file=$(realpath "${1:?Gebruik: ./restore.sh back-up.tar.gz}")
cd "$(dirname "$0")"

read -rp "Dit vervangt ALLE huidige gegevens. Typ 'vervang' om door te gaan: " answer
[ "$answer" = vervang ] || { echo "Er is niets gewijzigd."; exit 1; }

# Also when the back-up turns out to be broken: then nothing has changed.
trap 'docker compose up -d' EXIT
docker compose stop api keycloak backup
docker compose up -d --wait keycloak-db
docker compose run --rm -T --no-deps backup restore.sh < "$file"
