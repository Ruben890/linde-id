import { installTelemetry } from './telemetry/http.js';
import type { TelemetryRuntime } from './telemetry/runtime.js';
import { PORTAL } from './constants/portal.js';
import express from 'express';
import type { Express } from 'express';
import type { PortalConfiguration } from './configuration/portal-configuration.js';
import { createPortalProxy } from './services/portal-proxy.js';
import { errors } from './middleware/errors.js';

export function createPortalApp(configuration: PortalConfiguration, telemetry?: TelemetryRuntime): Express {
  const app = express();
  app.disable('x-powered-by');
  installTelemetry(app, configuration.publicOrigin, telemetry);
  app.set('trust proxy', false);
  app.get('/health/live', (_request, response) => {
    response.sendStatus(200);
  });
  const route = new RegExp(`^/${configuration.version}/${PORTAL}(?:/[a-zA-Z0-9-]+)*$`);
  app.use((request, response, next) => {
    response.set({ 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff' });
    const started = performance.now();
    response.on('finish', () =>
      console.log(
        JSON.stringify({
          event: 'bff.http.completed',
          portal: PORTAL,
          method: request.method,
          status: response.statusCode,
          elapsedMs: Math.round(performance.now() - started),
        }),
      ),
    );
    if (
      request.headers.host !== new URL(configuration.publicOrigin).host ||
      (request.headers.origin && request.headers.origin !== configuration.publicOrigin) ||
      request.headers['sec-fetch-site'] === 'cross-site'
    ) {
      response.sendStatus(403);
      return;
    }
    if (
      !['GET', 'POST'].includes(request.method) ||
      !(request.path === `/${PORTAL}/config` || route.test(request.path))
    ) {
      response.sendStatus(404);
      return;
    }
    if (Number(request.headers['content-length'] ?? 0) > configuration.http.maximumBodyBytes) {
      response.sendStatus(413);
      return;
    }
    next();
  });
  app.use(createPortalProxy(configuration));
  app.use(errors);
  return app;
}
