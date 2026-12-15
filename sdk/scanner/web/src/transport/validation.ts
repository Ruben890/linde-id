import { DocumentFailureReason } from '../contracts/document-failure-reason.js';
import {
  CaptureAction,
  DocumentProfile,
  CaptureSide,
  SessionStatus,
  type Snapshot,
  type Progress,
  type ScannerCredential,
  type UploadGrant,
} from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

export function record(value: unknown): Record<string, unknown> {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  return value as Record<string, unknown>;
}

export function text(value: unknown): string {
  if (typeof value !== 'string') {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  return value;
}

export function integer(value: unknown): number {
  if (typeof value !== 'number' || !Number.isSafeInteger(value) || value < 0) {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  return value;
}

export function enumeration<T extends string>(value: unknown, values: readonly T[]): T {
  if (typeof value !== 'string' || !values.includes(value as T)) {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  return value as T;
}

export function snapshot(value: unknown): Snapshot {
  const row = record(value);
  return {
    tenantId: text(row.tenantId),
    verificationId: text(row.verificationId),
    status: enumeration(row.status, Object.values(SessionStatus)),
    attemptNumber: integer(row.attemptNumber),
    version: integer(row.version),
    createdAt: text(row.createdAt),
    expiresAt: text(row.expiresAt),
  };
}

export function progress(value: unknown): Progress {
  const row = record(value);
  return {
    sequence: integer(row.sequence),
    // Unknown future codes must never become user-facing text or stop SSE replay.
    reason: Object.values(DocumentFailureReason).includes(row.reason as DocumentFailureReason)
      ? (row.reason as DocumentFailureReason)
      : null,
    eventType: text(row.eventType),
    verificationId: text(row.verificationId),
    version: integer(row.version),
    captureId: row.captureId == null ? null : text(row.captureId),
    side: row.side == null ? null : enumeration(row.side, Object.values(CaptureSide)),
    action: enumeration(row.action, Object.values(CaptureAction)),
    attemptNumber: integer(row.attemptNumber),
  };
}

export function credential(value: unknown): ScannerCredential {
  const row = record(value);
  if (row.documentNumberDeclared !== undefined && typeof row.documentNumberDeclared !== 'boolean') {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  if (
    row.documentProfile != null &&
    !Object.values(DocumentProfile).includes(row.documentProfile as DocumentProfile)
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidResponse);
  }
  return {
    verificationId: text(row.verificationId),
    documentNumberDeclared: row.documentNumberDeclared === true,
    ...(row.documentProfile == null ? {} : { documentProfile: row.documentProfile as DocumentProfile }),
    secret: text(row.secret),
    expiresAt: text(row.expiresAt),
  };
}

export function uploadGrant(value: unknown): UploadGrant {
  const row = record(value);
  const headers = record(row.headers);
  const mapped: Record<string, string> = {};
  for (const [name, value] of Object.entries(headers)) {
    mapped[name] = text(value);
  }
  return {
    captureId: text(row.captureId),
    blobId: text(row.blobId),
    uploadUrl: text(row.uploadUrl),
    expiresAt: text(row.expiresAt),
    method: text(row.method),
    headers: mapped,
  };
}
