import type { JSX } from 'react';

/** Texto, animación y estilo de una indicación de comprobación reutilizable. */
export interface ScannerValidationStatusProps {
  /** Nombre accesible de la operación que se está comprobando. */
  readonly label: string;
  /** Texto visible del último estado confirmado por el servidor. */
  readonly message: string;
  /** Muestra el indicador mientras la operación sigue pendiente. Predeterminado: true. */
  readonly loading?: boolean;
  /** Clases CSS opcionales para el contenedor. */
  readonly className?: string;
}

/** Barra indeterminada y mensaje en vivo, para la pantalla incluida o una interfaz propia. */
export function ScannerValidationStatus({
  label,
  message,
  loading = true,
  className,
}: ScannerValidationStatusProps): JSX.Element {
  return (
    <div className={className}>
      {loading && (
        <>
          <progress aria-label={label} className="scanner-validation-progress-native sr-only" />
          <div
            className="scanner-validation-progress-track my-5 h-1.5 overflow-hidden rounded-full bg-base-300"
            aria-hidden="true"
          >
            <div className="scanner-validation-slide h-full w-1/3 rounded-full bg-primary" />
          </div>
        </>
      )}
      <p role="status" aria-atomic="true">
        {message}
      </p>
    </div>
  );
}
