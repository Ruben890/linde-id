import { useEffect, useRef, type RefObject } from 'react';
import type { ViewStage } from '../view-stage.js';

export function useStepFocus(stage: ViewStage): RefObject<HTMLElement | null> {
  const region = useRef<HTMLElement>(null);
  const previous = useRef(stage);
  useEffect(() => {
    if (previous.current !== stage) {
      region.current?.querySelector<HTMLElement>('h2')?.focus();
      previous.current = stage;
    }
  }, [stage]);
  return region;
}
