import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import { LindeIdStep, type LindeIdRouting } from './contracts.js';

const defaultRoutes: Record<LindeIdStep, string> = {
  documentNumber: 'document-number',
  documentFront: 'document-front',
  documentBack: 'document-back',
  passport: 'passport',
  selfie: 'selfie',
  qr: 'qr',
  processing: 'processing',
  completed: 'completed',
  error: 'error',
};

export function identityRoutes(options: LindeIdRouting = {}, enabledByDefault = true) {
  const enabled = options.enabled ?? enabledByDefault;
  const base = options.basePath ?? '/identity';
  const segments = { ...defaultRoutes, ...options.routes };
  if (
    typeof enabled !== 'boolean' ||
    !/^\/(?:[a-z0-9_-]+(?:\/[a-z0-9_-]+)*\/?){0,1}$/i.test(base) ||
    Object.keys(segments).some((key) => !Object.values(LindeIdStep).some((step) => step === key)) ||
    Object.values(segments).some((value) => typeof value !== 'string' || !/^[a-z0-9_-]+$/i.test(value)) ||
    new Set(Object.values(segments).map((value) => value.toLowerCase())).size !==
      Object.keys(defaultRoutes).length
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidSdkConfiguration);
  }
  const basePath = base.replace(/\/$/, '');
  return (step: LindeIdStep): void => {
    if (!enabled || typeof window === 'undefined') return;
    const path = `${basePath}/${segments[step]}`;
    if (window.location.pathname === path) return;
    try {
      window.history.replaceState(window.history.state, '', path);
    } catch {
      // An embedded document can disallow history changes. The scanner state remains authoritative.
    }
  };
}
