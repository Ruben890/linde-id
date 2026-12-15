import { createProxyMiddleware, proxyEventsPlugin } from 'http-proxy-middleware';
import type { RequestHandler } from 'express';
import { ServerResponse, type IncomingHttpHeaders } from 'node:http';
import type { PortalConfiguration } from '../configuration/portal-configuration.js';
import { upstreamTraceHeaders } from '../telemetry/runtime.js';
import { proxyFailure } from './proxy-failure.js';

const requestHeaders = [
  'accept',
  'content-type',
  'content-length',
  'cookie',
  'origin',
  'x-csrf-token',
  'idempotency-key',
  'if-match',
  'x-correlation-id',
];
const responseHeaders = new Set(['content-type', 'set-cookie', 'etag', 'retry-after', 'x-correlation-id']);

/** Route/origin authorization runs before this transport adapter. */
export function createPortalProxy(configuration: PortalConfiguration): RequestHandler {
  const middleware = createProxyMiddleware({
    target: configuration.apiOrigin,
    changeOrigin: true,
    followRedirects: false,
    proxyTimeout: configuration.http.upstreamTimeoutMs,
    ejectPlugins: true,
    plugins: [proxyEventsPlugin],
    on: {
      error: (_error, _request, response) => {
        if (response instanceof ServerResponse) proxyFailure(response);
        else response.destroy();
      },
      proxyReq: (outgoing, request, response) => {
        let length = 0;

        const limit = (chunk: Buffer): void => {
          length += chunk.length;
          if (length > configuration.http.maximumBodyBytes) {
            proxyFailure(response, 413);
            outgoing.destroy();
          }
        };

        request.on('data', limit);
        response.once('close', () => {
          request.off('data', limit);
          outgoing.destroy();
        });
      },
      proxyRes: (incoming, _request, response) => {
        for (const name of Object.keys(incoming.headers)) {
          if (!responseHeaders.has(name)) delete incoming.headers[name];
        }
        incoming.once('error', () => proxyFailure(response));
        response.once('close', () => incoming.destroy());
      },
    },
  });
  return (request, response, next) => {
    // Replace the incoming header bag before the library creates its ClientRequest.
    // This also excludes Expect, forwarding headers and browser-supplied Authorization.
    const headers: IncomingHttpHeaders = { ...upstreamTraceHeaders() };
    for (const name of requestHeaders) {
      if (request.headers[name] !== undefined) headers[name] = request.headers[name];
    }
    request.headers = headers;
    void Promise.resolve(middleware(request, response, next)).catch(() => proxyFailure(response));
  };
}
