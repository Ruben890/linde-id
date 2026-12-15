import type { JSX } from 'react';
import type { ScannerProblem } from '../../localization/scanner-problem.js';

/** Datos localizados y clase opcional para una pantalla de error. */
export interface ScannerErrorDetailsProps {
  /** Código estable y explicación que se van a mostrar. */
  readonly problem: ScannerProblem;
  /** Muestra el código técnico. Predeterminado: true. */
  readonly showCode?: boolean;
  /** Clases CSS asignadas por la aplicación. */
  readonly className?: string;
}

/** Muestra el código en negrita y la explicación en texto normal debajo. */
export function ScannerErrorDetails({
  problem,
  showCode = true,
  className,
}: ScannerErrorDetailsProps): JSX.Element {
  return (
    <div className={className} role="alert" aria-atomic="true">
      {showCode && <strong className="block break-words">{problem.code}</strong>}
      <p className="font-normal">{problem.message}</p>
    </div>
  );
}
