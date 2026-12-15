import { CaptureSide, DocumentProfile } from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import type { DocumentCaptureValidator } from './document-capture-validator.js';
import type { DocumentTag } from './document-tag.js';
import { documentTagCatalog } from './document-tag-catalog.js';
import type { HttpDocumentCaptureOptions } from './http-document-capture-options.js';

/** Adapta un servicio HTTP de clasificación documental para validar cara y perfil. */
export class HttpDocumentCaptureValidator implements DocumentCaptureValidator {
  private readonly catalogEndpoint: string;
  private readonly catalogTimeoutMs: number;
  private catalog: readonly DocumentTag[] | undefined;
  private loading: Promise<void> | undefined;

  /** Recibe URL de clasificación, Bearer temporal, confianza mínima y opciones del catálogo empresarial. */
  constructor(
    private readonly endpoint: string,
    private token: string,
    private readonly minimumConfidence = 0.8,
    options: HttpDocumentCaptureOptions = {},
  ) {
    const url = new URL(endpoint);
    if (
      (url.protocol !== 'https:' &&
        !(url.protocol === 'http:' && ['127.0.0.1', 'localhost'].includes(url.hostname))) ||
      url.username ||
      url.password ||
      url.search ||
      url.hash ||
      !Number.isFinite(minimumConfidence) ||
      minimumConfidence < 0 ||
      minimumConfidence > 1
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    const catalogUrl = new URL(options.catalogEndpoint ?? new URL('document-tags', endpoint).href);
    this.catalogTimeoutMs = options.catalogTimeoutMs ?? 15000;
    if (
      catalogUrl.origin !== url.origin ||
      catalogUrl.username ||
      catalogUrl.password ||
      catalogUrl.search ||
      catalogUrl.hash ||
      !Number.isInteger(this.catalogTimeoutMs) ||
      this.catalogTimeoutMs < 1000 ||
      this.catalogTimeoutMs > 60000
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    this.catalogEndpoint = catalogUrl.href;
    this.setSessionToken(token);
  }

  /** Actualiza la credencial temporal y reinicia la conexión del scanner. */
  setSessionToken(token: string): void {
    if (!/^[a-f0-9]{64}$/i.test(token)) throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    if (this.token !== token) {
      this.catalog = undefined;
      this.loading = undefined;
    }
    this.token = token;
  }

  /** Carga una vez por credencial la selección de la empresa. Un fallo impide iniciar la captura y permite reintentar. */
  async initialize(signal: AbortSignal): Promise<void> {
    if (this.catalog) return;
    const token = this.token;
    this.loading ??= this.loadCatalog(token, signal).finally(() => {
      if (this.token === token) this.loading = undefined;
    });
    await this.loading;
  }

  /** Devuelve metadatos inmutables ya cargados; undefined indica que falta inicializar. */
  getSupportedDocuments(): readonly DocumentTag[] | undefined {
    return this.catalog;
  }

  private async loadCatalog(token: string, signal: AbortSignal): Promise<void> {
    const response = await fetch(this.catalogEndpoint, {
      headers: { Authorization: `Bearer ${token}` },
      credentials: 'omit',
      redirect: 'error',
      cache: 'no-store',
      referrerPolicy: 'no-referrer',
      signal: AbortSignal.any([signal, AbortSignal.timeout(this.catalogTimeoutMs)]),
    });
    if (!response.ok) {
      await response.body?.cancel();
      throw new ScannerError(ScannerErrorCode.Network, true, response.status);
    }
    const reader = response.body?.getReader();
    if (!reader) throw new ScannerError(ScannerErrorCode.InvalidResponse);
    const bytes = new Uint8Array(16384);
    let length = 0;
    try {
      while (true) {
        const part = await reader.read();
        if (part.done) break;
        if (length + part.value.length > bytes.length)
          throw new ScannerError(ScannerErrorCode.InvalidResponse);
        bytes.set(part.value, length);
        length += part.value.length;
      }
      const entries = documentTagCatalog(JSON.parse(new TextDecoder().decode(bytes.subarray(0, length))));
      if (token !== this.token) throw new ScannerError(ScannerErrorCode.AccessExpired);
      this.catalog = entries;
    } catch (error) {
      if (error instanceof SyntaxError) throw new ScannerError(ScannerErrorCode.InvalidResponse);
      throw error;
    } finally {
      await reader.cancel().catch(() => undefined);
      reader.releaseLock();
    }
  }

  /** Comprueba que la imagen corresponda al lado y perfil solicitados; admite cancelación. */
  async validate(
    image: Blob,
    side: CaptureSide,
    profile: DocumentProfile,
    signal: AbortSignal,
  ): Promise<void> {
    if (side === CaptureSide.Face) return;
    await this.initialize(signal);
    if (!this.catalog?.some((entry) => entry.profile === profile && entry.side === side)) {
      throw new ScannerError(ScannerErrorCode.DocumentUnrecognized, true);
    }
    const response = await fetch(this.endpoint, {
      method: 'POST',
      body: image,
      headers: { Authorization: `Bearer ${this.token}`, 'Content-Type': 'image/jpeg' },
      credentials: 'omit',
      redirect: 'error',
      cache: 'no-store',
      referrerPolicy: 'no-referrer',
      signal: AbortSignal.any([signal, AbortSignal.timeout(20000)]),
    });
    if (!response.ok) throw new ScannerError(ScannerErrorCode.Network, true, response.status);
    const result: unknown = await response.json();
    if (
      !result ||
      typeof result !== 'object' ||
      !('label' in result) ||
      typeof result.label !== 'string' ||
      !/^[a-z0-9._:-]{1,64}$/.test(result.label) ||
      !('confidence' in result) ||
      typeof result.confidence !== 'number' ||
      !Number.isFinite(result.confidence) ||
      result.confidence < 0 ||
      result.confidence > 1
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidResponse);
    }
    const detected = this.catalog.find((entry) => entry.id === result.label);
    if (!detected || detected.profile !== profile || result.confidence < this.minimumConfidence) {
      throw new ScannerError(ScannerErrorCode.DocumentUnrecognized, true);
    }
    if (detected.side !== side) throw new ScannerError(ScannerErrorCode.DocumentWrongSide, true);
  }
}
