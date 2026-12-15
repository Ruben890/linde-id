import { ApiError } from './api-error.js';
import type { ResponseDecoder } from './decoding/response-decoder.js';
import { decodeSecret, decodeAcknowledgement } from './decoding/session-responses.js';
export { ApiError } from './api-error.js';
import { telemetryFetch } from '../telemetry/browser.js';

export enum Portal {
  Admin = 'admin',
  Company = 'company',
}

export class PortalClient {
  private csrf = '';

  constructor(
    private readonly prefix: string,
    private readonly session: Portal,
  ) {}

  async request<T>(path: string, decode: ResponseDecoder<T>, body?: unknown, key?: string): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json' };
    if (body !== undefined) {
      headers['Content-Type'] = 'application/json';
      headers['X-CSRF-Token'] = this.csrf;
    }
    if (key) {
      headers['Idempotency-Key'] = key;
    }
    const response = await telemetryFetch(`${this.prefix}/${path}`, {
      method: body === undefined ? 'GET' : 'POST',
      credentials: 'same-origin',
      cache: 'no-store',
      headers,
      ...(body === undefined ? {} : { body: JSON.stringify(body) }),
    });
    if (!response.ok) {
      throw new ApiError(response.status, `HTTP_${response.status}`);
    }
    try {
      if (!response.headers.get('content-type')?.includes('application/json')) {
        throw new ApiError(502, 'INVALID_RESPONSE');
      }
      const result: unknown = await response.json();
      return decode(result);
    } catch {
      throw new ApiError(502, 'INVALID_RESPONSE');
    }
  }

  async refreshCsrf(): Promise<void> {
    this.csrf = await this.request(`${this.session}/csrf`, decodeSecret);
  }

  async login(username: string, password: string): Promise<void> {
    await this.refreshCsrf();
    await this.request(`${this.session}/login`, decodeAcknowledgement, { username, password });
    await this.refreshCsrf();
  }

  async logout(): Promise<void> {
    await this.request(`${this.session}/logout`, decodeAcknowledgement, {});
    this.csrf = '';
  }

  me<T>(decode: ResponseDecoder<T>): Promise<T> {
    return this.request(`${this.session}/me`, decode);
  }
}
