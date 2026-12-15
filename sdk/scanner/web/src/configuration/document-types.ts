import { DocumentProfile } from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

/** Tipos ofrecidos por el SDK. Cédula activa y pasaporte inactivo por defecto. */
export interface ScannerDocumentTypes {
  /** Permite capturar frente y reverso de una cédula. Predeterminado: true. */
  nationalId?: boolean;
  /** Permite capturar la página de datos del pasaporte. Predeterminado: false. */
  passport?: boolean;
}

export function resolveDocumentTypes(options: ScannerDocumentTypes = {}): readonly DocumentProfile[] {
  const nationalId = options.nationalId ?? true;
  const passport = options.passport ?? false;
  if (typeof nationalId !== 'boolean' || typeof passport !== 'boolean' || (!nationalId && !passport)) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  const profiles: DocumentProfile[] = [];
  if (nationalId) profiles.push(DocumentProfile.NationalId);
  if (passport) profiles.push(DocumentProfile.Passport);
  return Object.freeze(profiles);
}
