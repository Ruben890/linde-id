import { readDeviceHeader, scannerDeviceHeader } from '../device/device-diagnostics.js';
import { parseScannerBackendErrorCode, ScannerBackendErrorCode } from '../contracts/backend-error-code.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import type {
  CaptureSide,
  DocumentProfile,
  Progress,
  Snapshot,
  UploadGrant,
  ScannerCredential,
} from '../contracts/types.js';
import { credential, progress, record, snapshot, uploadGrant } from './validation.js';
import { SseParser } from './sse-parser.js';

export class ScannerApi {
  private deviceHeader?: Promise<string | undefined>;

  constructor(
    private readonly base: string,
    public readonly verificationId: string,
    private token: string,
    private readonly deviceDiagnostics = false,
  ) {}

  setToken(token: string): void {
    this.token = token;
  }

  async get(signal: AbortSignal): Promise<Snapshot> {
    return snapshot(await this.request('', undefined, signal));
  }

  async selectDocument(
    documentProfile: DocumentProfile,
    signal: AbortSignal,
    documentNumber?: string,
  ): Promise<void> {
    await this.request(
      '/document-profile',
      {
        method: 'POST',
        body: JSON.stringify({
          documentProfile,
          ...(documentNumber === undefined ? {} : { documentNumber }),
        }),
      },
      signal,
    );
  }

  async authorize(side: CaptureSide, blob: Blob, key: string, signal: AbortSignal): Promise<UploadGrant> {
    const bytes = await blob.arrayBuffer();
    const hash = await crypto.subtle.digest('SHA-256', bytes);
    new Uint8Array(bytes).fill(0);
    const sha256 = Array.from(new Uint8Array(hash), (byte) => byte.toString(16).padStart(2, '0')).join('');
    return uploadGrant(
      await this.request(
        '/uploads/authorize',
        {
          method: 'POST',
          headers: {
            'Idempotency-Key': key,
            ...(await this.captureHeaders()),
          },
          body: JSON.stringify({ side, length: blob.size, sha256, contentType: blob.type }),
        },
        signal,
      ),
    );
  }

  private async captureHeaders(): Promise<Record<string, string>> {
    if (!this.deviceDiagnostics) return {};
    this.deviceHeader ??= readDeviceHeader(globalThis.navigator);
    const value = await this.deviceHeader;
    return value ? { [scannerDeviceHeader]: value } : {};
  }

  async upload(grant: UploadGrant, blob: Blob, signal: AbortSignal): Promise<void> {
    const url = new URL(grant.uploadUrl);
    if (
      grant.method !== 'PUT' ||
      (url.protocol !== 'https:' &&
        !(url.protocol === 'http:' && ['127.0.0.1', 'localhost'].includes(url.hostname))) ||
      url.username ||
      url.password
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidResponse);
    }
    if (Date.parse(grant.expiresAt) <= Date.now()) {
      throw new ScannerError(ScannerErrorCode.UploadExpired, true);
    }
    try {
      const response = await fetch(url, {
        method: 'PUT',
        body: blob,
        headers: grant.headers,
        credentials: 'omit',
        redirect: 'error',
        referrerPolicy: 'no-referrer',
        signal: AbortSignal.any([signal, AbortSignal.timeout(30_000)]),
      });
      if (!response.ok) {
        throw new ScannerError(ScannerErrorCode.Network, true, response.status);
      }
    } catch (error: unknown) {
      if (error instanceof ScannerError) {
        throw error;
      }
      throw new ScannerError(ScannerErrorCode.Network, true);
    }
  }

  cancel(version: number, key: string, signal: AbortSignal): Promise<Snapshot> {
    return this.change('/cancel', version, key, signal);
  }

  retryDocument(version: number, key: string, signal: AbortSignal): Promise<Snapshot> {
    return this.change('/retry-document', version, key, signal);
  }

  private async change(path: string, version: number, key: string, signal: AbortSignal): Promise<Snapshot> {
    return snapshot(
      await this.request(
        path,
        { method: 'POST', headers: { 'Idempotency-Key': key, 'If-Match': `"${version}"` } },
        signal,
      ),
    );
  }

  async events(after: number, receive: (event: Progress) => void, signal: AbortSignal): Promise<void> {
    const response = await fetch(`${this.base}/scanner/verifications/${this.verificationId}/events`, {
      headers: { Authorization: `Bearer ${this.token}`, 'Last-Event-ID': String(after) },
      credentials: 'omit',
      redirect: 'error',
      cache: 'no-store',
      referrerPolicy: 'no-referrer',
      signal: AbortSignal.any([signal, AbortSignal.timeout(40_000)]),
    });
    await this.check(response);
    if (!response.body || !response.headers.get('Content-Type')?.startsWith('text/event-stream')) {
      throw new ScannerError(ScannerErrorCode.InvalidResponse);
    }
    const reader = response.body.getReader();
    const decoder = new TextDecoder();
    const parser = new SseParser();
    try {
      while (!signal.aborted) {
        const part = await reader.read();
        if (part.done) {
          break;
        }
        for (const message of parser.push(decoder.decode(part.value, { stream: true }))) {
          const parsed = progress(JSON.parse(message.data) as unknown);
          if (
            String(parsed.sequence) !== message.id ||
            parsed.verificationId !== this.verificationId ||
            parsed.eventType !== message.event
          ) {
            throw new ScannerError(ScannerErrorCode.InvalidResponse);
          }
          receive(parsed);
        }
      }
    } finally {
      await reader.cancel().catch(() => undefined);
      reader.releaseLock();
    }
  }

  static async redeem(
    base: string,
    code: string,
    idempotencyKey: string,
    signal: AbortSignal,
  ): Promise<ScannerCredential> {
    const url = new URL(base);
    if (
      (url.protocol !== 'https:' &&
        !(url.protocol === 'http:' && ['localhost', '127.0.0.1'].includes(url.hostname))) ||
      url.username ||
      url.password ||
      url.search ||
      url.hash ||
      !/^[a-f0-9]{64}$/i.test(code) ||
      !/^[\x21-\x7e]{1,128}$/.test(idempotencyKey)
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    const response = await fetch(`${base}/scanner/pairing/redeem`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'Idempotency-Key': idempotencyKey },
      body: JSON.stringify({ code }),
      credentials: 'omit',
      cache: 'no-store',
      redirect: 'error',
      referrerPolicy: 'no-referrer',
      signal: AbortSignal.any([signal, AbortSignal.timeout(15_000)]),
    });
    if (!response.ok) {
      throw new ScannerError(
        ScannerErrorCode.AccessExpired,
        false,
        response.status,
        await ScannerApi.readServerCode(response),
      );
    }
    return credential(record((await response.json()) as unknown).value);
  }

  private async request(path: string, init: RequestInit | undefined, signal: AbortSignal): Promise<unknown> {
    const headers = new Headers(init?.headers);
    headers.set('Authorization', `Bearer ${this.token}`);
    if (init?.body) {
      headers.set('Content-Type', 'application/json');
    }
    let response: Response;
    try {
      response = await fetch(`${this.base}/scanner/verifications/${this.verificationId}${path}`, {
        ...init,
        headers,
        credentials: 'omit',
        cache: 'no-store',
        redirect: 'error',
        referrerPolicy: 'no-referrer',
        signal: AbortSignal.any([signal, AbortSignal.timeout(15_000)]),
      });
    } catch {
      throw new ScannerError(ScannerErrorCode.Network, true);
    }
    await this.check(response);
    return record((await response.json()) as unknown).value;
  }

  private async check(response: Response): Promise<void> {
    if (response.ok) return;
    const serverCode = await ScannerApi.readServerCode(response);
    if (response.status === 409 && serverCode === ScannerBackendErrorCode.CaptureImageReused) {
      throw new ScannerError(ScannerErrorCode.ImageReused, false, response.status, serverCode);
    }
    if (response.status === 401 || response.status === 403) {
      throw new ScannerError(ScannerErrorCode.AccessExpired, false, response.status, serverCode);
    }
    throw new ScannerError(
      ScannerErrorCode.Network,
      response.status >= 500 || response.status === 429,
      response.status,
      serverCode,
    );
  }

  private static async readServerCode(response: Response): Promise<ScannerBackendErrorCode | undefined> {
    if (!response.headers.get('Content-Type')?.includes('application/problem+json')) return undefined;
    const problem: unknown = await response.json().catch(() => undefined);
    if (typeof problem === 'object' && problem !== null && 'code' in problem) {
      return parseScannerBackendErrorCode(problem.code);
    }
    return undefined;
  }
}
