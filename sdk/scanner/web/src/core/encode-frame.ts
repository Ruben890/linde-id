import type { Frame } from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

const jpegTimeoutMilliseconds = 6000;

export async function encodeFrame(frame: Frame, signal: AbortSignal): Promise<Blob> {
  const canvas = document.createElement('canvas');
  canvas.width = frame.width;
  canvas.height = frame.height;
  const context = canvas.getContext('2d');
  const deadline = AbortSignal.any([signal, AbortSignal.timeout(jpegTimeoutMilliseconds)]);
  const abortHandlers = new AbortController();
  try {
    deadline.throwIfAborted();
    if (!context) {
      throw new ScannerError(ScannerErrorCode.Core, true);
    }
    context.putImageData(new ImageData(new Uint8ClampedArray(frame.bytes), frame.width, frame.height), 0, 0);
    return await new Promise<Blob>((resolve, reject) => {
      deadline.addEventListener(
        'abort',
        () => reject(signal.aborted ? signal.reason : new ScannerError(ScannerErrorCode.Timeout, true)),
        { once: true, signal: abortHandlers.signal },
      );
      canvas.toBlob(
        (blob) => {
          if (blob) {
            resolve(blob);
          } else {
            reject(new ScannerError(ScannerErrorCode.Core, true));
          }
        },
        'image/jpeg',
        0.9,
      );
    });
  } finally {
    abortHandlers.abort();
    frame.bytes.fill(0);
    context?.clearRect(0, 0, canvas.width, canvas.height);
    canvas.width = 0;
    canvas.height = 0;
  }
}
