import { parseScannerBackendErrorCode, type ScannerBackendErrorCode } from './backend-error-code.js';

/** Códigos estables que la aplicación puede traducir a acciones de recuperación. */
export enum ScannerErrorCode {
  /** La configuración pública del SDK no satisface el contrato. */
  InvalidSdkConfiguration = 'INVALID_SDK_CONFIGURATION',
  /** El flujo requiere los datos de un documento antes de iniciar. */
  DocumentInputRequired = 'DOCUMENT_INPUT_REQUIRED',
  /** El número o el país no superan la prevalidación de entrada. */
  InvalidDocumentNumber = 'INVALID_DOCUMENT_NUMBER',
  /** El perfil solicitado no está habilitado para este flujo. */
  UnsupportedDocumentType = 'UNSUPPORTED_DOCUMENT_TYPE',
  /** El proveedor de sesiones no pudo inicializar la operación. */
  SessionCreationFailed = 'SESSION_CREATION_FAILED',
  /** La credencial o sesión de verificación dejó de estar vigente. */
  SessionExpired = 'SESSION_EXPIRED',
  /** Ya existe una solicitud activa en esta instancia del SDK. */
  DuplicateSessionRequest = 'DUPLICATE_SESSION_REQUEST',
  /** Este flujo requiere continuar desde un dispositivo móvil compatible. */
  MobileRequired = 'MOBILE_REQUIRED',
  /** Alguna opción del scanner está fuera de los límites admitidos. */
  InvalidConfiguration = 'INVALID_CONFIGURATION',
  /** Falta conectar las indicaciones de captura en la interfaz propia. */
  CameraHelpRequired = 'CAMERA_HELP_REQUIRED',
  /** El pasaporte debe recibirse como una foto JPG o PNG. */
  PassportPhotoRequired = 'PASSPORT_PHOTO_REQUIRED',
  /** El archivo no se puede decodificar como una foto admitida. */
  InvalidPassportPhoto = 'INVALID_PASSPORT_PHOTO',
  /** El navegador no concedió permiso de cámara. */
  CameraDenied = 'CAMERA_DENIED',
  /** No se pudo acceder a una cámara compatible. */
  CameraUnavailable = 'CAMERA_UNAVAILABLE',
  /** La cámara o el intento de captura ya se detuvieron. */
  CameraStopped = 'CAMERA_STOPPED',
  /** Hay otra operación en curso y se debe esperar. */
  Busy = 'SCANNER_BUSY',
  /** El scanner liberó los recursos de la instancia. */
  Disposed = 'SCANNER_DISPOSED',
  /** La respuesta recibida no cumple el contrato esperado. */
  InvalidResponse = 'INVALID_RESPONSE',
  /** La solicitud de red no pudo completarse. */
  Network = 'NETWORK_UNAVAILABLE',
  /** La credencial de acceso a la sesión dejó de ser válida. */
  AccessExpired = 'ACCESS_EXPIRED',
  /** El permiso temporal para subir la captura venció. */
  UploadExpired = 'UPLOAD_EXPIRED',
  /** La imagen ya se utilizó en otra captura del intento. */
  ImageReused = 'CAPTURE_IMAGE_REUSED',
  /** La captura corresponde a otro lado del documento. */
  DocumentWrongSide = 'DOCUMENT_WRONG_SIDE',
  /** El adaptador no pudo reconocer el perfil solicitado. */
  DocumentUnrecognized = 'DOCUMENT_UNRECOGNIZED',
  /** Falta vincular a la sesión el número declarado. */
  DocumentNumberRequired = 'DOCUMENT_NUMBER_REQUIRED',
  /** Resultado de la comprobación de calidad de la captura. */
  Quality = 'QUALITY_REJECTED',
  /** La configuración actual no permite la repetición manual. */
  ManualCaptureRetryDisabled = 'MANUAL_CAPTURE_RETRY_DISABLED',
  /** El motor de procesamiento del scanner no está disponible. */
  Core = 'CORE_UNAVAILABLE',
  /** La operación agotó su tiempo de espera. */
  Timeout = 'OPERATION_TIMEOUT',
}

/** Error tipado del SDK con código, posibilidad de reintento y estado HTTP opcional. */
export class ScannerError extends Error {
  /** Construye un error con código estable, indicador de reintento y estado HTTP opcional. */
  constructor(
    public readonly code: ScannerErrorCode,
    public readonly retryable = false,
    public readonly status?: number,
    /** Código público original del backend, cuando se reconoce. */
    public readonly serverCode?: ScannerBackendErrorCode,
  ) {
    super(code);
    this.name = 'ScannerError';
  }
}

// The optional UI and the headless SDK can be loaded from separate bundles.
export function scannerErrorCode(error: unknown): ScannerErrorCode {
  if (error instanceof Error && error.name === 'ScannerError' && 'code' in error) {
    return Object.values(ScannerErrorCode).find((code) => code === error.code) ?? ScannerErrorCode.Network;
  }
  return ScannerErrorCode.Network;
}

export function scannerServerErrorCode(error: unknown): ScannerBackendErrorCode | undefined {
  if (error instanceof Error && error.name === 'ScannerError' && 'serverCode' in error) {
    return parseScannerBackendErrorCode(error.serverCode);
  }
  return undefined;
}
