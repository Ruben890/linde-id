import type { CoreAdapter } from './core-adapter.js';
import type {
  CaptureSide,
  DocumentProfile,
  Frame,
  ProcessedFrame,
  QualityPolicy,
} from '../contracts/types.js';
import type { CoreRequest, CoreResponse } from './worker-protocol.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

/** Adaptador de calidad de imagen que ejecuta el núcleo Rust/WASM en el navegador. */
export class WasmCore implements CoreAdapter {
  private worker: Worker | undefined;
  private busy = false;
  private sequence = 0;
  private rejectPending: (() => void) | undefined;

  /** Evalúa la calidad y prepara el fotograma según el documento y el lado. */
  async process(
    frame: Frame,
    side: CaptureSide,
    profile: DocumentProfile,
    policy: QualityPolicy,
    signal: AbortSignal,
    preserveBackMargin = false,
  ): Promise<ProcessedFrame> {
    signal.throwIfAborted();
    if (this.busy) {
      throw new ScannerError(ScannerErrorCode.Busy);
    }
    if (frame.width * frame.height > 2560 * 1920 || frame.bytes.length !== frame.width * frame.height * 4) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    this.busy = true;
    const worker = (this.worker ??= new Worker(new URL('./scanner-worker.js', import.meta.url), {
      type: 'module',
    }));
    const id = ++this.sequence;
    return new Promise<ProcessedFrame>((resolve, reject) => {
      const cleanup = (): void => {
        clearTimeout(timer);
        signal.removeEventListener('abort', abort);
        worker.onmessage = null;
        worker.onerror = null;
        this.busy = false;
        this.rejectPending = undefined;
      };

      const abort = (): void => {
        cleanup();
        worker.terminate();
        this.worker = undefined;
        reject(new ScannerError(ScannerErrorCode.Timeout, true));
      };

      const timer = setTimeout(abort, 10_000);
      this.rejectPending = abort;
      signal.addEventListener('abort', abort, { once: true });
      worker.onerror = abort;
      worker.onmessage = (event: MessageEvent<CoreResponse>): void => {
        if (event.data.id !== id) {
          return;
        }
        cleanup();
        if ('error' in event.data) {
          reject(new ScannerError(ScannerErrorCode.Core, true));
        } else {
          resolve(event.data.value);
        }
      };
      worker.postMessage({ id, frame, side, profile, policy, preserveBackMargin } satisfies CoreRequest, [
        frame.bytes.buffer,
      ]);
    });
  }

  /** Libera los recursos y suscripciones que posee esta instancia. */
  dispose(): void {
    this.rejectPending?.();
    this.worker?.terminate();
    this.worker = undefined;
  }
}
