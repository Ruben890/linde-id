import type { ScannerBackendErrorCode } from './backend-error-code.js';
import type { DocumentFailureReason } from './document-failure-reason.js';

/** Lado del documento o región facial que corresponde capturar. */
export enum CaptureSide {
  /** Frente de la cédula o página de datos del pasaporte. */
  Front = 'FRONT',
  /** Reverso del documento de identidad. */
  Back = 'BACK',
  /** Captura facial solicitada por el flujo. */
  Face = 'FACE',
}
/** Tipo de documento del flujo: frente/reverso o página de datos. */
export enum DocumentProfile {
  /** Cédula o DNI con frente y reverso. */
  NationalId = 'NATIONAL_ID',
  /** Pasaporte con una página de datos. */
  Passport = 'PASSPORT',
}
/** Estados locales de la cámara y de la experiencia de captura. */
export enum ScannerState {
  /** El scanner está preparado para recibir la orden de inicio. */
  Idle = 'IDLE',
  /** El flujo debe continuar en el dispositivo móvil. */
  Handoff = 'HANDOFF',
  /** La foto está disponible para revisión antes de subir. */
  Preview = 'PREVIEW',
  /** El SDK está iniciando o recuperando la sesión. */
  Starting = 'STARTING',
  /** La cámara está lista para el paso actual. */
  Ready = 'READY',
  /** El SDK captura y prepara la imagen. */
  Capturing = 'CAPTURING',
  /** El SDK está enviando la foto autorizada. */
  Uploading = 'UPLOADING',
  /** El servidor está comprobando la captura. */
  Processing = 'PROCESSING',
  /** El usuario debe corregir la captura o repetir una acción. */
  ActionRequired = 'ACTION_REQUIRED',
  /** El intento o la sesión alcanzaron un estado de cierre. */
  Closed = 'CLOSED',
  /** El scanner encontró un fallo que requiere recuperación. */
  Error = 'ERROR',
  /** El scanner liberó los recursos de la instancia. */
  Disposed = 'DISPOSED',
}
/** Estados autoritativos de una verificación devueltos por la API. */
export enum SessionStatus {
  /** La sesión existe y espera comenzar la captura. */
  Created = 'CREATED',
  /** El flujo espera el dispositivo que capturará la imagen. */
  Waiting = 'WAITING_FOR_DEVICE',
  /** El servidor espera el frente o la página de datos. */
  FrontPending = 'FRONT_PENDING',
  /** El servidor procesa la captura del frente. */
  FrontProcessing = 'FRONT_PROCESSING',
  /** El servidor espera el reverso. */
  BackPending = 'BACK_PENDING',
  /** El servidor procesa la captura del reverso. */
  BackProcessing = 'BACK_PROCESSING',
  /** El servidor comprueba la identidad documental. */
  DocumentValidating = 'DOCUMENT_VALIDATING',
  /** El intento terminó y la sesión admite otro intento documental. */
  DocumentRetryRequired = 'DOCUMENT_RETRY_REQUIRED',
  /** El servidor espera el paso facial. */
  FacePending = 'FACE_PENDING',
  /** El servidor procesa la evidencia facial. */
  FaceProcessing = 'FACE_PROCESSING',
  /** La verificación llegó a su resultado de éxito confirmado. */
  Completed = 'COMPLETED',
  /** El servidor rechazó la verificación. */
  Rejected = 'REJECTED',
  /** La verificación requiere revisión adicional. */
  Review = 'REVIEW_REQUIRED',
  /** La verificación fue cancelada. */
  Cancelled = 'CANCELLED',
  /** La sesión superó su vigencia. */
  Expired = 'EXPIRED',
}
/** Acción de recuperación indicada por el servidor. */
export enum CaptureAction {
  /** El evento no solicita una acción de recuperación. */
  None = 'NONE',
  /** Solicita repetir la captura del frente. */
  Front = 'RECAPTURE_FRONT',
  /** Solicita repetir la captura del reverso. */
  Back = 'RECAPTURE_BACK',
  /** Solicita repetir la captura facial. */
  Face = 'RECAPTURE_FACE',
  /** El flujo debe volver al inicio del intento documental. */
  Restart = 'RESTART',
  /** Indica que el intento requiere revisión antes de continuar. */
  Review = 'REVIEW_REQUIRED',
}
/** Motivo tipado de calidad: aceptada, desenfoque, oscuridad, reflejos o encuadre incompleto. */
export enum QualityCode {
  /** El fotograma cumple los controles de calidad aplicados. */
  Accepted = 'ACCEPTED',
  /** El fotograma presenta desenfoque. */
  Blur = 'IMAGE_BLUR',
  /** El fotograma tiene iluminación insuficiente. */
  Dark = 'IMAGE_DARK',
  /** Los reflejos sobrepasan el límite aceptado. */
  Glare = 'IMAGE_GLARE',
  /** El documento queda fuera del encuadre. */
  Cropped = 'DOCUMENT_CROPPED',
  /** Las líneas de lectura mecánica no están completas. */
  MrzIncomplete = 'MRZ_INCOMPLETE',
}
/** Canal de notificación del SDK: estado, guía, progreso, resultado o error. */
export enum ScannerEventType {
  /** Notifica un cambio de estado del scanner. */
  State = 'scanner.state',
  /** Entrega la evaluación de calidad en vivo. */
  Guidance = 'capture.guidance',
  /** Notifica que la cámara está lista. */
  CameraReady = 'camera.ready',
  /** Notifica detección del documento en la imagen. */
  Detected = 'document.detected',
  /** Resultado de la comprobación de calidad de la captura. */
  Quality = 'capture.quality',
  /** Notifica una recaptura u otra acción necesaria. */
  ActionRequired = 'capture.action_required',
  /** Notifica que el servidor está comprobando la captura. */
  Processing = 'verification.processing',
  /** Notifica el éxito confirmado de la sesión. */
  Completed = 'verification.completed',
  /** Notifica el rechazo confirmado de la sesión. */
  Rejected = 'verification.rejected',
  /** Notifica que el backend abrió un nuevo intento para el documento. */
  DocumentRestarted = 'verification.document_restarted',
  /** Notifica que se subió la imagen del lado actual. */
  Captured = 'capture.uploaded',
  /** Notifica que se generó un QR temporal. */
  QrGenerated = 'pairing.generated',
  /** Notifica un cambio de progreso de la comparación documental. */
  ValidationProgress = 'validation.progress',
  /** Entrega un error operativo al integrador. */
  Error = 'scanner.error',
}
/** Estado vigente de una verificación, con versión y expiración. */
export interface Snapshot {
  /** Identificador opaco de la empresa titular de la sesión. */
  tenantId: string;
  /** Identificador opaco de la verificación. */
  verificationId: string;
  /** Estado confirmado por el servidor para la sesión. */
  status: SessionStatus;
  /** Identificador ordinal del intento de verificación. */
  attemptNumber: number;
  /** Versión del servidor usada para ordenar eventos y cambios concurrentes. */
  version: number;
  /** Fecha y hora de creación en formato ISO 8601. */
  createdAt: string;
  /** Fecha y hora de vencimiento en formato ISO 8601. */
  expiresAt: string;
}
/** Evento del servidor sin datos de identidad ni imágenes. */
export interface Progress {
  /** Código operativo opcional que explica el resultado. */
  reason?: DocumentFailureReason | null;
  /** Secuencia creciente del evento de progreso. */
  sequence: number;
  /** Tipo técnico del evento recibido. */
  eventType: string;
  /** Identificador opaco de la verificación. */
  verificationId: string;
  /** Versión del servidor usada para ordenar eventos y cambios concurrentes. */
  version: number;
  /** Identificador opaco de la captura. */
  captureId: string | null;
  /** Lado o región que corresponde al paso actual. */
  side: CaptureSide | null;
  /** Acción de recuperación asociada al evento. */
  action: CaptureAction;
  /** Identificador ordinal del intento de verificación. */
  attemptNumber: number;
}
/** Fotograma RGBA: bytes tiene width × height × 4 posiciones; dimensiones en píxeles. */
export interface Frame {
  /** Buffer temporal de píxeles RGBA. */
  bytes: Uint8ClampedArray;
  /** Ancho de la imagen en píxeles. */
  width: number;
  /** Alto de la imagen en píxeles. */
  height: number;
}
/** Medidas visuales y esquinas detectadas; no contiene una decisión de identidad. */
export interface Quality {
  /** Nitidez medida por el núcleo de calidad. */
  sharpness: number;
  /** Iluminación medida por el núcleo de calidad. */
  illumination: number;
  /** Proporción de reflejos medida en la imagen. */
  glare: number;
  /** Cuatro esquinas detectadas en el espacio de coordenadas del fotograma. */
  corners: readonly number[];
  /** Esquinas para la vista previa en [0,1]; corners conserva píxeles del fotograma original. */
  normalizedCorners?: readonly number[];
  /** Código estable para identificar la calidad o el error. */
  code: QualityCode;
}
/** Umbrales locales de calidad; nunca desactivan reglas del servidor. */
export interface QualityPolicy {
  /** Umbral mínimo de nitidez de la captura. */
  minimumSharpness: number;
  /** Nitidez del documento rectificado; predeterminado 80. Verde no acredita lectura ni autenticidad. */
  minimumDocumentSharpness?: number;
  /** Umbral mínimo de iluminación de la captura. */
  minimumIllumination: number;
  /** Proporción máxima de reflejos permitida. */
  maximumGlare: number;
}
/** Fotograma preparado junto con el resultado de calidad visual. */
export interface ProcessedFrame {
  /** Imagen procesada en el formato de fotograma del SDK. */
  frame: Frame;
  /** Evaluación de calidad de la captura, si está disponible. */
  quality: Quality;
}
/** Autorización efímera de subida para una captura específica. */
export interface UploadGrant {
  /** Identificador opaco de la captura. */
  captureId: string;
  /** Referencia opaca al objeto autorizado. */
  blobId: string;
  /** URL temporal autorizada para subir la imagen. */
  uploadUrl: string;
  /** Fecha y hora de vencimiento en formato ISO 8601. */
  expiresAt: string;
  /** Cabeceras que acompañan la subida autorizada. */
  headers: Record<string, string>;
  /** Método HTTP autorizado para la subida. */
  method: string;
}
/** Evento del SDK para UI propia; contiene estado y progreso sin datos OCR. */
export interface ScannerEvent {
  /** Tipo de notificación del scanner. */
  type: ScannerEventType;
  /** Estado actual del scanner en el navegador. */
  state: ScannerState;
  /** Lado o región que corresponde al paso actual. */
  side: CaptureSide;
  /** Número de intento asociado al evento. */
  attempt: number;
  /** Indica si la operación admite recuperación. */
  retryable: boolean;
  /** Código estable para identificar la calidad o el error. */
  code?: string;
  /** Código HTTP público original si el fallo procede del backend. */
  serverCode?: ScannerBackendErrorCode;
  /** Metadatos de progreso o vista de progreso según el contrato. */
  progress?: Progress;
  /** Evaluación de calidad de la captura, si está disponible. */
  quality?: Quality;
  /** Fecha y hora de vencimiento en formato ISO 8601. */
  expiresAt?: string;
}
/** Credencial efímera del servidor. No registrar secret ni almacenarlo persistentemente. */
export interface ScannerCredential {
  /** Indica si el servidor ya vinculó el número declarado. */
  documentNumberDeclared?: boolean;
  /** Tipo de documento seleccionado para el intento actual. */
  documentProfile?: DocumentProfile | null;
  /** Identificador opaco de la verificación. */
  verificationId: string;
  /** Credencial temporal para uso en memoria. Evitar registro y persistencia. */
  secret: string;
  /** Fecha y hora de vencimiento en formato ISO 8601. */
  expiresAt: string;
}
/** Tokens visuales; colores #RRGGBB, radio en píxeles y familia tipográfica segura. */
export interface Theme {
  /** Color suave de fondos y ayudas. */
  softColor: string;
  /** Color de los bordes de la interfaz. */
  borderColor: string;
  /** Color principal de errores. */
  errorColor: string;
  /** Color de texto sobre el fondo de error. */
  errorTextColor: string;
  /** Color del fondo de la zona de cámara. */
  cameraColor: string;
  /** Color de guías y texto sobre la cámara. */
  cameraTextColor: string;
  /** Color base de la superposición de captura. */
  overlayColor: string;

  /** Color principal de acciones y acentos. */
  primaryColor: string;
  /** Color del texto de las acciones principales. */
  primaryTextColor: string;
  /** Color de fondo de la experiencia. */
  backgroundColor: string;
  /** Color de las tarjetas y superficies. */
  surfaceColor: string;
  /** Color principal del contenido. */
  textColor: string;
  /** Color de los textos secundarios. */
  mutedColor: string;
  /** Radio de esquina de los marcos, en píxeles. */
  frameRadius: number;
  /** Familias tipográficas configuradas para la interfaz. */
  fontFamily: string;
}
