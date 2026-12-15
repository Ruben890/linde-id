import { Router, raw, type ErrorRequestHandler } from 'express';
import { rateLimit } from 'express-rate-limit';

export function telemetryRelay(origin: string, endpoint: URL): Router {
  const router = Router();
  router.use((request, response, next) => {
    if (
      request.headers.host !== new URL(origin).host ||
      request.headers.origin !== origin ||
      request.headers['sec-fetch-site'] === 'cross-site'
    ) {
      response.sendStatus(403);
      return;
    }
    next();
  });
  // A single bounded bucket per process; no IP identifiers or unbounded client map.
  router.use(
    rateLimit({
      windowMs: 60000,
      limit: 60,
      keyGenerator: () => 'browser',
      standardHeaders: true,
      legacyHeaders: false,
    }),
  );
  router.post(
    '/',
    raw({ type: 'application/json', limit: '64kb', inflate: false }),
    async (request, response) => {
      if (!Buffer.isBuffer(request.body)) {
        response.sendStatus(415);
        return;
      }
      try {
        const result = await fetch(new URL('v1/traces', endpoint), {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: new Uint8Array(request.body),
          signal: AbortSignal.timeout(3000),
          redirect: 'error',
        });
        await result.body?.cancel();
        response.sendStatus(result.ok ? 204 : 503);
      } catch {
        response.sendStatus(503);
      }
    },
  );

  const rejectBody: ErrorRequestHandler = (error: unknown, _request, response, next) => {
    if (response.headersSent) {
      next(new Error('Telemetry request rejected'));
      return;
    }
    const tooLarge = typeof error === 'object' && error !== null && 'status' in error && error.status === 413;
    response.sendStatus(tooLarge ? 413 : 400);
  };

  router.use(rejectBody);
  router.use((_request, response) => {
    response.sendStatus(405);
  });
  return router;
}
