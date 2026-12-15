FROM node:22.23.0-bookworm-slim AS build
WORKDIR /workspace
RUN corepack enable
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY sdk/scanner/web/package.json ./sdk/scanner/web/package.json
COPY frontend/admin-portal/bff/package.json ./frontend/admin-portal/bff/package.json
COPY frontend/admin-portal/package.json ./frontend/admin-portal/package.json
RUN pnpm install --frozen-lockfile
COPY frontend/admin-portal ./frontend/admin-portal
ARG VITE_TELEMETRY_ENABLED=false
ENV VITE_TELEMETRY_ENABLED=$VITE_TELEMETRY_ENABLED
RUN pnpm run admin:build

FROM nginx:1.30.7-alpine
ENV BFF_UPSTREAM=http://admin-bff:8080
ENV NGINX_ENVSUBST_FILTER=^BFF_UPSTREAM$
COPY frontend/admin-portal/docker/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /workspace/frontend/admin-portal/dist /usr/share/nginx/html/admin
EXPOSE 8080
