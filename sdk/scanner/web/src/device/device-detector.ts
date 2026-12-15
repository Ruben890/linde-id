/** Categorías de dispositivo que orientan la selección de flujo. */
export enum DeviceKind {
  /** El navegador presenta señales compatibles con el flujo móvil. */
  Mobile = 'MOBILE',
  /** El navegador presenta señales compatibles con el flujo de escritorio. */
  Desktop = 'DESKTOP',
  /** Las señales no permiten habilitar de forma coherente el flujo de cámara. */
  Inconsistent = 'INCONSISTENT',
}
/** Señales del navegador usadas para orientar la experiencia. */
export interface DeviceSignals {
  /** Cadena de agente de usuario suministrada por el navegador. */
  userAgent: string;
  /** Identificador de plataforma que devuelve el navegador. */
  platform: string;
  /** Número de puntos táctiles admitidos. */
  touchPoints: number;
  /** Indica si el puntero principal tiene baja precisión. */
  coarsePointer: boolean;
  /** Indicio móvil opcional de la API de agente de usuario. */
  mobileHint?: boolean;
}
/** Puerto que permite sustituir la clasificación del dispositivo. */
export interface DeviceDetector {
  /** Clasifica las señales disponibles del dispositivo. */
  detect(): DeviceKind;
}

/** Clasifica las señales del navegador sin modificar el estado del SDK. */
export function classifyDevice(signals: DeviceSignals): DeviceKind {
  const mobileAgent = /Android|iPhone|iPad|iPod/i.test(signals.userAgent);
  const desktopPlatform = /Win32|Win64|MacIntel|Linux x86_64/i.test(signals.platform);
  const ipad =
    /Macintosh/i.test(signals.userAgent) &&
    signals.platform === 'MacIntel' &&
    signals.touchPoints > 1 &&
    signals.coarsePointer;
  if (ipad) {
    return DeviceKind.Mobile;
  }
  if (mobileAgent || signals.mobileHint === true) {
    if (
      desktopPlatform ||
      signals.touchPoints < 1 ||
      !signals.coarsePointer ||
      signals.mobileHint === false
    ) {
      return DeviceKind.Inconsistent;
    }
    return DeviceKind.Mobile;
  }
  return DeviceKind.Desktop;
}

/** Lee señales del navegador para orientar al usuario hacia cámara o QR. */
export class BrowserDeviceDetector implements DeviceDetector {
  /** Clasifica las señales disponibles del dispositivo. */
  detect(): DeviceKind {
    const hints = navigator as Navigator & { userAgentData?: { mobile: boolean } };
    return classifyDevice({
      userAgent: navigator.userAgent,
      platform: navigator.platform,
      touchPoints: navigator.maxTouchPoints,
      coarsePointer: matchMedia('(pointer: coarse)').matches,
      ...(hints.userAgentData ? { mobileHint: hints.userAgentData.mobile } : {}),
    });
  }
}
