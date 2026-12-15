import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

/** Identificadores para sustituir iconos y elementos visuales del UI Kit. */
export const ScannerIcon = {
  DocumentFront: 'documentFront',
  DocumentBack: 'documentBack',
  Passport: 'passport',
  Selfie: 'selfie',
  Qr: 'qr',
  Success: 'success',
  Error: 'error',
  Loading: 'loading',
  CaptureFrame: 'captureFrame',
  Quality: 'quality',
  Instructions: 'instructions',
} as const;
/** Nombres de las ranuras visuales que admite el SDK. */
export type ScannerIcon = (typeof ScannerIcon)[keyof typeof ScannerIcon];
/** Configuración de fábricas de iconos por ranura visual. */
export type ScannerIcons = Readonly<Partial<Record<ScannerIcon, (document: Document) => Element>>>;

/** Formatos visuales del contenedor del escáner. */
export enum ScannerUiLayout {
  /** Tarjeta completa para una página dedicada al escáner. */
  Card = 'card',
  /** Contenido adaptable al ancho del paso de onboarding que lo contiene. */
  Embedded = 'embedded',
}

/** Presentación opcional de la UI incluida; no modifica el motor ni la validación. */
export interface ScannerUiOptions {
  /** Formato del contenedor. La fachada Embedded utiliza el formato embebido por defecto. */
  readonly layout?: ScannerUiLayout;
  /** Fábricas de elementos de la aplicación para sustituir los iconos incluidos. */
  readonly icons?: ScannerIcons;
  /** Muestra la iconografía de documentos en las pantallas correspondientes. */
  readonly showDocumentIcons?: boolean;
  /** Muestra cabecera, icono y nombre de empresa. Predeterminado: true. */
  readonly showHeader?: boolean;
  /** Muestra la foto manual y habilita previewUrl. Predeterminado: true. */
  readonly showPhotoPreview?: boolean;
  /** Muestra el código técnico encima de la explicación. Predeterminado: true. */
  readonly showErrorCode?: boolean;
  /** Muestra el progreso del flujo. Predeterminado: true. */
  readonly showProgress?: boolean;
  /** Reemplaza el escudo de la cabecera por el icono o logo de la empresa.
   * Acepta URL HTTPS o ruta del mismo origen; HTTP solo loopback de desarrollo.
   * Sin este valor se conserva el escudo incluido. No admite HTML, SVG en texto ni data URLs.
   */
  readonly logoUrl?: string;
  /** Archivo local PNG, SVG o JPEG para la cabecera. Se muestra como imagen.
   * Usa esta opción o logoUrl y entrega un File, por ejemplo desde un selector de archivos.
   */
  readonly logoFile?: File;
}

export function resolveScannerUi(value: ScannerUiOptions): Readonly<ScannerUiOptions> {
  if (
    (value.layout !== undefined && !Object.values(ScannerUiLayout).includes(value.layout)) ||
    (value.showPhotoPreview !== undefined && typeof value.showPhotoPreview !== 'boolean') ||
    (value.showErrorCode !== undefined && typeof value.showErrorCode !== 'boolean') ||
    (value.showHeader !== undefined && typeof value.showHeader !== 'boolean') ||
    (value.showProgress !== undefined && typeof value.showProgress !== 'boolean') ||
    (value.showDocumentIcons !== undefined && typeof value.showDocumentIcons !== 'boolean') ||
    (value.icons !== undefined &&
      (!value.icons ||
        typeof value.icons !== 'object' ||
        Object.entries(value.icons).some(
          ([key, icon]) =>
            !Object.values(ScannerIcon).some((slot) => slot === key) || typeof icon !== 'function',
        )))
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  if (
    value.logoFile !== undefined &&
    (value.logoUrl !== undefined ||
      typeof File === 'undefined' ||
      !(value.logoFile instanceof File) ||
      value.logoFile.size === 0 ||
      !['image/png', 'image/jpeg', 'image/svg+xml'].includes(value.logoFile.type))
  ) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  if (value.logoUrl !== undefined) {
    try {
      if (typeof value.logoUrl !== 'string' || !value.logoUrl.trim()) throw new Error();
      const base = typeof location === 'undefined' ? 'https://localhost' : location.origin;
      const url = new URL(value.logoUrl, base);
      if (
        url.protocol !== 'https:' &&
        !(url.protocol === 'http:' && ['localhost', '127.0.0.1'].includes(url.hostname))
      )
        throw new Error();
      if (url.username || url.password || url.hash || url.search) throw new Error();
    } catch {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
  }
  return Object.freeze({ ...value, ...(value.icons ? { icons: Object.freeze({ ...value.icons }) } : {}) });
}
