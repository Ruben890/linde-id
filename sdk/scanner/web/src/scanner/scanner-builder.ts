import { resolveDocumentTypes, type ScannerDocumentTypes } from '../configuration/document-types.js';
import type { AppReturnOptions, ResolvedAppReturnOptions } from '../navigation/app-return-options.js';
import { resolveAppReturn } from '../navigation/resolve-app-return.js';
import { scannerApiBaseUrl } from '../configuration/environment.js';
import { resolveScannerTexts, type ScannerTexts } from '../configuration/scanner-texts.js';
import { BrowserDeviceDetector, type DeviceDetector } from '../device/device-detector.js';
import type { ScannerCredential } from '../contracts/types.js';
import { BrowserCamera } from '../camera/browser-camera.js';
import type { CameraAdapter } from '../camera/camera-adapter.js';
import { WasmCore } from '../core/wasm-core.js';
import type { CoreAdapter } from '../core/core-adapter.js';
import { DocumentProfile, type QualityPolicy, type Theme } from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import { LindeIdScanner } from './linde-id-scanner.js';
import type { DocumentCaptureValidator } from '../classification/document-capture-validator.js';
import { resolveLocalization } from '../localization/resolve-localization.js';
import type {
  ScannerLocalizationOptions,
  ScannerLocalizationAdapter,
} from '../localization/contracts/scanner-localization.js';
import { resolveScannerUi, type ScannerUiOptions } from '../configuration/scanner-ui-options.js';
import { validDocumentNumber } from '../configuration/document-number.js';
import {
  defaultPassportPhotoMaxMegabytes,
  validatePassportPhotoMaxMegabytes,
} from '../configuration/passport-photo.js';

/** Construye un Scanner Web tipado, utilizable también desde JavaScript ES Modules. */
export class ScannerBuilder {
  private automaticCaptureEnabled = true;
  private captureDelayMs: number | undefined;
  private photoMaxMegabytes = defaultPassportPhotoMaxMegabytes;
  private manualRetryEnabled = false;

  /** Configura el tamaño máximo del archivo original en MB decimales enteros. Predeterminado: 12 MB. */
  passportPhotoMaxMegabytes(value: number): this {
    this.photoMaxMegabytes = validatePassportPhotoMaxMegabytes(value);
    return this;
  }

  /** Permite repetir una captura manualmente después de un rechazo o desde la vista previa. */
  manualCaptureRetry(value = true): this {
    this.manualRetryEnabled = value;
    return this;
  }

  private backTd1LinesRequired = false;

  /** Desactiva el disparo automático y conserva el monitor de guía. */
  automaticCapture(value = true): this {
    if (typeof value !== 'boolean') throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    this.automaticCaptureEnabled = value;
    return this;
  }

  /** Tiempo continuo de calidad y encuadre estables para la captura automática, en milisegundos. */
  automaticCaptureDelayMs(value: number): this {
    if (!Number.isInteger(value) || value < 250 || value > 10000) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    this.captureDelayMs = value;
    return this;
  }

  /** Activa la comprobación visual de tres líneas MRZ para los reversos ID-1 del flujo. */
  requireBackTd1Lines(value = true): this {
    this.backTd1LinesRequired = value;
    return this;
  }

  private declaredNumber: string | undefined;
  private numberConfirmed = false;

  /** Declara el número introducido; nunca obtiene el número esperado desde OCR.
   * @param value Número válido que se comparará en el servidor.
   * @returns Este Builder para encadenar configuración.
   */
  documentNumber(value: string): this {
    if (!validDocumentNumber(value)) throw new ScannerError(ScannerErrorCode.DocumentNumberRequired);
    this.declaredNumber = value;
    return this;
  }

  private captureValidator: DocumentCaptureValidator | undefined;

  /** Añade una comprobación local de cara/diseño sin sustituir la validación del servidor.
   * @param value Adaptador de clasificación de captura.
   * @returns Este Builder para encadenar configuración.
   */
  documentCaptureValidator(value: DocumentCaptureValidator): this {
    this.captureValidator = value;
    return this;
  }

  private returnOptions: ResolvedAppReturnOptions | undefined;

  /** Configura el retorno opcional a la app al finalizar; el navegador puede impedir navegación automática.
   * @param value URL segura y opciones de botón/retorno.
   * @returns Este Builder para encadenar configuración.
   */
  appReturn(value: AppReturnOptions): this {
    this.returnOptions = resolveAppReturn(value);
    return this;
  }

  private messages: Partial<ScannerTexts> = {};
  private localizationOptions: ScannerLocalizationOptions = {};
  private localizationProvider: ScannerLocalizationAdapter | undefined;
  private defaultUi = true;
  private presentation: Readonly<ScannerUiOptions> = {};

  /** Configura idiomas, idioma predeterminado y detección del dispositivo.
   * @param value Recursos tipados y preferencias de idioma.
   * @returns Este Builder para encadenar configuración.
   */
  localization(value: ScannerLocalizationOptions): this {
    this.localizationOptions = value;
    return this;
  }

  /** Sustituye el proveedor de traducciones conservando las claves del SDK.
   * @param value Adaptador que devuelve ScannerTexts.
   * @returns Este Builder para encadenar configuración.
   */
  localizationAdapter(value: ScannerLocalizationAdapter): this {
    this.localizationProvider = value;
    return this;
  }

  /** Activa la UI incluida; false permite una UI propia sobre los mismos servicios.
   * @param value true por defecto.
   * @returns Este Builder para encadenar configuración.
   */
  useDefaultUi(value: boolean): this {
    if (typeof value !== 'boolean') throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    this.defaultUi = value;
    return this;
  }

  /** Reemplaza el icono de cabecera con ui.logoUrl y configura la presentación sin cambiar las validaciones.
   * @param value Opciones visuales validadas.
   * @returns Este Builder para encadenar configuración.
   */
  ui(value: ScannerUiOptions): this {
    this.presentation = resolveScannerUi(value);
    return this;
  }

  /** Reemplaza textos mediante claves tipadas; el contenido se muestra como texto escapado.
   * @param value Parte de ScannerTexts que desea sustituir.
   * @returns Este Builder para encadenar configuración.
   */
  texts(value: Partial<ScannerTexts>): this {
    resolveScannerTexts(value);
    this.messages = { ...value };
    return this;
  }

  private device: DeviceDetector = new BrowserDeviceDetector();
  private deviceDiagnosticsEnabled = false;
  private pairing:
    | ((profile: DocumentProfile, validityMinutes: number) => Promise<ScannerCredential>)
    | undefined;
  private pairingMinutes = 15;
  private mobile: string | undefined;
  private base = scannerApiBaseUrl;
  private id = '';
  private token = '';
  private cameraAdapter: CameraAdapter | undefined;
  private coreAdapter: CoreAdapter | undefined;
  private selectionConfirmed = false;
  private profile = DocumentProfile.NationalId;
  private enabledDocuments = resolveDocumentTypes();
  private explicitProfile = false;

  /** Adjunta señales de diagnóstico del dispositivo a la autorización de captura. */
  deviceDiagnostics(enabled: boolean): this {
    this.deviceDiagnosticsEnabled = enabled;
    return this;
  }

  /** Configura los documentos disponibles; al menos uno debe estar activo.
   * @param options Cédula: true y pasaporte: false por defecto.
   * @returns Este Builder para encadenar configuración.
   */
  documentTypes(options: ScannerDocumentTypes): this {
    this.enabledDocuments = resolveDocumentTypes(options);
    return this;
  }

  private quality: QualityPolicy = { minimumSharpness: 30, minimumIllumination: 35, maximumGlare: 0.2 };
  private tokens: Theme = {
    softColor: '#e7f5ef',
    borderColor: '#e5e7eb',
    errorColor: '#b42318',
    errorTextColor: '#ffffff',
    cameraColor: '#17201e',
    cameraTextColor: '#ffffff',
    overlayColor: '#000000',

    primaryColor: '#128467',
    primaryTextColor: '#ffffff',
    backgroundColor: '#f7faf9',
    surfaceColor: '#ffffff',
    textColor: '#172b27',
    mutedColor: '#586b65',
    frameRadius: 20,
    fontFamily: 'system-ui, sans-serif',
  };

  /** Sustituye la detección del dispositivo; orienta UX y no acredita hardware.
   * @param value Adaptador de detección móvil/PC.
   * @returns Este Builder para encadenar configuración.
   */
  deviceDetector(value: DeviceDetector): this {
    this.device = value;
    return this;
  }

  /** Conecta la emisión de QR al backend de la empresa.
   * @param mobileUrl URL HTTPS de la captura móvil.
   * @param provider Función que recibe perfil y minutos y devuelve una credencial temporal.
   * @returns Este Builder.
   */
  pairingProvider(
    mobileUrl: string,
    provider: (profile: DocumentProfile, validityMinutes: number) => Promise<ScannerCredential>,
  ): this {
    this.mobile = mobileUrl;
    this.pairing = provider;
    return this;
  }

  /** Configura duración solicitada del QR, limitada por la sesión y el servidor.
   * @param value Minutos enteros entre 1 y 30; predeterminado 15.
   * @returns Este Builder para encadenar configuración.
   */
  pairingValidityMinutes(value: number): this {
    if (!Number.isInteger(value) || value < 1 || value > 30) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    this.pairingMinutes = value;
    return this;
  }

  /** Configura la URL de la API de la empresa, incluido su prefijo de versión.
   * @param value URL HTTPS sin credenciales, query ni fragmento; HTTP solo loopback.
   * @returns Este Builder para encadenar configuración.
   */
  apiBaseUrl(value: string): this {
    this.base = value.replace(/\/$/, '');
    return this;
  }

  /** Asocia la sesión creada por el backend de la empresa.
   * @param value UUID de verificación.
   * @returns Este Builder para encadenar configuración.
   */
  verificationId(value: string): this {
    this.id = value;
    return this;
  }

  /** Usa una credencial Scanner temporal; nunca una API key empresarial.
   * @param value Token hexadecimal de 64 caracteres, conservado en memoria.
   * @returns Este Builder para encadenar configuración.
   */
  sessionToken(value: string): this {
    this.token = value;
    return this;
  }

  /** Crea el adaptador de cámara del navegador.
   * @param value Elemento HTMLVideoElement donde mostrar el flujo.
   * @returns Este Builder para encadenar configuración.
   */
  video(value: HTMLVideoElement): this {
    this.cameraAdapter = new BrowserCamera(value);
    return this;
  }

  /** Inyecta una cámara propia conservando el contrato de fotogramas RGBA.
   * @param value CameraAdapter con captura y liberación de recursos.
   * @returns Este Builder para encadenar configuración.
   */
  camera(value: CameraAdapter): this {
    this.cameraAdapter = value;
    return this;
  }

  /** Sustituye el adaptador visual manteniendo los tipos del core.
   * @param value CoreAdapter; el predeterminado usa Rust/WASM en un Worker.
   * @returns Este Builder para encadenar configuración.
   */
  core(value: CoreAdapter): this {
    this.coreAdapter = value;
    return this;
  }

  /** Restaura sesión y selección devuelta por el servidor, incluido el flujo QR.
   * @param value Credencial temporal recibida desde la API.
   * @returns Este Builder para encadenar configuración.
   */
  sessionCredential(value: ScannerCredential): this {
    this.numberConfirmed = value.documentNumberDeclared === true;
    this.id = value.verificationId;
    this.token = value.secret;
    if (value.documentProfile != null) {
      this.profile = value.documentProfile;
      this.selectionConfirmed = true;
    }
    return this;
  }

  /** Elige el documento inicial entre los habilitados por documentTypes.
   * @param profile NationalId o Passport; no activa tipos deshabilitados.
   * @returns Este Builder para encadenar configuración.
   */
  documents(profile: DocumentProfile): this {
    this.profile = profile;
    this.explicitProfile = true;
    return this;
  }

  /** Configura umbrales visuales locales; no modifica validaciones del servidor.
   * @param policy Nitidez, iluminación y límite de reflejos.
   * @returns Este Builder para encadenar configuración.
   */
  qualityPolicy(policy: QualityPolicy): this {
    this.quality = { ...policy };
    return this;
  }

  /** Personaliza colores, radio y tipografía de la UI incluida.
   * @param theme Valores parciales de Theme, con colores hexadecimales.
   * @returns Este Builder para encadenar configuración.
   */
  theme(theme: Partial<Theme>): this {
    this.tokens = { ...this.tokens, ...theme };
    return this;
  }

  /** Valida toda la configuración y crea el Scanner; rechaza tipos deshabilitados.
   * @returns LindeIdScanner listo para conectar a una UI y empezar la sesión.
   * @throws ScannerError si falta configuración o algún valor es inválido.
   */
  build(): LindeIdScanner {
    if (!this.explicitProfile && !this.selectionConfirmed) this.profile = this.enabledDocuments[0]!;
    if (!this.enabledDocuments.includes(this.profile)) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    let url: URL;
    try {
      url = new URL(this.base);
    } catch {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    if (
      (url.protocol !== 'https:' &&
        !(url.protocol === 'http:' && ['127.0.0.1', 'localhost'].includes(url.hostname))) ||
      url.username ||
      url.password ||
      url.search ||
      url.hash ||
      !/^[0-9a-f-]{36}$/i.test(this.id) ||
      !/^[A-Fa-f0-9]{64}$/.test(this.token) ||
      !this.cameraAdapter ||
      !Object.values(DocumentProfile).includes(this.profile) ||
      !Object.values(this.quality).every(Number.isFinite) ||
      this.quality.minimumSharpness < 0 ||
      (this.quality.minimumDocumentSharpness !== undefined && this.quality.minimumDocumentSharpness < 0) ||
      this.quality.minimumIllumination < 0 ||
      this.quality.minimumIllumination > 255 ||
      this.quality.maximumGlare < 0 ||
      this.quality.maximumGlare > 1 ||
      ![
        this.tokens.softColor,
        this.tokens.borderColor,
        this.tokens.errorColor,
        this.tokens.errorTextColor,
        this.tokens.cameraColor,
        this.tokens.cameraTextColor,
        this.tokens.overlayColor,
        this.tokens.primaryColor,
        this.tokens.primaryTextColor,
        this.tokens.backgroundColor,
        this.tokens.surfaceColor,
        this.tokens.textColor,
        this.tokens.mutedColor,
      ].every((color) => /^#[0-9a-f]{6}$/i.test(color)) ||
      !/^[a-zA-Z0-9 ,'-]{1,120}$/.test(this.tokens.fontFamily) ||
      !Number.isFinite(this.tokens.frameRadius) ||
      this.tokens.frameRadius < 0 ||
      this.tokens.frameRadius > 64
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    const scanner = new LindeIdScanner({
      automaticCapture: this.automaticCaptureEnabled,
      passportPhotoMaxMegabytes: this.photoMaxMegabytes,
      ...(this.captureDelayMs === undefined ? {} : { automaticCaptureDelayMs: this.captureDelayMs }),
      requireBackTd1Lines: this.backTd1LinesRequired,
      manualCaptureRetry: this.manualRetryEnabled,
      ...(this.declaredNumber === undefined ? {} : { documentNumber: this.declaredNumber }),
      documentNumberDeclared: this.numberConfirmed,
      ...(this.captureValidator ? { documentCaptureValidator: this.captureValidator } : {}),
      ...(this.returnOptions ? { appReturn: this.returnOptions } : {}),
      pairingValidityMinutes: this.pairingMinutes,
      documentSelectionConfirmed: this.selectionConfirmed,
      deviceDetector: this.device,
      deviceDiagnostics: this.deviceDiagnosticsEnabled,
      ...(this.pairing ? { pairingProvider: this.pairing } : {}),
      ...(this.mobile ? { mobileUrl: this.mobile } : {}),
      apiBaseUrl: this.base,
      verificationId: this.id,
      sessionToken: this.token,
      camera: this.cameraAdapter,
      core: this.coreAdapter ?? new WasmCore(),
      profile: this.profile,
      enabledDocuments: this.enabledDocuments,
      quality: { ...this.quality },
      theme: { ...this.tokens },
      texts: resolveScannerTexts({
        ...resolveLocalization(this.localizationOptions, this.localizationProvider),
        ...this.messages,
      }),
      useDefaultUi: this.defaultUi,
      ui: this.presentation,
    });
    this.declaredNumber = undefined;
    return scanner;
  }
}
