import { waitForCamera } from './wait-for-camera.js';

/** Negotiate image size on the selected lens so resolution cannot steer initial lens selection. */
export async function configureResolution(track: MediaStreamTrack, signal: AbortSignal): Promise<void> {
  try {
    await waitForCamera(
      track.applyConstraints({
        ...track.getConstraints(),
        width: { ideal: 2560 },
        height: { ideal: 1920 },
      }),
      signal,
      () => undefined,
    );
  } catch {
    signal.throwIfAborted();
  }
}
