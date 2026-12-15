import type { ScannerButtonProps } from '../components/scanner-button.js';
import type { ComponentType } from 'react';
import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';
import type { ScannerTexts } from '../../configuration/scanner-texts.js';
import type { ViewStage } from '../view-stage.js';
import type { ScannerScreenProps } from './screen-props.js';
import type { ScannerPassportPhotoButtonProps } from '../components/scanner-passport-photo-button.js';

/** Contexto entregado al componente de cabecera personalizado. */
export interface ScannerHeaderProps {
  /** Textos efectivos del flujo, incluidos idioma y reemplazos del integrador. */
  texts: ScannerTexts;
  /** Scanner asociado a la cabecera, si hay sesión. */
  scanner: LindeIdScanner | undefined;
}

/** Trusted application components, never HTML or JavaScript received from the network. */
export interface ScannerUiComponents {
  /** Sustituye la apariencia de los botones del UI Kit conservando sus acciones y atributos. */
  readonly button?: ComponentType<ScannerButtonProps>;
  /** Personaliza el label que abre la cámara nativa para el pasaporte. */
  readonly passportTakePhoto?: ComponentType<ScannerPassportPhotoButtonProps>;
  /** Personaliza el label que abre el selector de archivos para el pasaporte. */
  readonly passportUploadPhoto?: ComponentType<ScannerPassportPhotoButtonProps>;
  /** Solicita volver a la etapa anterior antes de empezar una captura. */
  readonly onBackRequested?: () => void;
  /** Componente opcional para reemplazar la cabecera. */
  readonly header?: ComponentType<ScannerHeaderProps>;
  /** Componente opcional para sustituir el indicador de pasos. */
  readonly progress?: ComponentType<{ stage: ViewStage }>;
  /** Solicita a la aplicación una sesión nueva cuando ya no se puede reabrir la actual. */
  readonly requestNewSession?: () => void | Promise<void>;
  /** Pantallas personalizadas por etapa del flujo visual. */
  readonly screens?: Partial<Readonly<Record<ViewStage, ComponentType<ScannerScreenProps>>>>;
}
