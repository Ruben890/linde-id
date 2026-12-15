import { normalizedCorners, hasCaptureFraming, hasDocumentFraming } from './document-framing.js';
import { DocumentProfile, QualityCode, type Quality, type Frame } from '../contracts/types.js';

export const defaultAutomaticCaptureDelayMs = 500;

/** One analysis at a time. Stopping waits for its buffer to be released before a full capture. */
export class CaptureMonitor {
  private controller: AbortController | undefined;
  private timer: ReturnType<typeof setTimeout> | undefined;
  private pending: Promise<void> | undefined;
  private stableCorners: readonly number[] = [];
  private since: number | undefined;

  start(
    sample: (signal: AbortSignal, profile: DocumentProfile) => Promise<Frame>,
    analyze: (frame: Frame, signal: AbortSignal) => Promise<Quality>,
    profile: DocumentProfile,
    feedback: (quality: Quality) => void,
    capture: (() => void) | undefined,
    delayMs = defaultAutomaticCaptureDelayMs,
    focus?: (point: { x: number; y: number }, signal: AbortSignal) => Promise<boolean>,
    focusVerticalPosition = 0.5,
  ): void {
    if (this.controller) return;
    const controller = new AbortController();
    this.controller = controller;
    let focusedCorners: readonly number[] | undefined;
    let focusAttempts = 0;
    let retryFocusAfter = 0;
    // Reset even when the tab is hidden and restored between two samples.
    document.addEventListener('visibilitychange', () => this.resetStability(), { signal: controller.signal });

    const tick = async (): Promise<void> => {
      if (controller.signal.aborted) return;
      if (document.visibilityState !== 'visible') {
        this.resetStability();
        feedback({
          code: QualityCode.Cropped,
          corners: [],
          normalizedCorners: [],
          sharpness: 0,
          illumination: 0,
          glare: 0,
        });
      } else {
        const frame = await sample(controller.signal, profile);
        const width = frame.width;
        const height = frame.height;
        const quality = await analyze(frame, controller.signal);
        if (controller.signal.aborted) return;
        const corners = normalizedCorners(quality, width, height);
        const ready = document.visibilityState === 'visible' && hasCaptureFraming(quality, corners);
        const still =
          ready &&
          this.stableCorners.length === 8 &&
          corners.every((value, index) => Math.abs(value - (this.stableCorners[index] ?? 0)) < 0.015);
        const now = performance.now();
        if (!ready) {
          this.resetStability();
        } else if (!still) {
          this.since = now;
          this.stableCorners = corners;
        }
        const stable = still && this.since !== undefined && now - this.since >= delayMs;
        let code = quality.code;
        if (!ready && code === QualityCode.Accepted) code = QualityCode.Cropped;
        feedback({ ...quality, code, normalizedCorners: corners });
        const blurry = quality.code === QualityCode.Blur && hasDocumentFraming(corners);
        if (document.visibilityState === 'visible' && focus && (ready || blurry)) {
          const moved =
            !focusedCorners ||
            corners.some((value, index) => Math.abs(value - (focusedCorners?.[index] ?? value)) >= 0.06);
          const retry = blurry && focusAttempts === 1 && now >= retryFocusAfter;
          if (moved || retry) {
            focusAttempts = moved ? 1 : 2;
            focusedCorners = corners;
            const x = ((corners[0] ?? 0) + (corners[2] ?? 0) + (corners[4] ?? 0) + (corners[6] ?? 0)) / 4;
            const top = ((corners[1] ?? 0) + (corners[3] ?? 0)) / 2;
            const bottom = ((corners[5] ?? 0) + (corners[7] ?? 0)) / 2;
            const focused = await focus(
              { x, y: top + (bottom - top) * focusVerticalPosition },
              controller.signal,
            );
            retryFocusAfter = performance.now() + 750;
            if (focused) {
              if (controller.signal.aborted) return;
              this.resetStability();
              this.timer = setTimeout(run, 250);
              return;
            }
          }
        }
        if (stable && capture) {
          // Schedule outside this promise so capture can await stop without waiting on itself.
          this.timer = setTimeout(() => {
            if (
              !controller.signal.aborted &&
              document.visibilityState === 'visible' &&
              this.since !== undefined
            ) {
              capture();
            } else if (!controller.signal.aborted) {
              run();
            }
          }, 0);
          return;
        }
      }
      this.timer = setTimeout(run, 250);
    };

    const run = (): void => {
      this.pending = tick().catch(() => {
        // Live guidance is optional; manual capture retains error reporting and validation.
        if (this.controller === controller) {
          feedback({
            code: QualityCode.Cropped,
            corners: [],
            normalizedCorners: [],
            sharpness: 0,
            illumination: 0,
            glare: 0,
          });
          this.stop();
        }
      });
    };

    run();
  }

  stop(): void {
    this.controller?.abort();
    this.controller = undefined;
    clearTimeout(this.timer);
    this.resetStability();
  }

  private resetStability(): void {
    this.stableCorners = [];
    this.since = undefined;
  }

  async pause(): Promise<void> {
    this.stop();
    await this.pending;
  }
}
