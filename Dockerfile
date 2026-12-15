FROM node:22.23.0-bookworm-slim AS build
WORKDIR /portal
ARG LINDE_DOCS_SITE_URL
ENV ASTRO_TELEMETRY_DISABLED=1 LINDE_DOCS_SITE_URL=${LINDE_DOCS_SITE_URL}
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY public/downloads/ public/downloads/
RUN corepack enable && pnpm install --frozen-lockfile
COPY astro.config.mjs tsconfig.json ./
COPY src/ src/
COPY scripts/ scripts/
COPY public/ public/
RUN pnpm build

FROM nginx:1.30.7-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /portal/dist/ /usr/share/nginx/html/
