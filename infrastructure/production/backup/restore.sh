#!/bin/sh
# Replaces all data with that of a decrypted back-up. Used by ../restore.sh, which stops the app first.
set -eu
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

tar -xzf - -C "$work"
[ "$(sqlite3 "$work/data/petfeeder.db" 'PRAGMA integrity_check')" = ok ]
[ -s "$work/keycloak.sql" ]

# Everything or nothing. The schema goes first, because a newer Keycloak may have added tables.
psql -q -v ON_ERROR_STOP=1 --single-transaction -h keycloak-db -U keycloak -d keycloak \
  -c 'DROP SCHEMA public CASCADE; CREATE SCHEMA public;' -f "$work/keycloak.sql" > /dev/null
owner=$(stat -c %u:%g /data)
rm -rf /data/petfeeder.db /data/petfeeder.db-wal /data/petfeeder.db-shm /data/photos /data/push-keys.json
cp -r "$work/data/." /data/
chown -R "$owner" /data
echo "De gegevens zijn teruggezet."
