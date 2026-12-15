import { httpConfiguration, type HttpConfiguration } from './http-configuration.js';
export interface PortalConfiguration {
  http: HttpConfiguration;
  apiOrigin: string;
  publicOrigin: string;
  version: string;
  port: number;
  host: string;
}

export function portalConfiguration(): PortalConfiguration {
  const api = new URL(process.env.BFF_API_ORIGIN ?? '');
  const external = new URL(process.env.BFF_PUBLIC_ORIGIN ?? '');
  for (const url of [api, external]) {
    if (
      !['https:', 'http:'].includes(url.protocol) ||
      url.username ||
      url.password ||
      url.search ||
      url.hash ||
      url.pathname !== '/'
    )
      throw new Error('Invalid BFF origin');
  }
  if (process.env.NODE_ENV === 'production' && external.protocol !== 'https:')
    throw new Error('Public HTTPS required');
  const version = process.env.BFF_API_VERSION ?? 'v1';
  const port = Number(process.env.BFF_PORT ?? 8080);
  const host = process.env.BFF_HOST ?? '127.0.0.1';
  if (!/^v[1-9][0-9]{0,8}$/.test(version) || !Number.isInteger(port) || port < 1024 || port > 65535)
    throw new Error('Invalid BFF configuration');
  return {
    http: httpConfiguration(process.env),
    apiOrigin: api.origin,
    publicOrigin: external.origin,
    version,
    port,
    host,
  };
}
