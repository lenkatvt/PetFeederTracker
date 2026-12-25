FROM alpine:3.22
RUN apk add --no-cache age postgresql17-client sqlite
COPY --chmod=755 backup.sh restore.sh /usr/local/bin/
# Waits first, because a new Keycloak needs a few minutes. Tries again after an hour when it fails.
CMD ["sh", "-c", "sleep 300; while true; do if backup.sh; then sleep 86400; else echo 'BACK-UP MISLUKT'; sleep 3600; fi; done"]
