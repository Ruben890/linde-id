import { startTelemetry } from './telemetry/runtime.js';
import { createServer } from 'node:http';
import { portalConfiguration } from './configuration/portal-configuration.js';
import { createPortalApp } from './app.js';

const telemetry = startTelemetry('identity-admin-portal-bff');
const configuration = portalConfiguration();
const server = createServer(
  { maxHeaderSize: configuration.http.maximumHeaderBytes },
  createPortalApp(configuration, telemetry),
);
server.requestTimeout = configuration.http.requestTimeoutMs;
server.headersTimeout = configuration.http.headersTimeoutMs;
server.maxConnections = configuration.http.maximumConnections;
server.listen(configuration.port, configuration.host, () => console.log('Portal BFF ready'));
for (const signal of ['SIGINT', 'SIGTERM'] as const) {
  process.on(signal, () => {
    server.close(() => {
      void telemetry?.shutdown();
    });
    server.closeAllConnections();
  });
}
