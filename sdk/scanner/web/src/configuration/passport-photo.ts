import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

export const defaultPassportPhotoMaxMegabytes = 12;
export const bytesPerMegabyte = 1_000_000;
export const passportPhotoAccept = 'image/jpeg,image/png';

export function validatePassportPhotoMaxMegabytes(value: number): number {
  if (!Number.isInteger(value) || value < 1 || !Number.isSafeInteger(value * bytesPerMegabyte)) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  return value;
}
