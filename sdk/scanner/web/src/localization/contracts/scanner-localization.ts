import type { ScannerTexts } from '../../configuration/scanner-texts.js';

/** Nombre de una clave de texto configurable del scanner. */
export type ScannerMessageKey = Exclude<keyof ScannerTexts, 'language'>;
/** Reemplazos parciales de los textos predeterminados. */
export type ScannerMessages = Readonly<Record<ScannerMessageKey, string>>;

/** Preferencias y recursos de idioma del componente. */
export interface ScannerLocalizationOptions {
  /** Idioma elegido por la aplicación. Tiene prioridad sobre el idioma del navegador. */
  readonly language?: string;
  /** Idioma que se usa cuando no hay una coincidencia más específica. */
  readonly defaultLanguage?: string;
  /** Permite priorizar el idioma indicado por el navegador. */
  readonly detectDeviceLanguage?: boolean;
  /** Diccionarios de textos organizados por idioma. */
  readonly resources?: Readonly<Record<string, Partial<ScannerMessages>>>;
}

/** Datos de idioma que recibe el adaptador de traducciones. */
export interface ScannerLocalizationRequest {
  /** Idioma que se usa cuando no hay una coincidencia más específica. */
  readonly defaultLanguage: string;
  /** Lista ordenada de idiomas preferidos por el consumidor. */
  readonly preferredLanguages: readonly string[];
  /** Diccionarios de textos organizados por idioma. */
  readonly resources: Readonly<Record<string, Partial<ScannerMessages>>>;
}

/** Synchronous presentation boundary. Load remote dictionaries before building the scanner. */
export interface ScannerLocalizationAdapter {
  /** Devuelve los textos que corresponden a las preferencias de idioma. */
  resolve(request: ScannerLocalizationRequest): ScannerTexts;
}
