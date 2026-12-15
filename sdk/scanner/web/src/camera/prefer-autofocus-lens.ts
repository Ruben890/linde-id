import { waitForCamera } from './wait-for-camera.js';

const focusModes = { manual: 'manual', continuous: 'continuous', singleShot: 'single-shot' } as const;
const maximumAlternatives = 3;
const lensReleaseMilliseconds = 2500;

type FocusCapabilities = MediaTrackCapabilities & {
  focusMode?: string[];
};

type OpenVideoStream = (video: MediaTrackConstraints) => Promise<MediaStream>;

/** Try alternate rear lenses only when the browser reports no adjustable focus on the selected one. */
export async function preferAutofocusLens(
  initial: MediaStream,
  mediaDevices: MediaDevices,
  open: OpenVideoStream,
  signal: AbortSignal,
): Promise<MediaStream> {
  const track = initial.getVideoTracks()[0];
  const settings = track?.getSettings();
  const capabilities: FocusCapabilities | undefined = track?.getCapabilities?.();
  if (
    settings?.facingMode !== 'environment' ||
    !settings.deviceId ||
    capabilities?.focusMode?.length !== 1 ||
    capabilities.focusMode[0] !== focusModes.manual
  ) {
    return initial;
  }

  let devices: MediaDeviceInfo[];
  try {
    devices = await waitForCamera(mediaDevices.enumerateDevices(), signal, () => undefined);
  } catch {
    return initial;
  }
  const alternatives = devices
    .filter(
      (device) => device.kind === 'videoinput' && device.deviceId && device.deviceId !== settings.deviceId,
    )
    .slice(0, maximumAlternatives);
  if (alternatives.length === 0 || signal.aborted) return initial;

  initial.getTracks().forEach((candidate) => candidate.stop());
  for (const device of alternatives) {
    signal.throwIfAborted();
    let stream: MediaStream;
    try {
      stream = await openAlternate(device.deviceId, open, signal);
    } catch {
      signal.throwIfAborted();
      continue;
    }
    const candidate = stream.getVideoTracks()[0];
    const candidateFocus: FocusCapabilities | undefined = candidate?.getCapabilities?.();
    if (
      candidate?.getSettings().facingMode === 'environment' &&
      candidateFocus?.focusMode?.some(
        (mode) => mode === focusModes.continuous || mode === focusModes.singleShot,
      )
    ) {
      return stream;
    }
    stream.getTracks().forEach((rejected) => rejected.stop());
  }
  return open({ facingMode: { ideal: 'environment' } });
}

async function openAlternate(
  deviceId: string,
  open: OpenVideoStream,
  signal: AbortSignal,
): Promise<MediaStream> {
  const constraints = { facingMode: { exact: 'environment' }, deviceId: { exact: deviceId } };
  try {
    return await open(constraints);
  } catch (error) {
    if (!(error instanceof DOMException) || !['NotReadableError', 'AbortError'].includes(error.name)) {
      throw error;
    }
  }

  // Camera2 can reject the next lens while the stopped stream is still being released.
  signal.throwIfAborted();
  let timer: ReturnType<typeof setTimeout> | undefined;
  try {
    await waitForCamera(
      new Promise<void>((resolve) => {
        timer = setTimeout(resolve, lensReleaseMilliseconds);
      }),
      signal,
      () => undefined,
    );
  } finally {
    clearTimeout(timer);
  }
  signal.throwIfAborted();
  return open(constraints);
}
