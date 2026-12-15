import { context, propagation, ROOT_CONTEXT, SpanKind, SpanStatusCode, trace } from '@opentelemetry/api';
import type { Express } from 'express';
import type { TelemetryRuntime } from './runtime.js';
import { telemetryRelay } from './relay.js';

export function installTelemetry(app: Express, origin: string, runtime?: TelemetryRuntime): void {
  if (!runtime) return;
  app.use('/telemetry/v1/traces', telemetryRelay(origin, runtime.endpoint));
  app.use((request, response, next) => {
    const parent = propagation.extract(ROOT_CONTEXT, { traceparent: request.headers.traceparent });
    const span = runtime.tracer.startSpan('bff.request', { kind: SpanKind.SERVER }, parent);
    const started = performance.now();
    let finished = false;

    const finish = (): void => {
      if (finished) return;
      finished = true;
      const status = response.writableFinished ? response.statusCode : 499;
      const attributes = { 'http.response.status_code': status };
      span.setAttributes(attributes);
      span.setStatus({ code: status >= 500 ? SpanStatusCode.ERROR : SpanStatusCode.OK });
      runtime.logger.emit({
        body: 'operation.completed',
        severityNumber: 9,
        attributes,
        context: trace.setSpan(ROOT_CONTEXT, span),
      });
      span.end();
      runtime.duration.record((performance.now() - started) / 1000, attributes);
      runtime.completed.add(1, attributes);
    };

    response.once('finish', finish);
    response.once('close', finish);
    context.with(trace.setSpan(parent, span), next);
  });
}
