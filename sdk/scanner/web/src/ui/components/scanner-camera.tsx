import { Component, createElement, createRef, type JSX, type RefObject } from 'react';
import type { LindeIdScanner } from '../../scanner/linde-id-scanner.js';
import { type ScannerCameraConfig, ScannerCameraElement } from './scanner-camera-element.js';

/** Configuración del componente React de cámara. */
export interface ScannerCameraProps extends ScannerCameraConfig {
  /** Instancia activa del scanner a la que se conecta la interfaz. */
  readonly scanner?: LindeIdScanner | undefined;
  /** Referencia al vídeo interno que se conecta con el Builder al montar. */
  readonly videoRef?: RefObject<HTMLVideoElement | null>;
  /** Clases CSS del contenedor que asigna la aplicación. */
  readonly className?: string;
}

/** Componente React para usar la cámara del SDK en una interfaz propia. */
export class ScannerCamera extends Component<ScannerCameraProps> {
  private readonly element = createRef<ScannerCameraElement>();

  override componentDidMount(): void {
    this.configure();
  }

  override componentDidUpdate(previous: ScannerCameraProps): void {
    if (previous.videoRef && previous.videoRef !== this.props.videoRef) previous.videoRef.current = null;
    this.configure();
  }

  override componentWillUnmount(): void {
    if (this.props.videoRef) this.props.videoRef.current = null;
    if (this.element.current) this.element.current.scanner = undefined;
  }

  override render(): JSX.Element {
    return createElement('linde-id-scanner-camera', { ref: this.element, className: this.props.className });
  }

  private configure(): void {
    const element = this.element.current;
    if (!element) return;
    const { scanner, videoRef, preset, showOutline, colors } = this.props;
    element.config = {
      ...(preset === undefined ? {} : { preset }),
      ...(showOutline === undefined ? {} : { showOutline }),
      ...(colors === undefined ? {} : { colors }),
    };
    if (videoRef) videoRef.current = element.video;
    element.scanner = scanner;
  }
}
