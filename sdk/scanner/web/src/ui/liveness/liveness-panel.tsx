import { useId, type ComponentType, type JSX, type ReactNode } from 'react';
import { ScannerLivenessProgress, type ScannerLivenessProgressProps } from './liveness-progress.js';

export { ScannerLivenessProgress, ScannerLivenessProgressState } from './liveness-progress.js';
export type { ScannerLivenessProgressProps } from './liveness-progress.js';

export interface ScannerLivenessPanelProps {
  /** Localized title of this step, when the host does not already display one. */
  title?: string;
  /** Provider view mounted only while the challenge is active. */
  camera?: ReactNode;
  /** Localized guidance shown under an active camera. */
  cameraHelp: string;
  /** Message for the current state, announced as it changes. */
  status?: string;
  /** Progress after the camera challenge, while the server confirms the result. */
  progress?: ScannerLivenessProgressProps;
  /** Optional presentation of the typed progress state. */
  Progress?: ComponentType<ScannerLivenessProgressProps>;
  /** Localized action and handler supplied by the host. */
  action?: { label: string; onClick: () => void; disabled?: boolean };
  /** Localized label and handler that close the active camera. */
  cancel?: { label: string; onClick: () => void };
}

/** Presents the active challenge and its controls in a host or onboarding flow. */
export function ScannerLivenessPanel({
  title,
  camera,
  cameraHelp,
  status,
  progress,
  Progress = ScannerLivenessProgress,
  action,
  cancel,
}: ScannerLivenessPanelProps): JSX.Element {
  const helpId = useId();
  return (
    <div className="scanner-liveness">
      {title && <h3 className="scanner-liveness__title">{title}</h3>}
      {camera && (
        <figure className="scanner-liveness__camera" aria-describedby={helpId}>
          <div className="scanner-liveness__viewport">{camera}</div>
          <figcaption className="scanner-liveness__message" id={helpId}>
            {cameraHelp}
          </figcaption>
        </figure>
      )}
      {progress ? (
        <Progress {...progress} />
      ) : (
        <p className="scanner-liveness__message scanner-liveness__status" role="status">
          {status}
        </p>
      )}
      {action && (
        <button
          className="scanner-liveness__button"
          type="button"
          disabled={action.disabled}
          onClick={action.onClick}
        >
          {action.label}
        </button>
      )}
      {cancel && (
        <button
          className="scanner-liveness__button scanner-liveness__button--secondary"
          type="button"
          onClick={cancel.onClick}
        >
          {cancel.label}
        </button>
      )}
    </div>
  );
}
