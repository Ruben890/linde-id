import {
  createScannerCamera,
  ScannerCameraPreset,
  type ScannerCameraViewOptions,
} from '../../camera/scanner-camera-view.js';
import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';

/** Opciones visuales configurables del componente web de cámara. */
export type ScannerCameraConfig = Pick<
  ScannerCameraViewOptions,
  'preset' | 'showHelp' | 'showOutline' | 'colors'
>;

/** Vista reutilizable. La conexión y cierre de sesión pertenecen al consumidor. */
export class ScannerCameraElement extends HTMLElement {
  private current: LindeIdScanner | undefined;
  private configuration: ScannerCameraConfig = {};
  private view?: ReturnType<typeof createScannerCamera>;

  /** Elemento de vídeo estable utilizado por el adaptador de cámara. */
  get video(): HTMLVideoElement {
    this.view ??= createScannerCamera(this, this.configuration);
    return this.view.video;
  }

  /** Configuración visual declarativa del componente web. */
  set config(value: ScannerCameraConfig) {
    this.configuration = { ...value };
    this.view?.setPreset(value.preset ?? ScannerCameraPreset.Generic);
    this.view?.setPresentation(value);
  }

  /** Scanner que alimenta el encuadre y las indicaciones en vivo. */
  set scanner(value: LindeIdScanner | undefined) {
    if (this.current === value) return;
    this.current = value;
    if (value && this.isConnected) {
      this.view ??= createScannerCamera(this, this.configuration);
      this.view.bind(value);
    } else {
      this.view?.unbind();
    }
  }

  /** Conecta la vista al montarse en el documento. */
  connectedCallback(): void {
    this.view ??= createScannerCamera(this, this.configuration);
    if (this.current) this.view.bind(this.current);
  }

  /** Libera la vista y sus suscripciones al desmontarse. */
  disconnectedCallback(): void {
    this.view?.unbind();
  }
}

if (!customElements.get('linde-id-scanner-camera')) {
  customElements.define('linde-id-scanner-camera', ScannerCameraElement);
}
