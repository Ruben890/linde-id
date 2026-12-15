import QRCode from 'qrcode';
import type { ScannerCredential } from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import { ScannerApi } from '../transport/scanner-api.js';

/** Dibuja en el lienzo un QR temporal de continuidad móvil. */
export async function renderPairing(
  canvas: HTMLCanvasElement,
  mobileUrl: string,
  grant: ScannerCredential,
): Promise<void> {
  const url = new URL(mobileUrl);
  if (
    (url.protocol !== 'https:' &&
      !(url.protocol === 'http:' && ['localhost', '127.0.0.1'].includes(url.hostname))) ||
    url.username ||
    url.password ||
    !/^[a-f0-9]{64}$/i.test(grant.secret) ||
    !Number.isFinite(Date.parse(grant.expiresAt))
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  if (Date.parse(grant.expiresAt) <= Date.now()) {
    throw new ScannerError(ScannerErrorCode.AccessExpired);
  }
  url.hash = new URLSearchParams({ pairing: grant.secret }).toString();
  await QRCode.toCanvas(canvas, url.href, { width: 256, errorCorrectionLevel: 'M' });
}

/** Canjea la referencia del QR por una credencial temporal de captura. */
export async function redeemPairing(
  apiBase: string,
  idempotencyKey: string,
  signal: AbortSignal,
): Promise<ScannerCredential> {
  const code = new URLSearchParams(location.hash.slice(1)).get('pairing');
  history.replaceState(null, '', location.pathname + location.search);
  if (!code) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  return ScannerApi.redeem(apiBase, code, idempotencyKey, signal);
}
