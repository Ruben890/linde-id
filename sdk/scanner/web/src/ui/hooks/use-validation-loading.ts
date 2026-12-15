import { CaptureSide, DocumentProfile } from '../../contracts/types.js';
import { ValidationStage, validationStage } from '../../contracts/validation-stage.js';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { useScannerValidationProgress } from './use-scanner-validation-progress.js';
import { useValidationWait } from './use-validation-wait.js';

export function useValidationLoading({ model, scanner }: ScannerScreenProps): string {
  useValidationWait(model);
  const progress = useScannerValidationProgress(scanner);
  const stage = progress && validationStage(progress.eventType);
  if (!stage || model.canPrepareLiveness) return model.validationMessage;
  if (stage === ValidationStage.CompanyMatched && model.selected !== DocumentProfile.Passport) {
    if (progress.side === CaptureSide.Front) return model.texts.validationFrontMatched;
    if (progress.side === CaptureSide.Back) return model.texts.validationBackMatched;
  }
  return model.validationLabel(stage, progress.reason);
}
