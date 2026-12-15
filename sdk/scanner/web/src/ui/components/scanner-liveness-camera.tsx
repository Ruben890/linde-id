import { useId, type JSX, type ReactNode } from 'react';
import { defaultScannerTexts, type ScannerTexts } from '../../configuration/scanner-texts.js';

export enum ScannerLivenessCameraHint {
  Center = 'CENTER',
  MoveCloser = 'MOVE_CLOSER',
  MoveBack = 'MOVE_BACK',
  ImproveLighting = 'IMPROVE_LIGHTING',
  HoldStill = 'HOLD_STILL',
}

const hintKeys = {
  [ScannerLivenessCameraHint.Center]: 'faceGuide',
  [ScannerLivenessCameraHint.MoveCloser]: 'livenessMoveCloser',
  [ScannerLivenessCameraHint.MoveBack]: 'livenessMoveBack',
  [ScannerLivenessCameraHint.ImproveLighting]: 'livenessLight',
  [ScannerLivenessCameraHint.HoldStill]: 'livenessHoldStill',
} as const satisfies Record<ScannerLivenessCameraHint, keyof ScannerTexts>;

type CameraTextKey = (typeof hintKeys)[ScannerLivenessCameraHint] | 'livenessCameraLabel';

export interface ScannerLivenessCameraProps {
  /** Vista de cámara o desafío del proveedor, incluido su encuadre. */
  children: ReactNode;
  /** Textos efectivos de la instancia según el idioma seleccionado. */
  texts: Pick<ScannerTexts, CameraTextKey>;
  /** Instrucción del detector que se muestra debajo de la cámara. */
  hint?: ScannerLivenessCameraHint;
}

/** Vista reutilizable de cámara con ayuda localizada siempre visible. */
export function ScannerLivenessCamera({
  children,
  texts,
  hint = ScannerLivenessCameraHint.Center,
}: ScannerLivenessCameraProps): JSX.Element {
  const helpId = useId();
  const key = hintKeys[hint] ?? hintKeys[ScannerLivenessCameraHint.Center];
  const help = texts[key]?.trim() || texts.faceGuide?.trim() || defaultScannerTexts.faceGuide;

  return (
    <div className="grid min-w-0 gap-3">
      <div
        role="group"
        aria-label={texts.livenessCameraLabel}
        aria-describedby={helpId}
        className="min-w-0 overflow-hidden rounded-2xl bg-[var(--scanner-camera)] text-[var(--scanner-on-camera)]"
      >
        {children}
      </div>
      <p
        id={helpId}
        role="status"
        className="rounded-xl bg-base-200 px-4 py-3 text-center text-sm leading-relaxed"
      >
        {help}
      </p>
    </div>
  );
}
