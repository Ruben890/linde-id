import { useEffect, useReducer } from 'react';
import { ScannerState } from '../../contracts/types.js';
import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';

/** Acciones y datos reactivos de captura para una pantalla React propia. */
export function useScannerCapture(scanner: LindeIdScanner) {
  const [, refresh] = useReducer((revision: number) => revision + 1, 0);
  useEffect(() => {
    const detach = scanner.on(() => refresh());
    refresh();
    return detach;
  }, [scanner]);

  return {
    /** Estado vigente de la cámara, revisión o subida. */
    state: scanner.state,
    /** URL temporal para ScannerPhotoPreview, cuando se habilita y la foto es manual. */
    previewUrl: scanner.previewUrl,
    /** Indica si la foto está pendiente de confirmación manual. */
    reviewing: scanner.state === ScannerState.Preview,
    /** Toma una foto manual del lado activo. */
    takePhoto: () => scanner.capture(),
    /** Descarta la foto y vuelve a la cámara para fotografiar el mismo lado. */
    retake: () => scanner.retake(),
    /** Confirma la captura manual y solicita la subida. */
    confirm: () => scanner.confirmCapture(),
  };
}
