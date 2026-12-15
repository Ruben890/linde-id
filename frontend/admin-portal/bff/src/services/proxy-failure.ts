import type { ServerResponse } from 'node:http';

export function proxyFailure(response: ServerResponse, status = 502): void {
  if (response.destroyed || response.writableEnded) return;
  if (response.headersSent) {
    response.destroy();
    return;
  }
  response.removeHeader('Content-Length');
  response.removeHeader('Content-Encoding');
  response.writeHead(status, { 'Content-Type': 'application/problem+json' });
  response.end(JSON.stringify({ title: 'Servicio temporalmente no disponible', status }));
}
