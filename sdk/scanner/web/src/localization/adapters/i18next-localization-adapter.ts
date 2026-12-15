import { createInstance } from 'i18next';
import { defaultScannerTexts, type ScannerTexts } from '../../configuration/scanner-texts.js';
import { ScannerError, ScannerErrorCode } from '../../contracts/errors.js';
import type {
  ScannerLocalizationAdapter,
  ScannerLocalizationRequest,
} from '../contracts/scanner-localization.js';

/** Adapta recursos i18next para resolver textos tipados del scanner. */
export class I18nextLocalizationAdapter implements ScannerLocalizationAdapter {
  /** Devuelve los textos que corresponden a las preferencias de idioma. */
  resolve(request: ScannerLocalizationRequest): ScannerTexts {
    // A private instance: no global language, HTTP backend, cookies or persistent browser storage.
    const engine = createInstance();
    engine.use({ type: 'logger', log() {}, warn() {}, error() {} });
    engine.use({ type: 'languageDetector', detect: () => [...request.preferredLanguages] });
    void engine.init({
      initAsync: false,
      resources: Object.fromEntries(
        Object.entries(request.resources).map(([language, messages]) => [
          language,
          { translation: messages },
        ]),
      ),
      supportedLngs: Object.keys(request.resources),
      fallbackLng: request.defaultLanguage,
      keySeparator: false,
      nsSeparator: false,
      saveMissing: false,
      returnEmptyString: false,
      debug: false,
    });
    if (!engine.isInitialized) throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    const messages: { -readonly [Key in keyof ScannerTexts]: string } = {
      ...defaultScannerTexts,
      language: engine.resolvedLanguage ?? request.defaultLanguage,
    };
    for (const key of Object.keys(defaultScannerTexts) as (keyof typeof defaultScannerTexts)[]) {
      if (key !== 'language') messages[key] = engine.t(key, { skipInterpolation: true, nest: false });
    }
    return Object.freeze(messages);
  }
}
