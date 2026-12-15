import type { ErrorRequestHandler } from 'express';

export const errors: ErrorRequestHandler = (_error: unknown, _request, response, next) => {
  // Express recognizes error middleware by its four arguments; never expose the original error.
  if (response.headersSent) {
    next(new Error('Upstream unavailable'));
    return;
  }
  response
    .status(502)
    .type('application/problem+json')
    .json({ title: 'Servicio temporalmente no disponible', status: 502 });
};
