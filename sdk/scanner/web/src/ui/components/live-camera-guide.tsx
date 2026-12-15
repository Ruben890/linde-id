import type { JSX } from 'react';
import { documentFrameCorners, documentOutline } from '../../capture/document-outline.js';

/** Personalización del marco documental y su contorno detectado. */
export interface ScannerDocumentFrameProps {
  /** Cuatro esquinas detectadas en el espacio de coordenadas del fotograma. */
  readonly corners?: readonly number[];
  /** Clases CSS del contenedor que asigna la aplicación. */
  readonly className?: string;
  /** Color del contorno o de la guía de captura. */
  readonly color?: string;
  /** Color de las marcas estáticas de las esquinas. */
  readonly cornerColor?: string;
}

/** Marco reutilizable con guías y esquinas detectadas del documento. */
export function LiveCameraGuide({
  corners = [],
  className = 'h-full w-full',
  color = 'currentColor',
  cornerColor = 'var(--scanner-on-camera, currentColor)',
}: ScannerDocumentFrameProps): JSX.Element {
  const outline = documentOutline(corners);
  return (
    <svg
      viewBox="0 0 100 100"
      preserveAspectRatio="none"
      aria-hidden="true"
      className={className}
      fill="none"
    >
      <path
        d={documentFrameCorners}
        stroke={cornerColor}
        opacity="0.4"
        strokeWidth="1.5"
        vectorEffect="non-scaling-stroke"
      />
      {outline && (
        <path
          data-document-outline="detected"
          d={outline}
          stroke={color}
          strokeWidth="4"
          vectorEffect="non-scaling-stroke"
          strokeLinejoin="round"
        />
      )}
    </svg>
  );
}
