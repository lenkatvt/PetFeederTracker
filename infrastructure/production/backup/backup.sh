#!/bin/sh
# One encrypted file with everything that cannot be made again. Only the private key on your own computer opens it.
set -eu
umask 077

KEEP_DAYS=14
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
name="petfeeder-$(date -u +%Y%m%d-%H%M%S).tar.gz.age"

mkdir "$work/data"
# Otherwise sqlite3 would make an empty database that the API cannot use.
[ -f /data/petfeeder.db ]
# A plain copy of a database in use can be broken, so the databases make their own copy.
sqlite3 /data/petfeeder.db ".timeout 10000" ".backup '$work/data/petfeeder.db'"
[ "$(sqlite3 "$work/data/petfeeder.db" 'PRAGMA integrity_check')" = ok ]
cp -r /data/photos "$work/data/photos"
[ ! -f /data/push-keys.json ] || cp /data/push-keys.json "$work/data/"
pg_dump -h keycloak-db -U keycloak -d keycloak -f "$work/keycloak.sql"
[ "$(psql -h keycloak-db -U keycloak -d keycloak -Atc "SELECT count(*) FROM realm WHERE name = 'petfeeder'")" = 1 ]

tar -czf "$work/all.tar.gz" -C "$work" data keycloak.sql
age -r "$BACKUP_KEY" -o "/backups/$name.part" "$work/all.tar.gz"
# The name appears only when the file is complete.
mv "/backups/$name.part" "/backups/$name"
# The host user fetches these files. They are encrypted.
chmod 644 "/backups/$name"

find /backups -name 'petfeeder-*.age' -mtime +$KEEP_DAYS -delete
echo "Back-up klaar: $name"
