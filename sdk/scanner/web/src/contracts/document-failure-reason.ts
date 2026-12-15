/** Códigos operativos de fallo documental enviados por el backend. */
export enum DocumentFailureReason {
  /** La lectura no obtuvo los datos mínimos del documento. */
  DocumentUnreadable = 'DOCUMENT_UNREADABLE',
  /** La lectura no pudo identificar un solo documento sin ambigüedad. */
  DocumentAmbiguous = 'DOCUMENT_AMBIGUOUS',
  /** No se pudo extraer el número de documento. */
  DocumentNumberUnreadable = 'DOCUMENT_NUMBER_UNREADABLE',
  /** No se pudo extraer la fecha de nacimiento. */
  BirthDateUnreadable = 'BIRTH_DATE_UNREADABLE',
  /** No se pudo extraer la fecha de vencimiento. */
  ExpiryDateUnreadable = 'EXPIRY_DATE_UNREADABLE',
  /** La zona de lectura mecánica quedó incompleta o ilegible. */
  MrzUnreadable = 'MRZ_UNREADABLE',
  /** Falta vincular a la sesión el número declarado. */
  DocumentNumberRequired = 'DOCUMENT_NUMBER_REQUIRED',
  /** El número leído difiere del número declarado. */
  DocumentNumberMismatch = 'DOCUMENT_NUMBER_MISMATCH',
  /** El tipo leído difiere del tipo solicitado. */
  DocumentTypeMismatch = 'DOCUMENT_TYPE_MISMATCH',
  /** La cara leída difiere de la cara esperada. */
  DocumentSideMismatch = 'DOCUMENT_SIDE_MISMATCH',
  /** El intento no tiene una captura vigente del frente. */
  FrontCaptureMissing = 'FRONT_CAPTURE_MISSING',
  /** El frente no aportó datos suficientes para comparar las caras. */
  FrontUnreadable = 'FRONT_UNREADABLE',
  /** Se detectó una captura duplicada en el documento. */
  DuplicateCapture = 'DUPLICATE_CAPTURE',
  /** El frente y el reverso no corresponden entre sí. */
  DocumentPairMismatch = 'DOCUMENT_PAIR_MISMATCH',
  /** La fuente empresarial rechazó la comparación. */
  SourceRejected = 'SOURCE_REJECTED',
  /** El backend no pudo completar la comprobación. */
  ValidationUnavailable = 'VALIDATION_UNAVAILABLE',
  /** La iluminación fue insuficiente para leer la captura. */
  ImageDark = 'IMAGE_DARK',
  /** La nitidez de la captura resultó insuficiente. */
  ImageBlur = 'IMAGE_BLUR',
  /** Los reflejos impidieron una lectura adecuada. */
  ImageGlare = 'IMAGE_GLARE',
  /** Parte del documento quedó fuera de la imagen. */
  DocumentCropped = 'DOCUMENT_CROPPED',
  /** La zona de lectura mecánica no superó un control de dígitos. */
  MrzChecksumMismatch = 'MRZ_CHECKSUM_MISMATCH',
  /** El comparador facial no pudo confirmar la coincidencia con el documento. */
  FaceMismatch = 'FACE_MISMATCH',
}
