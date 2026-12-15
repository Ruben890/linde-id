import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';
import type { ScannerViewModel } from '../scanner-view-model.js';
import type { ScannerUiComponents } from './ui-components.js';

/** Contexto para una pantalla personalizada del scanner. */
export interface ScannerScreenProps {
  /** Modelo visual que ofrece textos, estado y acciones del flujo. */
  model: ScannerViewModel;
  /** Scanner asociado a la pantalla, si hay sesión. */
  scanner: LindeIdScanner | undefined;
  /** Controles opcionales de la foto del pasaporte para pantallas personalizadas. */
  passportPhotoControls?: Pick<ScannerUiComponents, 'passportTakePhoto' | 'passportUploadPhoto'>;
  /** Acción de la empresa para iniciar una sesión nueva cuando la actual no admite reintentos. */
  requestNewSession?: (() => void | Promise<void>) | undefined;
}
