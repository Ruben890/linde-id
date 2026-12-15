import { CaptureSide, QualityCode, type QualityPolicy } from '../contracts/types.js';

export function qualityCode(
  sharpness: number,
  illumination: number,
  glare: number,
  corners: readonly number[],
  side: CaptureSide,
  policy: QualityPolicy,
): QualityCode {
  if (illumination < policy.minimumIllumination) {
    return QualityCode.Dark;
  }
  if (glare > policy.maximumGlare) {
    return QualityCode.Glare;
  }
  if (sharpness < policy.minimumSharpness) {
    return QualityCode.Blur;
  }
  if (side !== CaptureSide.Face && corners.length !== 8) {
    return QualityCode.Cropped;
  }
  return QualityCode.Accepted;
}
