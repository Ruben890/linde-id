import { useEffect, useState, type RefObject } from 'react';
import type { LindeIdSdkOptions } from '../../onboarding/contracts.js';
import { createLindeIdSDK, type LindeIdSdk } from '../../onboarding/linde-id-sdk.js';

/** Crea una instancia por montaje. Mantén options estable mientras dure la sesión. */
export function useLindeIdVerification(
  options: LindeIdSdkOptions,
  container?: RefObject<HTMLElement | null>,
): LindeIdSdk | undefined {
  const [sdk, setSdk] = useState<LindeIdSdk>();
  useEffect(() => {
    const instance = createLindeIdSDK(options);
    if (container?.current) instance.mount(container.current);
    setSdk(instance);
    return () => instance.dispose();
  }, [options, container]);
  return sdk;
}
