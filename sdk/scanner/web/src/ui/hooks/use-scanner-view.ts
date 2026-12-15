import type { ScannerTexts } from '../../configuration/scanner-texts.js';
import { useEffect, useReducer, useState } from 'react';
import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';
import { ScannerViewModel } from '../scanner-view-model.js';

export function useScannerView(scanner: LindeIdScanner | undefined, texts: ScannerTexts): ScannerViewModel {
  const [model] = useState(() => new ScannerViewModel());
  model.texts = texts;
  const [, update] = useReducer((value: number) => value + 1, 0);
  useEffect(() => {
    model.connect(scanner, update);
    void model.resumePassport();
    return () => model.disconnect();
  }, [model, scanner]);
  return model;
}
