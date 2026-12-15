import { DocumentFailureReason } from '../contracts/document-failure-reason.js';
import { DocumentProfile } from '../contracts/types.js';
import type { ScannerMessageKey } from './contracts/scanner-localization.js';
import type { ScannerTexts } from '../configuration/scanner-texts.js';

export const documentFailureMessageKeys: Record<DocumentFailureReason, ScannerMessageKey> = {
  [DocumentFailureReason.DocumentUnreadable]: 'documentUnreadable',
  [DocumentFailureReason.DocumentAmbiguous]: 'documentAmbiguous',
  [DocumentFailureReason.DocumentNumberUnreadable]: 'documentNumberUnreadable',
  [DocumentFailureReason.BirthDateUnreadable]: 'birthDateUnreadable',
  [DocumentFailureReason.ExpiryDateUnreadable]: 'expiryDateUnreadable',
  [DocumentFailureReason.MrzUnreadable]: 'mrzUnreadable',
  [DocumentFailureReason.MrzChecksumMismatch]: 'mrzChecksumMismatch',
  [DocumentFailureReason.FaceMismatch]: 'livenessFaceMismatch',
  [DocumentFailureReason.DocumentNumberRequired]: 'documentNumberMissing',
  [DocumentFailureReason.DocumentNumberMismatch]: 'documentNumberMismatch',
  [DocumentFailureReason.DocumentTypeMismatch]: 'documentTypeMismatch',
  [DocumentFailureReason.DocumentSideMismatch]: 'documentSideMismatch',
  [DocumentFailureReason.FrontCaptureMissing]: 'frontCaptureMissing',
  [DocumentFailureReason.FrontUnreadable]: 'frontUnreadable',
  [DocumentFailureReason.DuplicateCapture]: 'duplicateCapture',
  [DocumentFailureReason.DocumentPairMismatch]: 'documentPairMismatch',
  [DocumentFailureReason.SourceRejected]: 'sourceRejected',
  [DocumentFailureReason.ValidationUnavailable]: 'validationUnavailableHint',
  [DocumentFailureReason.ImageDark]: 'qualityDark',
  [DocumentFailureReason.ImageBlur]: 'qualityBlur',
  [DocumentFailureReason.ImageGlare]: 'qualityGlare',
  [DocumentFailureReason.DocumentCropped]: 'qualityCropped',
};

const photoFailureReasons = new Set([
  DocumentFailureReason.DocumentUnreadable,
  DocumentFailureReason.DocumentAmbiguous,
  DocumentFailureReason.DocumentNumberUnreadable,
  DocumentFailureReason.BirthDateUnreadable,
  DocumentFailureReason.ExpiryDateUnreadable,
  DocumentFailureReason.MrzUnreadable,
  DocumentFailureReason.MrzChecksumMismatch,
  DocumentFailureReason.DocumentTypeMismatch,
  DocumentFailureReason.DocumentSideMismatch,
  DocumentFailureReason.FrontUnreadable,
  DocumentFailureReason.ImageDark,
  DocumentFailureReason.ImageBlur,
  DocumentFailureReason.ImageGlare,
  DocumentFailureReason.DocumentCropped,
]);

export function documentFailureMessage(
  reason: DocumentFailureReason | null | undefined,
  texts: ScannerTexts,
  profile?: DocumentProfile,
): string | undefined {
  if (reason == null) return undefined;
  const message = texts[documentFailureMessageKeys[reason]];
  if (profile === DocumentProfile.Passport && photoFailureReasons.has(reason)) {
    return `${message} ${texts.passportPhotoHint}`;
  }
  return message;
}
