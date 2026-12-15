import type { JSX } from 'react';

/** Fuente, descripción accesible y estilo de la vista previa. */
export interface ScannerPhotoPreviewProps {
  /** URL temporal de la foto, normalmente obtenida de previewUrl. */
  readonly src?: string | undefined;
  /** Descripción accesible de la foto mostrada. */
  readonly alt: string;
  /** Clases CSS del contenedor que asigna la aplicación. */
  readonly className?: string;
}

/** Muestra la foto temporal disponible para revisión. */
export function ScannerPhotoPreview({
  src,
  alt,
  className = 'h-auto max-h-[360px] w-full rounded-xl bg-base-200 object-contain',
}: ScannerPhotoPreviewProps): JSX.Element | null {
  return src ? <img className={className} src={src} alt={alt} /> : null;
}
