/** Opciones de navegación a la aplicación tras finalizar el scanner. */
export interface AppReturnOptions {
  /** HTTPS Universal Link / Android App Link owned by the integrating company. */
  url: string;
  /** Solicita el retorno automático cuando el estado de sesión lo permite. */
  automatic?: boolean;
  /** Muestra la acción manual de retorno. */
  showButton?: boolean;
  /** Etiqueta que aparece en el botón de retorno. */
  buttonText?: string;
}

/** Configuración de retorno con valores por defecto y URL validada. */
export interface ResolvedAppReturnOptions {
  /** Destino validado para volver a la aplicación. */
  readonly url: string;
  /** Solicita el retorno automático cuando el estado de sesión lo permite. */
  readonly automatic: boolean;
  /** Muestra la acción manual de retorno. */
  readonly showButton: boolean;
  /** Etiqueta que aparece en el botón de retorno. */
  readonly buttonText: string;
}
