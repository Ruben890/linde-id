import { ScannerButton } from '../components/scanner-button.js';
import { useId, type JSX } from 'react';
import type { ScannerScreenProps } from '../contracts/screen-props.js';
import { Footer, Eyebrow } from '../components/screen-layout.js';
import { LiveCameraGuide } from '../components/live-camera-guide.js';
import { CameraGuide } from '../components/camera-guide.js';
import { CaptureFeedback } from '../components/capture-feedback.js';
import { CaptureSide } from '../../contracts/types.js';
import { primary, subtle } from '../styles/view-classes.js';

/** Pantalla prearmada de captura del UI Kit para sustituir o componer pantallas. */
export function CameraScreen({ model }: ScannerScreenProps): JSX.Element {
  const feedbackId = useId();
  return (
    <>
      <div className="px-6 pt-6 pb-5">
        <Eyebrow>{model.texts.captureStep}</Eyebrow>
        <h2 tabIndex={-1} className="mb-3 text-[23px] leading-tight font-semibold tracking-tight">
          {model.title}
        </h2>
        <p className="text-sm text-[var(--scanner-muted)]">{model.captureHint}</p>
        {model.isPassportPage && (
          <p className="mt-3 text-xs font-semibold">{model.texts.passportPageLabel}</p>
        )}
      </div>
      <div className="mx-4 overflow-hidden rounded-2xl border border-base-300 bg-[var(--scanner-camera)]">
        <div className="relative" style={{ aspectRatio: model.viewportRatio }}>
          <div className="absolute inset-0">
            <slot name="camera" />
          </div>
          <div
            className="pointer-events-none absolute inset-0 transition-colors motion-reduce:transition-none"
            style={{ color: model.guideColor }}
          >
            <slot name="scanner-icon-captureFrame">
              {model.side === CaptureSide.Face ? (
                <CameraGuide profile={model.selected} side={model.side} />
              ) : (
                <LiveCameraGuide corners={model.outline} />
              )}
            </slot>
          </div>
        </div>
      </div>
      <Footer>
        <slot name="scanner-icon-quality" />
        <CaptureFeedback model={model} id={feedbackId} />
        {model.showCaptureButton && (
          <ScannerButton
            type="button"
            className={primary}
            onClick={model.capture}
            disabled={model.busy}
            aria-describedby={feedbackId}
          >
            {model.captureButtonLabel}
          </ScannerButton>
        )}
        <ScannerButton type="button" className={subtle} onClick={model.cancel}>
          {model.texts.cancel}
        </ScannerButton>
      </Footer>
    </>
  );
}
