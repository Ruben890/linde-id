import type { JSX } from 'react';

/** Atributos del control visual asociado al selector de archivos nativo. */
export interface ScannerPassportPhotoButtonProps {
  /** ID del input que debe activar el label personalizado. */
  readonly htmlFor: string;
  readonly className: string;
  readonly children: string;
}

/** Estilo predeterminado de los controles para tomar o subir la foto del pasaporte. */
export function ScannerPassportPhotoButton(props: ScannerPassportPhotoButtonProps): JSX.Element {
  return <label {...props} />;
}
