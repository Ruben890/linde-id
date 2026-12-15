import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

/** Límites y preferencias de la cámara para vídeo y captura. */
export interface BrowserCameraOptions {
  /** Request continuous focus only when advertised by the camera. Default true. */
  autoFocus?: boolean;
  /** Optional focus constraint deadline, milliseconds; default 1000, range 100–5000. */
  focusTimeoutMilliseconds?: number;
  /** Deadline for a new video frame, milliseconds; default 2000, range 100–5000. */
  frameTimeoutMilliseconds?: number;
}

export function cameraOptions(options: BrowserCameraOptions): Required<BrowserCameraOptions> {
  const resolved = {
    autoFocus: options.autoFocus ?? true,
    focusTimeoutMilliseconds: options.focusTimeoutMilliseconds ?? 1000,
    frameTimeoutMilliseconds: options.frameTimeoutMilliseconds ?? 2000,
  };
  if (
    typeof resolved.autoFocus !== 'boolean' ||
    [resolved.focusTimeoutMilliseconds, resolved.frameTimeoutMilliseconds].some(
      (value) => !Number.isInteger(value) || value < 100 || value > 5000,
    )
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  return resolved;
}
