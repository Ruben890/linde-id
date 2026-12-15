import { captureErrorKey } from '../capture/capture-feedback.js';
import { defaultScannerTexts, type ScannerTexts } from '../configuration/scanner-texts.js';
import { ScannerBackendErrorCode } from '../contracts/backend-error-code.js';
import { DocumentFailureReason } from '../contracts/document-failure-reason.js';
import type { ScannerErrorCode } from '../contracts/errors.js';
import { documentFailureMessageKeys } from './document-failure-message.js';
import type { ScannerMessageKey } from './contracts/scanner-localization.js';

/** Código de error que puede presentar una pantalla propia del escáner. */
export type ScannerProblemCode = ScannerBackendErrorCode | DocumentFailureReason | ScannerErrorCode;

/** Código estable y texto traducido para presentar un fallo del escáner. */
export interface ScannerProblem {
  /** Código técnico que identifica el fallo, por ejemplo MRZ_UNREADABLE. */
  readonly code: ScannerProblemCode;
  /** Clave del catálogo para personalizar la explicación. */
  readonly messageKey: ScannerMessageKey;
  /** Explicación legible y localizada, sin detalles internos del servidor. */
  readonly message: string;
}

const backendKeys: Record<ScannerBackendErrorCode, ScannerMessageKey> = {
  [ScannerBackendErrorCode.SessionNotFound]: 'accessExpired',
  [ScannerBackendErrorCode.SessionTerminal]: 'closedDescription',
  [ScannerBackendErrorCode.SessionExpired]: 'accessExpired',
  [ScannerBackendErrorCode.VersionConflict]: 'sessionChangedError',
  [ScannerBackendErrorCode.IdempotencyConflict]: 'sessionChangedError',
  [ScannerBackendErrorCode.ExternalReferenceActive]: 'sessionChangedError',
  [ScannerBackendErrorCode.InvalidRequest]: 'onboardingInputError',
  [ScannerBackendErrorCode.UploadAuthorizationExpired]: 'uploadExpiredHint',
  [ScannerBackendErrorCode.CaptureAlreadyActive]: 'sessionChangedError',
  [ScannerBackendErrorCode.CaptureLimitReached]: 'captureLimitHint',
  [ScannerBackendErrorCode.CaptureImageReused]: 'imageReused',
  [ScannerBackendErrorCode.DocumentNumberRequired]: 'documentNumberError',
  [ScannerBackendErrorCode.EventCursorInvalid]: 'sessionChangedError',
  [ScannerBackendErrorCode.CaptureDiagnosticNotFound]: 'captureUnavailable',
  [ScannerBackendErrorCode.GrantInvalid]: 'accessExpired',
  [ScannerBackendErrorCode.GrantExpired]: 'accessExpired',
  [ScannerBackendErrorCode.PairingAlreadyUsed]: 'accessExpired',
  [ScannerBackendErrorCode.SessionUnavailable]: 'accessExpired',
  [ScannerBackendErrorCode.ValidationFailed]: 'onboardingInputError',
  [ScannerBackendErrorCode.HttpError]: 'networkError',
  [ScannerBackendErrorCode.RouteNotFound]: 'networkError',
  [ScannerBackendErrorCode.MethodNotAllowed]: 'networkError',
  [ScannerBackendErrorCode.PreconditionRequired]: 'sessionChangedError',
  [ScannerBackendErrorCode.Unauthenticated]: 'accessExpired',
  [ScannerBackendErrorCode.ScopeRequired]: 'accessExpired',
  [ScannerBackendErrorCode.InvalidCorrelationId]: 'networkError',
  [ScannerBackendErrorCode.PersistenceUnavailable]: 'validationUnavailableHint',
  [ScannerBackendErrorCode.UnexpectedError]: 'validationUnavailableHint',
  [ScannerBackendErrorCode.RequestLimitReached]: 'requestLimitHint',
};

/** Resuelve un código de fallo con los textos del escáner o, por defecto, en español. */
export function resolveScannerProblem(
  code: ScannerProblemCode,
  texts: ScannerTexts = defaultScannerTexts,
): ScannerProblem {
  const reason = Object.values(DocumentFailureReason).find((value) => value === code);
  const backendCode = Object.values(ScannerBackendErrorCode).find((value) => value === code);
  let messageKey: ScannerMessageKey;
  if (reason) {
    messageKey = documentFailureMessageKeys[reason];
  } else if (backendCode) {
    messageKey = backendKeys[backendCode];
  } else {
    messageKey = captureErrorKey(code as ScannerErrorCode);
  }
  return { code, messageKey, message: texts[messageKey] };
}
