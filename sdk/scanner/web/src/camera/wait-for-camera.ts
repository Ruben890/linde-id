/** getUserMedia cannot be cancelled; release streams that arrive after cancellation. */
export function waitForCamera<T>(
  operation: Promise<T>,
  signal: AbortSignal,
  release: (value: T) => void,
): Promise<T> {
  return new Promise<T>((resolve, reject) => {
    const abort = (): void => reject(signal.reason);

    signal.addEventListener('abort', abort, { once: true });
    if (signal.aborted) {
      abort();
    }
    operation.then(
      (value) => {
        signal.removeEventListener('abort', abort);
        if (signal.aborted) {
          release(value);
          return;
        }
        resolve(value);
      },
      (error: unknown) => {
        signal.removeEventListener('abort', abort);
        reject(error);
      },
    );
  });
}
