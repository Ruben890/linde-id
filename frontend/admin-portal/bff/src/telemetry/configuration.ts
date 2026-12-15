export interface TelemetryConfiguration {
  endpoint: URL;
  browserEndpoint: URL;
}

export function telemetryConfiguration(environment: NodeJS.ProcessEnv): TelemetryConfiguration | undefined {
  if (environment.BFF_TELEMETRY_ENABLED !== 'true') return undefined;
  return {
    endpoint: validateEndpoint(environment.BFF_OTLP_ENDPOINT ?? '', environment),
    browserEndpoint: validateEndpoint(environment.BFF_OTLP_HTTP_ENDPOINT ?? '', environment),
  };
}

function validateEndpoint(value: string, environment: NodeJS.ProcessEnv): URL {
  const endpoint = new URL(value);
  const loopback = ['127.0.0.1', 'localhost', '[::1]'].includes(endpoint.hostname);
  if (
    endpoint.username ||
    endpoint.password ||
    endpoint.search ||
    endpoint.hash ||
    endpoint.pathname !== '/' ||
    (endpoint.protocol !== 'https:' &&
      !(endpoint.protocol === 'http:' && (loopback || environment.BFF_OTLP_ALLOW_INSECURE === 'true')))
  )
    throw new Error('Invalid telemetry endpoint');
  return endpoint;
}
