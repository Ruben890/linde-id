import { propagation, ROOT_CONTEXT, SpanKind, SpanStatusCode, trace } from '@opentelemetry/api';
import { WebTracerProvider, BatchSpanProcessor } from '@opentelemetry/sdk-trace-web';
import { OTLPTraceExporter } from '@opentelemetry/exporter-trace-otlp-http';
import { resourceFromAttributes } from '@opentelemetry/resources';

export enum BrowserService {
  Admin = 'identity-admin-web',
  Company = 'identity-company-web',
  Scanner = 'linde-id-scanner-web',
}

export enum BrowserOperation {
  Request = 'web.request',
  Ready = 'web.ready',
  ScannerTransition = 'web.scanner.transition',
}

let provider: WebTracerProvider | undefined;

export function initializeTelemetry(service: BrowserService, enabled: boolean): void {
  if (!enabled || provider) return;
  provider = new WebTracerProvider({
    resource: resourceFromAttributes({ 'service.name': service }),
    spanProcessors: [
      new BatchSpanProcessor(
        new OTLPTraceExporter({
          url: new URL('/telemetry/v1/traces', location.origin).href,
          timeoutMillis: 3000,
        }),
        { maxQueueSize: 128, maxExportBatchSize: 16, scheduledDelayMillis: 3000 },
      ),
    ],
  });
  provider.register();
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') void provider?.forceFlush().catch(() => {});
  });
}

export function recordOperation(operation: BrowserOperation): void {
  provider?.getTracer('web').startSpan(operation).end();
}

export async function telemetryFetch(input: string, init?: RequestInit): Promise<Response> {
  // Never instrument signed uploads, external requests or arbitrary URLs from an SDK consumer.
  if (!provider || new URL(input, location.origin).origin !== location.origin) return fetch(input, init);
  const span = provider.getTracer('web').startSpan(BrowserOperation.Request, { kind: SpanKind.CLIENT });
  const headers = new Headers(init?.headers);
  const carrier: Record<string, string> = {};
  propagation.inject(trace.setSpan(ROOT_CONTEXT, span), carrier);
  if (carrier.traceparent) headers.set('traceparent', carrier.traceparent);
  try {
    const response = await fetch(input, { ...init, headers });
    span.setAttribute('http.response.status_code', response.status);
    span.setStatus({ code: response.status >= 500 ? SpanStatusCode.ERROR : SpanStatusCode.OK });
    return response;
  } catch (error) {
    span.setStatus({ code: SpanStatusCode.ERROR });
    throw error;
  } finally {
    span.end();
  }
}
