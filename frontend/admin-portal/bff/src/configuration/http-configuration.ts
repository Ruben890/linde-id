export interface HttpConfiguration {
  requestTimeoutMs: number;
  upstreamTimeoutMs: number;
  headersTimeoutMs: number;
  maximumConnections: number;
  maximumHeaderBytes: number;
  maximumBodyBytes: number;
}

export function integerSetting(
  environment: NodeJS.ProcessEnv,
  key: string,
  fallback: number,
  minimum: number,
  maximum: number,
): number {
  const value = environment[key] === undefined ? fallback : Number(environment[key]);
  if (!Number.isSafeInteger(value) || value < minimum || value > maximum) throw new Error(`Invalid ${key}`);
  return value;
}

export function httpConfiguration(environment: NodeJS.ProcessEnv): HttpConfiguration {
  const requestTimeoutMs = integerSetting(environment, 'BFF_REQUEST_TIMEOUT_MS', 30000, 1000, 300000);
  const headersTimeoutMs = integerSetting(environment, 'BFF_HEADERS_TIMEOUT_MS', 15000, 1000, 60000);
  if (headersTimeoutMs > requestTimeoutMs) throw new Error('Header timeout must not exceed request timeout');
  return {
    requestTimeoutMs,
    headersTimeoutMs,
    upstreamTimeoutMs: integerSetting(environment, 'BFF_UPSTREAM_TIMEOUT_MS', 30000, 1000, 300000),
    maximumConnections: integerSetting(environment, 'BFF_MAX_CONNECTIONS', 128, 1, 1024),
    maximumHeaderBytes: integerSetting(environment, 'BFF_MAX_HEADER_BYTES', 16384, 1024, 65536),
    maximumBodyBytes: integerSetting(environment, 'BFF_MAX_BODY_BYTES', 65536, 1024, 65536),
  };
}
