# The same realm as on your own computer, but for one address on the internet and without the test user.
FROM alpine:3.22 AS realm
RUN apk add --no-cache jq
COPY keycloak/petfeeder-realm.json /realm.json
ARG APP_DOMAIN
RUN test -n "$APP_DOMAIN" && jq --arg app "https://$APP_DOMAIN" ' \
  del(.users) \
  | .attributes.frontendUrl = $app + "/auth" \
  | .sslRequired = "external" \
  | .passwordPolicy = "length(12) and notUsername and notEmail" \
  | .clients[0].redirectUris = [$app + "/*"] \
  | .clients[0].webOrigins = [$app] \
  | .clients[0].attributes["post.logout.redirect.uris"] = $app + "/*" \
  ' /realm.json > /petfeeder-realm.json && ! grep -q "localhost:5173" /petfeeder-realm.json

FROM quay.io/keycloak/keycloak:26.7.4
ENV KC_DB=postgres KC_HTTP_RELATIVE_PATH=/auth KC_HEALTH_ENABLED=true
RUN /opt/keycloak/bin/kc.sh build
COPY --from=realm /petfeeder-realm.json /opt/keycloak/data/import/petfeeder-realm.json
ENTRYPOINT ["/opt/keycloak/bin/kc.sh", "start", "--optimized", "--import-realm"]
