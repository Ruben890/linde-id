import { CaptureSide, DocumentProfile } from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import type { DocumentTag } from './document-tag.js';

enum CatalogType {
  NationalId = 'NationalId',
  Passport = 'Passport',
}

enum CatalogSide {
  Front = 'Front',
  Back = 'Back',
}

/** Convierte la respuesta empresarial a tipos propios sin deducir país o lado del identificador. */
export function documentTagCatalog(input: unknown): readonly DocumentTag[] {
  if (!input || typeof input !== 'object' || !('value' in input) || !Array.isArray(input.value)) {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  if (input.value.length < 1 || input.value.length > 64) {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  const ids = new Set<string>();
  return Object.freeze(
    input.value.map((entry: unknown): DocumentTag => {
      if (
        !entry ||
        typeof entry !== 'object' ||
        !('id' in entry) ||
        typeof entry.id !== 'string' ||
        !/^[a-z0-9._:-]{1,64}$/.test(entry.id) ||
        ids.has(entry.id) ||
        !('issuingCountryAlpha3' in entry) ||
        typeof entry.issuingCountryAlpha3 !== 'string' ||
        !/^[A-Z]{3}$/.test(entry.issuingCountryAlpha3) ||
        !('documentType' in entry) ||
        !Object.values(CatalogType).includes(entry.documentType as CatalogType) ||
        !('side' in entry) ||
        !Object.values(CatalogSide).includes(entry.side as CatalogSide)
      ) {
        throw new ScannerError(ScannerErrorCode.InvalidResponse);
      }
      ids.add(entry.id);
      return Object.freeze({
        id: entry.id,
        issuingCountryAlpha3: entry.issuingCountryAlpha3,
        profile:
          entry.documentType === CatalogType.NationalId
            ? DocumentProfile.NationalId
            : DocumentProfile.Passport,
        side: entry.side === CatalogSide.Front ? CaptureSide.Front : CaptureSide.Back,
      });
    }),
  );
}
