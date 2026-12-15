import { LoggerProvider, BatchLogRecordProcessor } from '@opentelemetry/sdk-logs';
import { OTLPLogExporter } from '@opentelemetry/exporter-logs-otlp-grpc';
import { context, propagation, trace } from '@opentelemetry/api';
import { resourceFromAttributes } from '@opentelemetry/resources';
import { NodeTracerProvider, BatchSpanProcessor } from '@opentelemetry/sdk-trace-node';
import { OTLPTraceExporter } from '@opentelemetry/exporter-trace-otlp-grpc';
import { MeterProvider, PeriodicExportingMetricReader } from '@opentelemetry/sdk-metrics';
import { OTLPMetricExporter } from '@opentelemetry/exporter-metrics-otlp-grpc';
import { telemetryConfiguration } from './configuration.js';

export function startTelemetry(service: string, environment: NodeJS.ProcessEnv = process.env) {
  const configuration = telemetryConfiguration(environment);
  if (!configuration) return undefined;
  const resource = resourceFromAttributes({ 'service.name': service });
  const traces = new NodeTracerProvider({
    resource,
    spanProcessors: [
      new BatchSpanProcessor(
        new OTLPTraceExporter({
          url: configuration.endpoint.href,
          timeoutMillis: 3000,
        }),
        { maxQueueSize: 512, maxExportBatchSize: 64, scheduledDelayMillis: 2000 },
      ),
    ],
  });
  traces.register();
  const metrics = new MeterProvider({
    resource,
    readers: [
      new PeriodicExportingMetricReader({
        exporter: new OTLPMetricExporter({
          url: configuration.endpoint.href,
          timeoutMillis: 3000,
        }),
        exportIntervalMillis: 15000,
        exportTimeoutMillis: 5000,
      }),
    ],
  });
  const logs = new LoggerProvider({
    resource,
    processors: [
      new BatchLogRecordProcessor(
        new OTLPLogExporter({
          url: configuration.endpoint.href,
          timeoutMillis: 3000,
        }),
        { maxQueueSize: 512, maxExportBatchSize: 64, scheduledDelayMillis: 2000 },
      ),
    ],
  });
  const meter = metrics.getMeter(service);
  return {
    endpoint: configuration.browserEndpoint,
    logger: logs.getLogger(service),
    tracer: traces.getTracer(service),
    duration: meter.createHistogram('bff.request.duration', { unit: 's' }),
    completed: meter.createCounter('bff.request.completed'),
    shutdown: async (): Promise<void> => {
      await Promise.allSettled([traces.shutdown(), metrics.shutdown(), logs.shutdown()]);
    },
  };
}

export type TelemetryRuntime = NonNullable<ReturnType<typeof startTelemetry>>;

export function upstreamTraceHeaders(): Record<string, string> {
  const carrier: Record<string, string> = {};
  if (trace.getSpan(context.active())) propagation.inject(context.active(), carrier);
  // Baggage is deliberately not forwarded.
  return carrier.traceparent ? { traceparent: carrier.traceparent } : {};
}
