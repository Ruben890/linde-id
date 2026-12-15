import type { JSX } from 'react';
import { LiveCameraGuide, type ScannerDocumentFrameProps } from './live-camera-guide.js';

/** Personalización de las cuatro esquinas de la cámara de pasaporte. */
export type ScannerPassportFrameProps = ScannerDocumentFrameProps;

/** Muestra las cuatro esquinas, que siguen la página de datos cuando se detecta. */
export function PassportPageGuide(props: ScannerPassportFrameProps = {}): JSX.Element {
  return <LiveCameraGuide {...props} />;
}
