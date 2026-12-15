/** Pantallas que puede reemplazar un integrador del componente visual. */
export enum ViewStage {
  /** Pantalla inicial del scanner. */
  Welcome = 'WELCOME',
  /** Selección de tipo de documento. */
  Document = 'DOCUMENT',
  /** Formulario del número declarado. */
  DocumentNumber = 'DOCUMENT_NUMBER',
  /** Instrucciones previas a abrir la cámara. */
  Guide = 'GUIDE',
  /** Vista de cámara y retroalimentación de encuadre. */
  Camera = 'CAMERA',
  /** Pantalla de vista previa de la foto. */
  Review = 'REVIEW',
  /** Pantalla de continuidad por QR. */
  Handoff = 'HANDOFF',
  /** Pantalla de carga que muestra el último estado de la comprobación. */
  Loading = 'LOADING',
  /** Preparación para la captura facial. */
  Liveness = 'LIVENESS_PREPARATION',
  /** Pantalla única de error con acción de reintento. */
  Error = 'ERROR',
  /** Pantalla de éxito o cancelación. */
  Closed = 'CLOSED',
}
