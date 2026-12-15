/** Wait for actual camera pixels, not another read of the last compositor frame. */
export function nextVideoFrame(video: HTMLVideoElement, signal: AbortSignal): Promise<void> {
  return new Promise<void>((resolve, reject) => {
    let callback: number | undefined;
    let timer: ReturnType<typeof setTimeout> | undefined;

    function cleanup(): void {
      if (callback !== undefined) video.cancelVideoFrameCallback(callback);
      clearTimeout(timer);
      signal.removeEventListener('abort', abort);
    }

    function abort(): void {
      cleanup();
      reject(signal.reason);
    }

    function ready(): void {
      cleanup();
      resolve();
    }

    signal.addEventListener('abort', abort, { once: true });
    if (signal.aborted) {
      abort();
    } else if (typeof video.requestVideoFrameCallback === 'function') {
      callback = video.requestVideoFrameCallback(ready);
    } else {
      // Older browsers: allow a camera frame interval before the synchronous canvas read.
      timer = setTimeout(ready, 50);
    }
  });
}
