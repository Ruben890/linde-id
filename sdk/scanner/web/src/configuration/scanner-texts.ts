import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

/** Diccionario base en español que se puede personalizar con el builder. */
export const defaultScannerTexts = Object.freeze({
  language: 'es',
  regionLabel: 'Verificación de identidad',
  brand: 'Verificación segura',
  badge: 'Web',
  welcomeEyebrow: 'Verificación de identidad',
  welcomeTitle: 'Tu identidad, en buenas manos.',
  welcomeDescription: 'Verifica quién eres con una captura clara de tu documento.',
  prepareDocument: 'Ten tu documento original a mano',
  prepareLight: 'Busca un lugar con buena iluminación',
  prepareMobile: 'Continúa desde la cámara de tu móvil',
  begin: 'Comenzar verificación',
  permissionHint: 'Tu cámara se activa solo cuando das permiso.',
  documentStep: 'Paso 1 · Documento',
  documentTitle: '¿Qué documento vas a usar?',
  documentDescription: 'Selecciona el documento que tienes contigo.',
  issuingCountryLabel: 'País emisor (código de dos letras)',
  onboardingInputError: 'No pudimos continuar. Comprueba los datos y vuelve a intentarlo.',
  documentNumberStep: 'Tu documento',
  documentNumberTitle: 'Escribe el número de tu documento',
  documentNumberDescription: 'Lo compararemos con el documento que vas a fotografiar.',
  nationalIdNumberLabel: 'Número de DNI',
  passportNumberLabel: 'Número de pasaporte',
  documentNumberHint: 'Escribe solo los números, incluidos los ceros iniciales.',
  passportNumberHint: 'Las letras del pasaporte se leerán en la foto.',
  documentNumberError: 'Escribe entre 2 y 32 dígitos, sin letras.',
  nationalId: 'DNI o cédula',
  nationalIdDescription: 'Anverso y reverso',
  passport: 'Pasaporte',
  passportDescription: 'Página de datos personales',
  originalHint: 'Usa el documento físico original. Evita fotocopias, pantallas y fundas.',
  continue: 'Continuar',
  back: 'Volver',
  /** Botón para regresar al paso anterior del onboarding empresarial. */
  onboardingBack: 'Volver al paso anterior',
  guideStep: 'Paso 2 · Prepárate',
  guideTitle: 'Una buena foto hace la diferencia.',
  guideNationalId:
    'Apoya la cédula o DNI en una superficie y fotografía cada lado desde arriba, con buena luz.',
  guidePassport:
    'Abre el pasaporte por la página de la foto. Captura solo esa página, incluida la zona de lectura de la parte inferior.',
  /** Indica cómo alinear la página de datos antes de la captura automática. */
  passportAutomaticHint:
    'Abre el pasaporte y apunta a la página de la foto. La captura será automática cuando se vea completa y nítida.',
  /** Pide mostrar completa la página de la foto. */
  passportFrameHint: 'Muestra completa la página de la foto y evita tapar sus esquinas.',
  /** Pide corregir una página de datos cortada u obstruida. */
  passportCropped: 'Mueve el móvil hasta que se vean las cuatro esquinas de la página de la foto.',
  /** Abre la cámara nativa para obtener un archivo de imagen del pasaporte. */
  passportTakePhoto: 'Tomar foto',
  /** Abre el selector de archivos de imagen del pasaporte. */
  passportUploadPhoto: 'Subir archivo',
  /** Indica qué debe incluir la foto y qué formatos admite el selector. */
  passportPhotoHint:
    'Fotografía desde arriba la página donde aparece tu retrato. Incluye las cuatro esquinas y las dos líneas de abajo completas, con buena luz, sin reflejos ni dedos encima. Sube la foto en JPG o PNG.',
  /** Explica cómo reemplazar un archivo que no se pudo abrir o excede los límites. */
  passportPhotoInvalid: 'Elige una foto JPG o PNG válida que respete el tamaño máximo.',
  /** Límite del archivo original; {size} se sustituye por la cantidad de MB configurada. */
  passportPhotoSizeLimit: 'Tamaño máximo: {size} MB.',
  passportPageLabel: 'Una foto · Página de datos',
  passportReviewHint:
    'Comprueba que se vea únicamente la página de datos y que las dos líneas de abajo estén completas y nítidas.',
  guideHint:
    'Todo debe verse con claridad. Incluye las cuatro esquinas. Evita reflejos y no tapes los datos.',
  continueDevice: 'Continuar con mi dispositivo',
  changeDocument: 'Cambiar documento',
  handoffStep: 'Continúa en tu móvil',
  handoffTitle: 'Escanea el QR y sigue desde allí.',
  handoffDescription:
    'Abre la cámara de tu móvil y apunta al código. Puedes dejar esta pantalla abierta para ver el progreso.',
  qrLabel: 'Código QR temporal para continuar en móvil',
  qrHint: 'El código es temporal y solo se puede usar una vez.',
  qrValidUntil: 'Válido hasta',
  validationReceived: 'Imagen recibida',
  validationCompanyPending: 'Comprobando tu documento',
  /** Confirma la comprobación del frente mientras el resto del flujo sigue en curso. */
  validationFrontMatched: 'Frente del documento comprobado',
  /** Confirma la comprobación del reverso mientras el resto del flujo sigue en curso. */
  validationBackMatched: 'Reverso del documento comprobado',
  validationCompanyMatched: 'Comprobación documental finalizada',
  documentUnreadable:
    'No pudimos leer los datos del documento. Inicia una nueva verificación con una foto completa y nítida.',
  documentAmbiguous:
    'No pudimos distinguir un único documento o lado. Fotografía solo una cara por imagen e inicia de nuevo.',
  documentNumberUnreadable:
    'No pudimos leer el número del documento. Inicia de nuevo y comprueba que esa zona esté completa y enfocada.',
  birthDateUnreadable:
    'No pudimos leer la fecha de nacimiento. Inicia de nuevo con una foto donde esa fecha esté visible y enfocada.',
  expiryDateUnreadable:
    'No pudimos leer la fecha de vencimiento. Inicia de nuevo con una foto donde esa fecha esté visible y enfocada.',
  /** Pide repetir la captura con la parte inferior del documento visible. */
  mrzUnreadable:
    'No pudimos leer la parte inferior del documento. Al volver a tomar la foto, incluye esa zona completa.',
  mrzChecksumMismatch:
    'No pudimos comprobar esa foto. Inicia de nuevo y asegúrate de que el documento se vea completo y nítido.',
  documentNumberMissing:
    'Falta el número declarado. Inicia una nueva verificación e introduce el número de tu documento.',
  documentNumberMismatch:
    'No pudimos comprobar el documento. Inicia de nuevo y revisa los datos que ingresaste.',
  documentTypeMismatch:
    'El tipo de documento no coincide con el seleccionado. Inicia de nuevo y selecciona el tipo correcto.',
  documentSideMismatch:
    'La imagen corresponde a otra cara del documento. Inicia de nuevo y fotografía el lado que se indique en cada paso.',
  frontCaptureMissing:
    'No hay un frente vigente para comparar. Inicia de nuevo y completa primero la captura del frente.',
  frontUnreadable: 'No pudimos leer los datos del frente. Toma otra foto del frente completo y enfocado.',
  duplicateCapture:
    'Se recibió la misma imagen para ambas caras. Inicia de nuevo y toma una foto distinta del frente y del reverso.',
  documentPairMismatch:
    'No pudimos comprobar las fotos. Inicia de nuevo y usa el mismo documento en ambas tomas.',
  sourceRejected:
    'No pudimos confirmar los datos del documento. Comprueba que usaste el documento correcto; si se repite, contacta con soporte.',
  validationCompanyRejected: 'No pudimos validar tu documento',
  validationCompanyUnavailable: 'No pudimos completar la comprobación',
  validationUnavailableHint:
    'No pudimos terminar en este momento. Vuelve a iniciar la verificación para intentarlo de nuevo.',
  validationWaiting: 'Está tardando más de lo esperado. No hemos recibido una nueva actualización.',
  validationHistory: 'Progreso de tu documento',
  validationFront: 'Frente',
  validationBack: 'Reverso',
  validationInvalidDocument: 'Documento inválido',
  validationStoppedTitle: 'La comprobación se ha detenido',
  validationMatchedTitle: 'Comprobación documental finalizada',
  validationNext: 'Preparar prueba de vida',
  livenessDocumentVerified: 'Documento confirmado',
  livenessTitle: 'Prepárate para la prueba de vida',
  livenessDescription:
    'Usaremos la cámara para comprobar que estás presente y comparar tu rostro con la foto del documento.',
  livenessLight: 'Busca luz uniforme, de frente',
  livenessFace: 'Mantén el rostro visible y sin cubrir',
  livenessPosition: 'Mira de frente y mantén el móvil estable',
  livenessCameraLabel: 'Cámara de prueba de vida',
  livenessMoveCloser: 'Acércate un poco a la cámara.',
  livenessMoveBack: 'Aléjate un poco de la cámara.',
  livenessHoldStill: 'Mira de frente y mantén el rostro quieto.',
  livenessFaceMismatch:
    'No pudimos confirmar que tu rostro coincida con la foto del documento. Usa buena luz y mantén el rostro descubierto al repetir la verificación.',
  livenessPending: 'La cámara sigue apagada. Tu verificación queda pendiente de la prueba de vida.',
  livenessDisabled: 'Prueba de vida no disponible',
  livenessBack: 'Volver al resultado del documento',
  qrEmpty: 'Genera un código para continuar.',
  generateQr: 'Generar nuevo QR',
  cancel: 'Cancelar verificación',
  captureStep: 'Paso 2 · Captura',
  /** Pide centrar el rostro dentro del óvalo durante la prueba de vida. */
  faceGuide: 'Coloca tu rostro dentro del óvalo',
  /** Pide encuadrar la cédula completa con sus cuatro esquinas visibles. */
  documentGuide:
    'Deja un poco de espacio alrededor del documento. No hace falta encajarlo exactamente en las esquinas.',
  /** Indica que el encuadre permite pulsar el botón de captura manual. */
  readyToCapture: 'Buen encuadre. Ya puedes tomar la foto.',
  /** Indica cómo enfocar el documento y cuándo pulsar el botón. */
  manualCaptureHint: 'Centra el documento y pulsa el botón cuando esté enfocado.',
  /** Pide mantener el móvil quieto mientras espera la captura automática. */
  holdStill: 'Buen encuadre. Mantén el móvil quieto.',
  /** Explica que la foto se tomará sola al mantener un buen encuadre. */
  automaticHint:
    'Puedes apoyar el documento y tomar la foto desde arriba. Mantén las cuatro esquinas visibles; la foto se tomará automáticamente cuando el encuadre esté verde y estable.',
  validatingTitle: 'Estamos validando tu documento',
  validatingNationalId: 'Estamos validando tu DNI o cédula',
  validatingPassport: 'Estamos validando tu pasaporte',
  validatingHint: 'Mantén esta pantalla abierta. Te avisaremos cuando termine.',
  successTitle: 'Todo salió bien',
  successDescription: 'Tu documento se ha validado correctamente.',
  rejectedTitle: 'No pudimos validar el documento',
  rejectedDescription: 'Vuelve a la aplicación de la empresa para conocer el siguiente paso.',
  takePhoto: 'Tomar foto',
  retryDocument: 'Volver a intentar',
  /** Título de la pantalla que reúne todos los fallos que detienen la verificación. */
  verificationErrorTitle: 'No pudimos completar la verificación',
  /** Explica que la empresa debe iniciar otra sesión cuando la anterior no se puede reabrir. */
  newVerificationRequiredHint: 'Esta sesión ya terminó. Solicita una nueva verificación a la empresa.',
  /** Identifica un intento que se puede repetir dentro de la misma sesión. */
  retryDocumentStep: 'Vuelve a fotografiar tu documento',
  retryDocumentHint: 'Puedes volver a fotografiar tu documento desde el frente.',
  retryCapture: 'Volver a intentarlo',
  preparingPhoto: 'Preparando foto…',
  preparingPhotoLabel: 'Preparando la foto',
  /** Indica que el SDK está preparando la foto capturada. */
  preparingPhotoHint: 'Estamos preparando la imagen.',
  reviewStep: 'Paso 3 · Revisa',
  reviewTitle: '¿Se ve todo con claridad?',
  reviewDescription: 'Comprueba que la imagen esté completa y los datos sean legibles.',
  photoPendingTitle: 'Un momento con esta foto',
  photoPendingDescription: 'Comprobamos que se haya recibido correctamente antes de continuar.',
  pendingPhotoAlt: 'Foto enviada para comprobar su calidad',
  checkingPhoto: 'Comprobando la foto…',
  previewAlt: 'Vista previa de tu captura, todavía sin enviar',
  previewReady: 'Imagen lista para revisar',
  confirmPhoto: 'Usar esta foto',
  retake: 'Volver a intentar',
  closedStep: 'Sesión finalizada',
  closedTitle: 'Vuelve a la aplicación para continuar.',
  closedDescription:
    'La sesión de captura se ha cerrado. La empresa te mostrará el resultado cuando esté disponible.',
  faceTitle: 'Ahora, una foto de tu rostro',
  passportTitle: 'Captura la página de datos',
  backTitle: 'Dale la vuelta al documento',
  frontTitle: 'Captura el frente del documento',
  notConnected: 'Esta vista todavía no está conectada a una sesión. La empresa debe iniciar la verificación.',
  /** Indica que faltan las indicaciones obligatorias de captura. */
  cameraHelpRequired: 'La cámara no puede continuar porque faltan las indicaciones de captura.',
  /** Pide conceder permiso de cámara en el navegador. */
  cameraDenied: 'Permite el acceso a la cámara en tu navegador para continuar.',
  /** Indica que no se encontró una cámara disponible y cómo recuperar el acceso. */
  cameraUnavailable: 'No encontramos una cámara disponible. Cierra otras aplicaciones e inténtalo otra vez.',
  accessExpired: 'El acceso ha vencido. Solicita continuar desde la aplicación de la empresa.',
  mobileRequired: 'Continúa en tu móvil escaneando el QR. Este dispositivo no puede capturar.',
  invalidConfiguration: 'La empresa todavía no ha conectado este paso de verificación.',
  imageReused: 'Esta imagen ya se usó para el otro lado. Dale la vuelta al documento y toma una foto nueva.',
  documentWrongSide: 'Esa foto corresponde al otro lado. Dale la vuelta al documento y vuelve a tomarla.',
  documentUnrecognized:
    'No pudimos reconocer la cédula con claridad. Acércala, evita reflejos y vuelve a intentarlo.',
  /** Indica que el estado de la sesión cambió durante la operación. */
  sessionChangedError: 'La verificación cambió. Vuelve a intentarlo.',
  /** Pide repetir la captura después de que venza su permiso de subida. */
  uploadExpiredHint: 'La foto tardó demasiado en enviarse. Tómala otra vez.',
  /** Indica que la sesión llegó al máximo de intentos. */
  captureLimitHint: 'Se agotaron los intentos de captura para esta verificación.',
  /** Pide esperar antes de repetir una operación limitada por el servidor. */
  requestLimitHint: 'Hay demasiadas solicitudes. Espera un momento y vuelve a intentarlo.',
  networkError: 'No pudimos continuar. Comprueba la conexión y vuelve a intentarlo.',
  /** Indica que procesar la foto tomó demasiado tiempo y pide repetirla. */
  captureTimeout:
    'La foto tardó demasiado en procesarse. Vuelve a tomarla; si se repite, reinicia la cámara.',
  /** Indica que no se pudo preparar la foto y cómo reintentar. */
  captureUnavailable: 'No pudimos preparar la foto. Vuelve a tomarla; si se repite, reinicia la cámara.',
  qualityAccepted: 'La foto está lista para revisar.',
  /** Pide volver a enfocar y mantener el móvil estable. */
  qualityBlur: 'La foto está borrosa. Enfoca el documento, mantén el móvil estable y vuelve a tomarla.',
  /** Pide buscar más luz y evitar sombras. */
  qualityDark: 'La foto está demasiado oscura. Busca más luz, evita sombras y vuelve a tomarla.',
  /** Pide mostrar todo el reverso, incluida la franja inferior. */
  qualityMrzIncomplete: 'Muestra todo el reverso, incluida la parte de abajo, y mantén el documento quieto.',
  /** Indica cómo mantener visibles las dos líneas inferiores de la página de datos. */
  passportMrzIncomplete: 'Muestra completas las dos líneas de abajo del pasaporte y mantén el móvil quieto.',
  /** Pide inclinar un poco el documento para quitar reflejos. */
  qualityGlare: 'Hay reflejos sobre el documento. Cambia ligeramente el ángulo y vuelve a tomar la foto.',
  /** Pide incluir las cuatro esquinas y dejar un margen. */
  qualityCropped:
    'Muestra las cuatro esquinas y deja un pequeño margen. Acércate si el documento se ve muy pequeño.',
  uploading: 'Subiendo la captura…',
  processing: 'Captura enviada. El servidor está comprobando la imagen.',
});

/** Claves de texto del scanner que se pueden traducir o personalizar. */
export type ScannerTexts = { readonly [Key in keyof typeof defaultScannerTexts]: string };

export function resolveScannerTexts(overrides: Partial<ScannerTexts> = {}): ScannerTexts {
  for (const [key, value] of Object.entries(overrides)) {
    if (
      !Object.hasOwn(defaultScannerTexts, key) ||
      typeof value !== 'string' ||
      value.trim().length === 0 ||
      value.length > 2000
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
  }
  try {
    Intl.getCanonicalLocales(overrides.language ?? defaultScannerTexts.language);
  } catch {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  return Object.freeze({ ...defaultScannerTexts, ...overrides });
}
