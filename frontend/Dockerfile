FROM node:26-alpine AS build
WORKDIR /src
RUN npm install --global pnpm@12.10.1
COPY package.json pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile
COPY . .
ARG VITE_KEYCLOAK_URL
RUN VITE_KEYCLOAK_URL="$VITE_KEYCLOAK_URL" pnpm build

FROM caddy:2-alpine
COPY --from=build /src/dist /srv
