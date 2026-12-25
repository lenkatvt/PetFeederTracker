#!/bin/bash
# Brings an existing Keycloak up to date with keycloak/petfeeder-realm.json, which is only read by a new one.
# Users keep their login. Running it again does no harm. See ../README.md.
set -euo pipefail

read -rp "Keycloak-beheerder: " admin
read -rsp "Wachtwoord: " KC_CLI_PASSWORD
echo
export KC_CLI_PASSWORD

# Logs in for every command, so nothing about the login is stored in a file.
keycloak() {
  /opt/keycloak/bin/kcadm.sh "$@" --no-config --server http://localhost:8080 --realm master --user "$admin" -r petfeeder
}

# No first and last name: the app does not use them.
keycloak update users/profile -f - <<'JSON'
{
  "attributes": [
    {
      "name": "username",
      "displayName": "${username}",
      "permissions": { "view": ["admin", "user"], "edit": ["admin", "user"] },
      "validations": {
        "length": { "min": 3, "max": 255 },
        "username-prohibited-characters": {},
        "up-username-not-idn-homograph": {}
      }
    },
    {
      "name": "email",
      "displayName": "${email}",
      "required": { "roles": ["user"] },
      "permissions": { "view": ["admin", "user"], "edit": ["admin", "user"] },
      "validations": { "email": {}, "length": { "max": 255 } }
    }
  ]
}
JSON

# Users may delete their own login.
keycloak update authentication/required-actions/delete_account -s enabled=true
keycloak add-roles --rname default-roles-petfeeder --cclientid account --rolename delete-account

echo "Klaar."
