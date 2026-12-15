import type { JSX } from 'react';
import { ViewStage } from '../view-stage.js';

export function ScannerProgress({ stage }: { stage: ViewStage }): JSX.Element {
  const progress = [
    ViewStage.Welcome,
    ViewStage.Document,
    ViewStage.Guide,
    ViewStage.Camera,
    ViewStage.Review,
    ViewStage.Loading,
    ViewStage.Liveness,
    ViewStage.Closed,
    ViewStage.Error,
  ].indexOf(stage);
  return (
    <div className="flex gap-1.5 px-6 py-2.5" aria-hidden="true">
      {[0, 2, 4].map((step) => (
        <span
          key={step}
          className={progress >= step ? 'h-1 flex-1 rounded bg-primary' : 'h-1 flex-1 rounded bg-base-300'}
        />
      ))}
    </div>
  );
}
