import type {
  ScannerLocalizationAdapter,
  ScannerLocalizationOptions,
} from '../localization/contracts/scanner-localization.js';
import type { ScannerTexts } from '../configuration/scanner-texts.js';
import type {
  Theme,
  ScannerCredential,
  CaptureSide,
  DocumentProfile,
  Progress,
  SessionStatus,
} from '../contracts/types.js';
import type { ScannerError } from '../contracts/errors.js';
import type { ScannerBuilder } from '../scanner/scanner-builder.js';
import type { ScannerUiOptions } from '../configuration/scanner-ui-options.js';
import type { ScannerUiComponents } from '../ui/contracts/ui-components.js';
import type { ScannerDocumentTypes } from '../configuration/document-types.js';

/** Identificadores estables para navegar por las etapas del onboarding. */
export const LindeIdStep = {
  DocumentNumber: 'documentNumber',
  DocumentFront: 'documentFront',
  DocumentBack: 'documentBack',
  Passport: 'passport',
  Selfie: 'selfie',
  Qr: 'qr',
  Processing: 'processing',
  Completed: 'completed',
  Error: 'error',
} as const;
/** Pasos navegables de la experiencia de onboarding. */
export type LindeIdStep = (typeof LindeIdStep)[keyof typeof LindeIdStep];

/** Modalidades de integración del scanner en la aplicación anfitriona. */
export const LindeIdMode = {
  /** Usa pantallas incluidas y permite al SDK reflejar el paso en la URL. */
  Standalone: 'standalone',
  /** Inserta el UI Kit dentro de una etapa de la aplicación. */
  Embedded: 'embedded',
  /** Delega todos los componentes visuales en la aplicación. */
  Headless: 'headless',
} as const;
/** Modos de integración visual que ofrece la fachada de onboarding. */
export type LindeIdMode = (typeof LindeIdMode)[keyof typeof LindeIdMode];

/** Datos de entrada que el integrador entrega desde su formulario. */
export interface DocumentInput {
  /** Número declarado por el usuario. Se trata como dato transitorio. */
  readonly documentNumber: string;
  /** País emisor como código ISO 3166-1 alfa-2, por ejemplo DO. */
  readonly issuingCountry: string;
}
/** Datos suministrados por la empresa para declarar un documento nacional. */
export type DniInput = DocumentInput;
/** Datos suministrados por la empresa para declarar un pasaporte. */
export type PassportInput = DocumentInput;

/** Identificador y vencimiento de sesión utilizables por el navegador. */
export interface SessionResult {
  /** Identificador opaco de la verificación. */
  readonly verificationId: string;
  /** Fecha y hora de vencimiento en formato ISO 8601. */
  readonly expiresAt: string;
}
/** Resultado de sesión para representar el estado final en la interfaz. */
export interface LindeIdResult extends SessionResult {
  /** Estado confirmado por el servidor para la sesión. */
  readonly status: SessionStatus;
}
/** Callbacks que reciben el avance del onboarding en la aplicación anfitriona. */
export interface LindeIdEvents {
  /** Solicita volver al paso anterior de la empresa desde la entrada de un flujo Embedded. */
  onBackRequested?(): void;
  /** Notifica que el proveedor creó una sesión con credencial temporal. */
  onSessionCreated?(session: SessionResult): void;
  /** Notifica que se recuperó una sesión existente. */
  onSessionResumed?(session: SessionResult): void;
  /** Notifica la expiración del QR generado. */
  onQrGenerated?(qr: { expiresAt: string }): void;
  /** Notifica un cambio de etapa para sincronizar la navegación del host. */
  onStepChanged?(step: LindeIdStep): void;
  /** Notifica qué lado se subió y a qué intento pertenece. */
  onDocumentCaptured?(document: { side: CaptureSide; attempt: number }): void;
  /** Notifica el resultado operativo de la comparación documental. */
  onDocumentValidated?(result: Progress): void;
  /** Notifica el resultado final confirmado por el servidor en el flujo facial. */
  onSelfieValidated?(result: LindeIdResult): void;
  /** Notifica el progreso recibido del servidor. */
  onProgressChanged?(progress: Progress): void;
  /** Notifica el estado final de éxito que devolvió el servidor. */
  onCompleted?(result: LindeIdResult): void;
  /** Entrega un error tipado y traducible por la aplicación. */
  onError?(error: ScannerError): void;
  /** Notifica que el servidor confirmó la cancelación. */
  onCancelled?(): void;
  /** Notifica que la sesión o credencial temporal ya no es válida. */
  onSessionExpired?(): void;
}
/** Configuración de las rutas que reflejan la etapa actual. */
export interface LindeIdRouting {
  /** Activa la opción indicada por este bloque de configuración. */
  readonly enabled?: boolean;
  /** Prefijo estático de los pasos del onboarding. */
  readonly basePath?: string;
  /** Segmentos de ruta personalizados por etapa. */
  readonly routes?: Readonly<Partial<Record<LindeIdStep, string>>>;
}
/** Opciones públicas de composición del SDK de onboarding. */
export interface LindeIdSdkOptions {
  /** Modo de integración visual de la instancia. */
  readonly mode?: LindeIdMode;
  /** Tipos de documento ofrecidos por la integración. */
  readonly documentTypes?: ScannerDocumentTypes;
  /** Opciones de navegación interna para reflejar el estado. */
  readonly routing?: LindeIdRouting;
  /** Opciones para mostrar o delegar partes de la experiencia. */
  readonly features?: {
    /** Controla si el SDK presenta el formulario del número. */
    readonly documentNumberScreen?: {
      /** Activa el formulario interno. Si se desactiva, la aplicación debe proporcionar el documento. */
      readonly enabled?: boolean;
    };
  };
  /** Temas, componentes, iconos y textos de presentación. */
  readonly appearance?: ScannerUiOptions & {
    /** Selección de idioma y diccionarios tipados para toda la experiencia. */
    readonly localization?: ScannerLocalizationOptions;
    /** Proveedor de traducción opcional de la empresa. */
    readonly localizationAdapter?: ScannerLocalizationAdapter;
    /** Reemplazos localizados de los textos incluidos. */
    readonly texts?: Partial<ScannerTexts>;
    /** Colores, tipografía y dimensiones de la interfaz incluida. */
    readonly theme?: Partial<Theme>;
    /** Componentes que reemplazan secciones visuales del UI Kit. */
    readonly components?: ScannerUiComponents;
  };
  /** Callbacks opcionales para integrar el estado del SDK con el host. */
  readonly events?: LindeIdEvents;
  /** Adaptador empresarial para obtener credenciales temporales. */
  readonly sessions: {
    /** Solicita la creación de sesión y recibe la clave de idempotencia. */
    create(
      input: DocumentInput & { profile: DocumentProfile; idempotencyKey: string },
      signal: AbortSignal,
    ): Promise<ScannerCredential>;
    /** Recupera una sesión autorizada mediante una referencia opaca. */
    resume?(reference: string, signal: AbortSignal): Promise<ScannerCredential>;
  };
  /** Permite configurar el Builder antes de crear el scanner. */
  readonly configureScanner?: (builder: ScannerBuilder) => void;
}
