import { CaptureSide, DocumentProfile } from '../../contracts/types.js';
import { ValidationStage, type ValidationNotice } from '../../contracts/validation-stage.js';

export function currentValidationStage(
  notices: readonly ValidationNotice[],
  profile: DocumentProfile,
): ValidationStage | undefined {
  return currentValidationNotice(notices, profile)?.stage;
}

export function currentValidationNotice(
  notices: readonly ValidationNotice[],
  profile: DocumentProfile,
): ValidationNotice | undefined {
  const facialFailure = notices.find((notice) => notice.stage === ValidationStage.FaceRejected);
  if (facialFailure) return facialFailure;
  const required =
    profile === DocumentProfile.Passport ? [CaptureSide.Front] : [CaptureSide.Front, CaptureSide.Back];
  const latest = new Map<CaptureSide, ValidationNotice>();
  for (const notice of notices) {
    if (notice.side !== null) latest.set(notice.side, notice);
  }
  const current = required.map((side) => latest.get(side));
  const stopped =
    current.find((notice) => notice?.stage === ValidationStage.CompanyRejected) ??
    current.find((notice) => notice?.stage === ValidationStage.CompanyUnavailable);
  if (stopped) return stopped;
  if (current.every((notice) => notice?.stage === ValidationStage.CompanyMatched)) return current[0];
  return current.find((notice) => notice?.stage !== ValidationStage.CompanyMatched);
}
