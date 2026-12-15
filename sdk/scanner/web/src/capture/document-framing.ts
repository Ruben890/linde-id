import { QualityCode, type Quality } from '../contracts/types.js';

export function normalizedCorners(quality: Quality, width: number, height: number): number[] {
  return quality.corners.map((value, index) => value / (index % 2 === 0 ? width : height));
}

export function hasCaptureFraming(quality: Quality, corners: readonly number[]): boolean {
  return quality.code === QualityCode.Accepted && hasDocumentFraming(corners);
}

export function hasDocumentFraming(corners: readonly number[]): boolean {
  if (corners.length !== 8) return false;
  if (!corners.every((value) => Number.isFinite(value) && value > 0.025 && value < 0.975)) return false;
  let twiceArea = 0;
  for (let index = 0; index < 8; index += 2) {
    twiceArea +=
      (corners[index] ?? 0) * (corners[(index + 3) % 8] ?? 0) -
      (corners[(index + 2) % 8] ?? 0) * (corners[index + 1] ?? 0);
  }
  return Math.abs(twiceArea) / 2 >= 0.35;
}
