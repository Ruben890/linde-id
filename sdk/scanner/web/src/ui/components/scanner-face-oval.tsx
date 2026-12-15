import type { JSX } from 'react';
import { faceFrameOval } from '../../capture/document-outline.js';

/** Personalización del color y estilo del óvalo facial. */
export interface ScannerFaceOvalProps {
  /** Clases CSS del contenedor que asigna la aplicación. */
  readonly className?: string;
  /** Color del contorno o de la guía de captura. */
  readonly color?: string;
}

/** Óvalo decorativo reutilizable para alinear el rostro. */
export function ScannerFaceOval({
  className = 'h-full w-full',
  color = 'currentColor',
}: ScannerFaceOvalProps = {}): JSX.Element {
  return (
    <svg viewBox="0 0 320 240" fill="none" aria-hidden="true" className={className}>
      <ellipse {...faceFrameOval} stroke={color} strokeWidth="3" strokeDasharray="8 7" />
    </svg>
  );
}
