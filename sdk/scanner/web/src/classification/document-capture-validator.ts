import type { CaptureSide, DocumentProfile } from '../contracts/types.js';

/** Puerto opcional para comprobar la cara y el perfil de una captura. */
export interface DocumentCaptureValidator {
  /** Carga capacidades antes de abrir la cámara. Las implementaciones locales pueden omitir este método. */
  initialize?(signal: AbortSignal): Promise<void>;
  /** Comprueba que la imagen corresponda al lado y perfil solicitados; admite cancelación. */
  validate(image: Blob, side: CaptureSide, profile: DocumentProfile, signal: AbortSignal): Promise<void>;
  /** Actualiza la credencial temporal y reinicia la conexión del scanner. */
  setSessionToken?(token: string): void;
}
