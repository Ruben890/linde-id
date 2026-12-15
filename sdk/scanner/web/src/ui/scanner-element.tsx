import type { ScannerUiComponents } from './contracts/ui-components.js';
import { resolveScannerTexts, type ScannerTexts } from '../configuration/scanner-texts.js';
import { createRoot, type Root } from 'react-dom/client';
import type { LindeIdScanner } from '../scanner/linde-id-scanner.js';
import { ScannerView } from './scanner-view.js';
import { scannerStyles } from './scanner-styles.js';

/** Componente web que monta las pantallas del scanner incluidas. */
export class ScannerElement extends HTMLElement {
  private overrides: ScannerUiComponents = {};

  /** Componentes de aplicación que sustituirán las vistas incluidas. */
  set components(value: ScannerUiComponents) {
    this.overrides = { ...value };
    this.render();
  }

  private customTexts: Partial<ScannerTexts> = {};

  /** Textos efectivos del flujo, incluidos idioma y reemplazos del integrador. */
  set texts(value: Partial<ScannerTexts>) {
    resolveScannerTexts(value);
    this.customTexts = { ...value };
    this.render();
  }

  private current: LindeIdScanner | undefined;
  private reactRoot: Root | undefined;
  private iconNodes: HTMLElement[] = [];
  private readonly container: HTMLDivElement;

  /** Crea el contenedor aislado del UI Kit. */
  constructor() {
    super();
    const shadow = this.attachShadow({ mode: 'open' });
    shadow.adoptedStyleSheets = [scannerStyles];
    this.container = document.createElement('div');
    shadow.append(this.container);
  }

  /** Instancia activa del scanner a la que se conecta la interfaz. */
  get scanner(): LindeIdScanner | undefined {
    return this.current;
  }

  /** Instancia activa del scanner a la que se conecta la interfaz. */
  set scanner(value: LindeIdScanner | undefined) {
    if (this.current && this.current !== value) {
      this.current.dispose();
    }
    if (this.current !== value) {
      this.iconNodes.forEach((node) => node.remove());
      this.iconNodes = [];
      for (const [name, render] of Object.entries(value?.ui.icons ?? {})) {
        if (!render) continue;
        const wrapper = this.ownerDocument.createElement('span');
        wrapper.slot = `scanner-icon-${name}`;
        wrapper.setAttribute('aria-hidden', 'true');
        wrapper.append(render(this.ownerDocument));
        this.iconNodes.push(wrapper);
        this.append(wrapper);
      }
    }
    this.current = value;
    if (value) {
      const theme = value.theme;
      const colors = {
        soft: theme.softColor,
        border: theme.borderColor,
        error: theme.errorColor,
        'on-error': theme.errorTextColor,
        camera: theme.cameraColor,
        'on-camera': theme.cameraTextColor,
        overlay: theme.overlayColor,

        primary: theme.primaryColor,
        'on-primary': theme.primaryTextColor,
        background: theme.backgroundColor,
        surface: theme.surfaceColor,
        text: theme.textColor,
        muted: theme.mutedColor,
      };
      for (const [name, color] of Object.entries(colors)) {
        this.style.setProperty(`--scanner-${name}`, color);
      }
      this.style.setProperty('--scanner-radius', `${theme.frameRadius}px`);
      this.style.setProperty('--scanner-font', theme.fontFamily);
    }
    this.render();
  }

  /** Conecta la vista al montarse en el documento. */
  connectedCallback(): void {
    this.reactRoot ??= createRoot(this.container);
    this.render();
  }

  /** Libera la vista y sus suscripciones al desmontarse. */
  disconnectedCallback(): void {
    this.reactRoot?.unmount();
    this.reactRoot = undefined;
    this.current?.dispose();
  }

  private render(): void {
    this.reactRoot?.render(
      this.current?.useDefaultUi === false ? null : (
        <ScannerView
          components={this.overrides}
          scanner={this.current}
          texts={resolveScannerTexts({ ...this.current?.texts, ...this.customTexts })}
        />
      ),
    );
  }
}

if (!customElements.get('linde-id-scanner')) {
  customElements.define('linde-id-scanner', ScannerElement);
}

export { AppReturnButton } from './components/app-return-button.js';

export type { ScannerUiComponents, ScannerHeaderProps } from './contracts/ui-components.js';
export type { ScannerScreenProps } from './contracts/screen-props.js';
export type { ScannerViewModel } from './scanner-view-model.js';
export { ViewStage } from './view-stage.js';
export { useLindeIdVerification } from './hooks/use-linde-id-verification.js';

export { ScannerCamera } from './components/scanner-camera.js';
export type { ScannerCameraProps } from './components/scanner-camera.js';
export { ScannerCameraElement } from './components/scanner-camera-element.js';
export type { ScannerCameraConfig } from './components/scanner-camera-element.js';

export { DniScannerCamera, PassportScannerCamera } from './components/document-cameras.js';
export type { DniScannerCameraProps } from './components/document-cameras.js';
export { LiveCameraGuide as ScannerDocumentFrame } from './components/live-camera-guide.js';
export type { ScannerDocumentFrameProps } from './components/live-camera-guide.js';
export { PassportPageGuide as ScannerPassportFrame } from './components/passport-page-guide.js';
export type { ScannerPassportFrameProps } from './components/passport-page-guide.js';
export { ScannerFaceOval } from './components/scanner-face-oval.js';
export type { ScannerFaceOvalProps } from './components/scanner-face-oval.js';
export { ScannerCaptureProgress } from './components/scanner-capture-progress.js';
export type { ScannerCaptureProgressProps } from './components/scanner-capture-progress.js';
export { ScannerPhotoPreview } from './components/scanner-photo-preview.js';
export type { ScannerPhotoPreviewProps } from './components/scanner-photo-preview.js';
export { CameraScreen as ScannerCaptureScreen } from './screens/camera-screen.js';

export { ScannerErrorDetails, type ScannerErrorDetailsProps } from './components/scanner-error-details.js';

export { ErrorScreen as ScannerErrorScreen } from './screens/error-screen.js';

export { useScannerCapture } from './hooks/use-scanner-capture.js';
export { useScannerValidationProgress } from './hooks/use-scanner-validation-progress.js';

export {
  ScannerValidationStatus,
  type ScannerValidationStatusProps,
} from './components/scanner-validation-status.js';

export { ScannerButton, type ScannerButtonProps } from './components/scanner-button.js';
export {
  ScannerLivenessPreparation,
  type ScannerLivenessPreparationProps,
} from './components/scanner-liveness-preparation.js';
export {
  ScannerLivenessNotice,
  type ScannerLivenessNoticeProps,
} from './components/scanner-liveness-notice.js';
export {
  ScannerLivenessCamera,
  ScannerLivenessCameraHint,
  type ScannerLivenessCameraProps,
} from './components/scanner-liveness-camera.js';
export { PassportPhotoPicker as ScannerPassportPhotoPicker } from './components/passport-photo-picker.js';
export {
  ScannerPassportPhotoButton,
  type ScannerPassportPhotoButtonProps,
} from './components/scanner-passport-photo-button.js';
