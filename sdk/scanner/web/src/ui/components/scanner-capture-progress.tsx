import type { JSX } from 'react';

/** Texto y estilos de la barra de estado de una captura. */
export interface ScannerCaptureProgressProps {
  /** Texto visible que describe lo que está ocurriendo. */
  readonly label: string;
  /** Etiqueta accesible opcional para la barra de progreso. */
  readonly barLabel?: string;
  /** Clases CSS del contenedor que asigna la aplicación. */
  readonly className?: string;
  /** Clases CSS aplicadas directamente a la barra. */
  readonly barClassName?: string;
}

/** La red y el procesamiento todavía no publican un porcentaje. */
export function ScannerCaptureProgress({
  label,
  barLabel = label,
  className = 'grid gap-2',
  barClassName = 'progress progress-primary w-full',
}: ScannerCaptureProgressProps): JSX.Element {
  return (
    <div className={className}>
      <progress className={barClassName} aria-label={barLabel} />
      <p>{label}</p>
    </div>
  );
}
