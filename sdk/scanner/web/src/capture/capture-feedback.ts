import { ScannerErrorCode } from '../contracts/errors.js';
import type { ScannerMessageKey } from '../localization/contracts/scanner-localization.js';
import { CaptureSide, DocumentProfile, QualityCode, type ScannerState } from '../contracts/types.js';

/** Modos de disparo de la cámara. */
export const CaptureMode = {
  /** Dispara cuando la calidad y la estabilidad cumplen la configuración. */
  Automatic: 'automatic',
  /** Espera la acción de captura de la aplicación. */
  Manual: 'manual',
} as const;
/** Modos de disparo automático o manual. */
export type CaptureMode = (typeof CaptureMode)[keyof typeof CaptureMode];

/** Estados visuales que puede representar un encuadre. */
export const CaptureFeedbackTone = {
  /** Todavía no hay una indicación de calidad aplicable. */
  Neutral: 'neutral',
  /** El encuadre cumple las condiciones visuales. */
  Ready: 'ready',
  /** El usuario debe corregir el encuadre o la calidad. */
  Warning: 'warning',
} as const;
/** Estado visual del encuadre: neutral, listo o advertencia. */
export type CaptureFeedbackTone = (typeof CaptureFeedbackTone)[keyof typeof CaptureFeedbackTone];

/** Datos de presentación que puede consumir cualquier UI sin acceso a imágenes u OCR. */
export interface ScannerCaptureFeedback {
  /** Modo de disparo de esta captura. */
  readonly mode: CaptureMode;
  /** Estado actual del scanner en el navegador. */
  readonly state: ScannerState;
  /** Lado o región que corresponde al paso actual. */
  readonly side: CaptureSide;
  /** Perfil de documento que determina las instrucciones y el aspecto del marco. */
  readonly profile: DocumentProfile;
  /** Código de retroalimentación visual de la cámara. */
  readonly qualityCode?: QualityCode;
  /** Cuatro esquinas en coordenadas normalizadas o una lista vacía. */
  readonly outline: readonly number[];
  /** Relación entre ancho y alto del área de captura. */
  readonly viewportRatio: number;
  /** Clave de i18n de la instrucción inicial. */
  readonly hintKey: ScannerMessageKey;
  /** Instrucción inicial correspondiente al documento y a su lado. */
  readonly hint: string;
  /** Clave de i18n del mensaje actual. */
  readonly messageKey: ScannerMessageKey;
  /** Mensaje localizado de estado o ayuda para el usuario. */
  readonly message: string;
  /** Estado visual que puede usar el marco para cambiar de color. */
  readonly tone: CaptureFeedbackTone;
  /** Indica si corresponde habilitar el botón de foto. */
  readonly canCapture: boolean;
}

export function captureQualityKey(
  profile: DocumentProfile,
  side: CaptureSide,
  code: QualityCode | undefined,
  mode: CaptureMode = CaptureMode.Automatic,
): ScannerMessageKey {
  if (side === CaptureSide.Face) return 'faceGuide';
  if (code === undefined) {
    return profile === DocumentProfile.Passport ? 'passportFrameHint' : 'documentGuide';
  }

  const messages: Record<QualityCode, ScannerMessageKey> = {
    [QualityCode.Accepted]: mode === CaptureMode.Automatic ? 'holdStill' : 'readyToCapture',
    [QualityCode.Blur]: 'qualityBlur',
    [QualityCode.Dark]: 'qualityDark',
    [QualityCode.Glare]: 'qualityGlare',
    [QualityCode.Cropped]: profile === DocumentProfile.Passport ? 'passportCropped' : 'qualityCropped',
    [QualityCode.MrzIncomplete]:
      profile === DocumentProfile.Passport ? 'passportMrzIncomplete' : 'qualityMrzIncomplete',
  };
  return messages[code];
}

export function captureInstructionKey(
  profile: DocumentProfile,
  side: CaptureSide,
  mode: CaptureMode,
): ScannerMessageKey {
  if (side === CaptureSide.Face) return 'faceGuide';
  if (profile === DocumentProfile.Passport) return 'passportPhotoHint';
  return mode === CaptureMode.Manual ? 'manualCaptureHint' : 'automaticHint';
}

export function captureErrorKey(code: ScannerErrorCode): ScannerMessageKey {
  const messages: Partial<Record<ScannerErrorCode, ScannerMessageKey>> = {
    [ScannerErrorCode.ImageReused]: 'imageReused',
    [ScannerErrorCode.DocumentWrongSide]: 'documentWrongSide',
    [ScannerErrorCode.DocumentUnrecognized]: 'documentUnrecognized',
    [ScannerErrorCode.DocumentNumberRequired]: 'documentNumberError',
    [ScannerErrorCode.CameraHelpRequired]: 'cameraHelpRequired',
    [ScannerErrorCode.PassportPhotoRequired]: 'passportPhotoHint',
    [ScannerErrorCode.InvalidPassportPhoto]: 'passportPhotoInvalid',
    [ScannerErrorCode.CameraDenied]: 'cameraDenied',
    [ScannerErrorCode.CameraUnavailable]: 'cameraUnavailable',
    [ScannerErrorCode.AccessExpired]: 'accessExpired',
    [ScannerErrorCode.SessionExpired]: 'accessExpired',
    [ScannerErrorCode.MobileRequired]: 'mobileRequired',
    [ScannerErrorCode.InvalidConfiguration]: 'invalidConfiguration',
    [ScannerErrorCode.Timeout]: 'captureTimeout',
    [ScannerErrorCode.Core]: 'captureUnavailable',
  };
  return messages[code] ?? 'networkError';
}
