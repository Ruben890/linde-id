import { ScannerCaptureProgress } from './scanner-capture-progress.js';
import type { JSX } from 'react';
import type { ScannerViewModel } from '../scanner-view-model.js';
import { CaptureSide } from '../../contracts/types.js';

export function CaptureFeedback({ model, id }: { model: ScannerViewModel; id: string }): JSX.Element {
  if (model.capturing) {
    return (
      <div id={id}>
        <ScannerCaptureProgress
          label={model.texts.preparingPhotoHint}
          barLabel={model.texts.preparingPhotoLabel}
          className="grid gap-2 rounded-xl bg-base-200 p-3 text-center text-sm"
        />
      </div>
    );
  }
  if (model.error) {
    return (
      <p id={id} className="alert alert-error rounded-xl text-sm" role="alert">
        {model.error}
      </p>
    );
  }
  return (
    <p id={id} className="min-h-12 text-center text-sm" role="status" aria-live="polite">
      {model.side === CaptureSide.Face ? model.texts.faceGuide : model.guidanceText}
    </p>
  );
}
