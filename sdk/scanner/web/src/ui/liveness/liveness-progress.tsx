import type { JSX } from 'react';
import { ScannerValidationStatus } from '../components/scanner-validation-status.js';

export enum ScannerLivenessProgressState {
  Checking = 'checking',
  Pending = 'pending',
}

export interface ScannerLivenessProgressProps {
  /** A request is active, or the server needs more time to finish. */
  state: ScannerLivenessProgressState;
  /** Localized accessible label for the operation. */
  label: string;
  /** Localized current status. */
  message: string;
}

/** Displays the same indeterminate progress used for document validation. */
export function ScannerLivenessProgress({
  state,
  label,
  message,
}: ScannerLivenessProgressProps): JSX.Element {
  return (
    <div className="scanner-liveness__progress" data-state={state}>
      <ScannerValidationStatus label={label} message={message} />
    </div>
  );
}
