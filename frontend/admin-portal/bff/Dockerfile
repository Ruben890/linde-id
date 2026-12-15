FROM node:22.23.0-bookworm-slim AS build
WORKDIR /workspace
RUN corepack enable
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
COPY sdk/scanner/web/package.json ./sdk/scanner/web/package.json
COPY frontend/admin-portal/bff/package.json ./frontend/admin-portal/bff/package.json
COPY frontend/admin-portal/package.json ./frontend/admin-portal/package.json
RUN pnpm install --frozen-lockfile
COPY frontend/admin-portal/bff ./frontend/admin-portal/bff
RUN pnpm --filter @linde-id/admin-bff build
RUN pnpm --filter @linde-id/admin-bff deploy --prod --legacy /out

FROM node:22.23.0-bookworm-slim
WORKDIR /app
ENV NODE_ENV=production BFF_HOST=0.0.0.0 BFF_PORT=8080
COPY --from=build --chown=node:node /out ./
USER node
EXPOSE 8080
CMD ["node", "dist/server.js"]
