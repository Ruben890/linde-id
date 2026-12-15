import type { Frame, CaptureSide, DocumentProfile } from '../contracts/types.js';
/** Cámara intercambiable. Entrega RGBA sin estirar la imagen y respeta AbortSignal. */
export interface CameraAdapter {
  /** Solicita acceso y prepara la cámara; recibe la cancelación de la sesión. */
  start(signal: AbortSignal): Promise<void>;
  /** Devuelve una captura completa del perfil indicado como Promise<Frame>. */
  capture(signal: AbortSignal, profile?: DocumentProfile): Promise<Frame>;
  /** Muestreo acotado opcional, en el mismo sistema de coordenadas que la vista previa. */
  sample?(signal: AbortSignal, profile: DocumentProfile): Promise<Frame>;
  /** Enfoca un punto normalizado de la vista previa, si la cámara lo admite. */
  focusDocument?(
    point: { x: number; y: number },
    profile: DocumentProfile,
    signal: AbortSignal,
  ): Promise<boolean>;
  /** Cambia al lado solicitado; no inicia validación biométrica. */
  setSide?(side: CaptureSide, signal: AbortSignal): Promise<void>;
  /** Detiene pistas y libera recursos, incluso después de un error. */
  stop(): void;
}
