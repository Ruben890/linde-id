import { useEffect } from 'react';
import type { ScannerViewModel } from '../scanner-view-model.js';

export function useValidationWait(model: ScannerViewModel): void {
  useEffect(() => {
    const timer = setInterval(model.checkValidationWait, 5000);
    return () => clearInterval(timer);
  }, [model]);
}
