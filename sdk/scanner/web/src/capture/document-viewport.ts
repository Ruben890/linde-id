import { CaptureSide, DocumentProfile } from '../contracts/types.js';

/** Additional vertical room accommodates rotation without lowering the minimum document area. */
export function documentViewportRatio(profile: DocumentProfile, side: CaptureSide): number {
  if (side === CaptureSide.Face) return 0.8;
  return profile === DocumentProfile.Passport ? 1 : 1.4;
}
