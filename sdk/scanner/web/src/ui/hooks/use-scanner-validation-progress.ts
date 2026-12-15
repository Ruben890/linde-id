import { useEffect, useReducer } from 'react';
import { ScannerEventType, type Progress } from '../../contracts/types.js';
import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';

/** Entrega el último evento documental real para mostrar el progreso en una pantalla React propia. */
export function useScannerValidationProgress(scanner: LindeIdScanner | undefined): Progress | undefined {
  const [, refresh] = useReducer((revision: number) => revision + 1, 0);
  useEffect(() => {
    if (!scanner) return;
    const detach = scanner.on((event) => {
      if (
        event.type === ScannerEventType.ValidationProgress ||
        event.type === ScannerEventType.DocumentRestarted
      ) {
        refresh();
      }
    });
    refresh();
    return detach;
  }, [scanner]);
  return scanner?.validationProgress;
}
