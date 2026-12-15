/** Opciones de transporte de la clasificación; nunca sustituyen las validaciones del servidor. */
export interface HttpDocumentCaptureOptions {
  /** URL del catálogo empresarial. Por defecto, document-tags junto al endpoint classify; mismo origen. */
  readonly catalogEndpoint?: string;
  /** Tiempo máximo del catálogo en milisegundos: 1000–60000; predeterminado 15000. */
  readonly catalogTimeoutMs?: number;
}
