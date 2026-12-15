import type {
  CaptureSide,
  DocumentProfile,
  Frame,
  ProcessedFrame,
  QualityPolicy,
} from '../contracts/types.js';
export interface CoreRequest {
  id: number;
  frame: Frame;
  side: CaptureSide;
  profile: DocumentProfile;
  policy: QualityPolicy;
  preserveBackMargin: boolean;
}
export type CoreResponse = { id: number; value: ProcessedFrame } | { id: number; error: true };
