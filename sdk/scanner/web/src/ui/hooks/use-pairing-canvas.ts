import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';
import type { ScannerViewModel } from '../scanner-view-model.js';

export function usePairingCanvas(model: ScannerViewModel): {
  canvas: RefObject<HTMLCanvasElement | null>;
  pairing: () => void;
  generating: boolean;
} {
  const canvas = useRef<HTMLCanvasElement>(null);
  const pending = useRef(false);
  const [generating, setGenerating] = useState(false);
  const pairing = useCallback((): void => {
    if (!canvas.current || pending.current) return;
    pending.current = true;
    setGenerating(true);
    void model.pairing(canvas.current).finally(() => {
      pending.current = false;
      setGenerating(false);
    });
  }, [model]);

  useEffect(() => {
    pairing();
  }, [pairing]);

  return { canvas, pairing, generating };
}
