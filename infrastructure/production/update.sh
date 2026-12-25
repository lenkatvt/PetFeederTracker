#!/bin/bash
# Installs the newest version of the app, and security updates of everything around it.
set -euo pipefail
cd "$(dirname "$0")"
git pull --ff-only
# First a back-up, because a new version may change the database.
[ -z "$(docker compose ps -q backup)" ] || docker compose exec -T backup backup.sh
docker compose build --pull
docker compose up -d --remove-orphans
docker image prune -f > /dev/null
docker compose ps
