import {
  defaultScannerTexts,
  resolveScannerTexts,
  type ScannerTexts,
} from '../configuration/scanner-texts.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import { I18nextLocalizationAdapter } from './adapters/i18next-localization-adapter.js';
import type {
  ScannerLocalizationAdapter,
  ScannerLocalizationOptions,
  ScannerMessages,
} from './contracts/scanner-localization.js';

function canonicalLanguage(language: string): string {
  try {
    const canonical = Intl.getCanonicalLocales(language)[0];
    if (canonical && canonical !== 'cimode') return canonical;
  } catch {
    /* Report configuration without echoing the supplied value. */
  }
  throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
}

export function resolveLocalization(
  options: ScannerLocalizationOptions = {},
  adapter: ScannerLocalizationAdapter = new I18nextLocalizationAdapter(),
): ScannerTexts {
  const defaultLanguage = canonicalLanguage(options.defaultLanguage ?? 'es');
  const spanish: Partial<ScannerMessages> = Object.fromEntries(
    Object.entries(defaultScannerTexts).filter(([key]) => key !== 'language'),
  );
  const resources: Record<string, Partial<ScannerMessages>> = defaultLanguage === 'es' ? { es: spanish } : {};
  for (const [language, messages] of Object.entries(options.resources ?? {})) {
    const canonical = canonicalLanguage(language);
    if (Object.hasOwn(messages, 'language')) throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    resolveScannerTexts(messages);
    resources[canonical] = { ...(canonical === 'es' ? spanish : resources[canonical]), ...messages };
  }
  const fallback = resources[defaultLanguage];
  if (!fallback || !Object.keys(spanish).every((key) => Object.hasOwn(fallback, key))) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  const preferredLanguages: string[] = [];
  if (options.language !== undefined) {
    preferredLanguages.push(canonicalLanguage(options.language));
  } else if (options.detectDeviceLanguage !== false && typeof navigator !== 'undefined') {
    for (const candidate of navigator.languages) {
      try {
        preferredLanguages.push(canonicalLanguage(candidate));
      } catch {
        /* Ignore malformed device preferences. */
      }
    }
  }
  if (preferredLanguages.length === 0) preferredLanguages.push(defaultLanguage);
  const resolved = adapter.resolve({ defaultLanguage, preferredLanguages, resources });
  if (
    !Object.hasOwn(resources, canonicalLanguage(resolved.language)) ||
    !Object.keys(defaultScannerTexts).every((key) => Object.hasOwn(resolved, key))
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  return resolveScannerTexts(resolved);
}
