/** Códigos HTTP públicos del backend reconocidos por el escáner. */
export enum ScannerBackendErrorCode {
  /** La sesión no existe o no está disponible. */
  SessionNotFound = 'SESSION_NOT_FOUND',
  /** La sesión terminó y ya no acepta cambios. */
  SessionTerminal = 'SESSION_TERMINAL',
  /** El plazo para completar la sesión terminó. */
  SessionExpired = 'SESSION_EXPIRED',
  /** La solicitud no coincide con el estado vigente. */
  VersionConflict = 'VERSION_CONFLICT',
  /** La operación ya se registró con datos diferentes. */
  IdempotencyConflict = 'IDEMPOTENCY_CONFLICT',
  /** La referencia ya tiene una verificación activa. */
  ExternalReferenceActive = 'EXTERNAL_REFERENCE_ACTIVE',
  /** La solicitud contiene datos inválidos. */
  InvalidRequest = 'INVALID_REQUEST',
  /** Venció el permiso de subida de esta foto. */
  UploadAuthorizationExpired = 'UPLOAD_AUTHORIZATION_EXPIRED',
  /** Ya hay una foto activa para ese paso. */
  CaptureAlreadyActive = 'CAPTURE_ALREADY_ACTIVE',
  /** Se agotaron los intentos de captura. */
  CaptureLimitReached = 'CAPTURE_LIMIT_REACHED',
  /** La foto se adjuntó antes al intento. */
  CaptureImageReused = 'CAPTURE_IMAGE_REUSED',
  /** La empresa debe declarar el número del documento. */
  DocumentNumberRequired = 'DOCUMENT_NUMBER_REQUIRED',
  /** El cursor de seguimiento no corresponde a la sesión. */
  EventCursorInvalid = 'EVENT_CURSOR_INVALID',
  /** La captura de diagnóstico ya no está disponible. */
  CaptureDiagnosticNotFound = 'CAPTURE_DIAGNOSTIC_NOT_FOUND',
  /** Las credenciales de acceso no son válidas. */
  GrantInvalid = 'GRANT_INVALID',
  /** Venció la credencial de acceso. */
  GrantExpired = 'GRANT_EXPIRED',
  /** El código para continuar en otro dispositivo ya se usó. */
  PairingAlreadyUsed = 'PAIRING_ALREADY_USED',
  /** La sesión no se puede abrir. */
  SessionUnavailable = 'SESSION_UNAVAILABLE',
  /** Uno o más datos de la solicitud no son válidos. */
  ValidationFailed = 'VALIDATION_FAILED',
  /** La API no pudo completar la solicitud. */
  HttpError = 'HTTP_ERROR',
  /** La operación solicitada ya no está disponible en esa ruta. */
  RouteNotFound = 'ROUTE_NOT_FOUND',
  /** La ruta no acepta esa operación. */
  MethodNotAllowed = 'METHOD_NOT_ALLOWED',
  /** Falta la versión necesaria para modificar la sesión. */
  PreconditionRequired = 'PRECONDITION_REQUIRED',
  /** La solicitud requiere una credencial vigente. */
  Unauthenticated = 'UNAUTHENTICATED',
  /** La credencial carece del permiso para esta operación. */
  ScopeRequired = 'SCOPE_REQUIRED',
  /** El identificador técnico de la solicitud no es válido. */
  InvalidCorrelationId = 'INVALID_CORRELATION_ID',
  /** El servicio de datos está temporalmente indisponible. */
  PersistenceUnavailable = 'PERSISTENCE_UNAVAILABLE',
  /** Ocurrió un fallo interno. */
  UnexpectedError = 'UNEXPECTED_ERROR',
  /** El servicio recibió demasiadas solicitudes. */
  RequestLimitReached = 'REQUEST_LIMIT_REACHED',
}

export function parseScannerBackendErrorCode(value: unknown): ScannerBackendErrorCode | undefined {
  return Object.values(ScannerBackendErrorCode).find((code) => code === value);
}
