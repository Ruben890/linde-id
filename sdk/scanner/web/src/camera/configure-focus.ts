import { waitForCamera } from './wait-for-camera.js';

const continuousFocus = 'continuous';

type FocusConstraintSet = MediaTrackConstraintSet & { focusMode: typeof continuousFocus };

/** Optional browser capability; unsupported focus must not prevent camera access. */
export async function configureFocus(
  track: MediaStreamTrack,
  signal: AbortSignal,
  timeoutMilliseconds: number,
): Promise<void> {
  try {
    const capabilities: (MediaTrackCapabilities & { focusMode?: string[] }) | undefined =
      track.getCapabilities?.();
    if (!capabilities?.focusMode?.includes(continuousFocus)) return;
    // Chromium handles image capture settings separately from resolution and facing mode.
    const focus: FocusConstraintSet = { focusMode: continuousFocus };
    await waitForCamera(
      track.applyConstraints({ ...track.getConstraints?.(), advanced: [focus] }),
      AbortSignal.any([signal, AbortSignal.timeout(timeoutMilliseconds)]),
      () => undefined,
    );
  } catch {
    signal.throwIfAborted();
  }
}

type FocusPoint = { x: number; y: number };
type DocumentFocusConstraint = MediaTrackConstraintSet & {
  focusMode: 'single-shot' | 'continuous';
  pointsOfInterest?: FocusPoint[];
};

export async function focusDocumentTrack(
  track: MediaStreamTrack,
  point: FocusPoint,
  signal: AbortSignal,
  timeoutMilliseconds: number,
): Promise<boolean> {
  try {
    const capabilities: (MediaTrackCapabilities & { focusMode?: string[] }) | undefined =
      track.getCapabilities?.();
    const supported: (MediaTrackSupportedConstraints & { pointsOfInterest?: boolean }) | undefined =
      navigator.mediaDevices?.getSupportedConstraints?.();
    const modes = capabilities?.focusMode ?? [];
    const focus: DocumentFocusConstraint = { focusMode: 'continuous' };
    if (modes.includes('single-shot')) {
      focus.focusMode = 'single-shot';
    } else if (!modes.includes('continuous') || !supported?.pointsOfInterest) {
      return false;
    }

    if (supported?.pointsOfInterest) focus.pointsOfInterest = [point];
    const constraints = track.getConstraints();
    const advanced = constraints.advanced?.filter((entry) => !('focusMode' in entry)) ?? [];
    signal.throwIfAborted();
    await waitForCamera(
      track.applyConstraints({ ...constraints, advanced: [...advanced, focus] }),
      AbortSignal.any([signal, AbortSignal.timeout(timeoutMilliseconds)]),
      () => undefined,
    );
    return true;
  } catch {
    signal.throwIfAborted();
    return false;
  }
}
