import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import type { AppReturnOptions, ResolvedAppReturnOptions } from './app-return-options.js';

export function resolveAppReturn(value: AppReturnOptions): ResolvedAppReturnOptions {
  let url: URL;
  try {
    url = new URL(value.url);
  } catch {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  const buttonText = value.buttonText ?? 'Continuar';
  if (
    url.protocol !== 'https:' ||
    url.username ||
    url.password ||
    url.search ||
    url.hash ||
    value.url.length > 2048 ||
    typeof buttonText !== 'string' ||
    buttonText.trim().length === 0 ||
    buttonText.length > 120 ||
    (value.automatic !== undefined && typeof value.automatic !== 'boolean') ||
    (value.showButton !== undefined && typeof value.showButton !== 'boolean')
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  return Object.freeze({
    url: url.href,
    automatic: value.automatic ?? true,
    showButton: value.showButton ?? true,
    buttonText,
  });
}
