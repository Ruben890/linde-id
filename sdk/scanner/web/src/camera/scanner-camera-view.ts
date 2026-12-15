import { documentFrameCorners, documentOutline, faceFrameOval } from '../capture/document-outline.js';
import { CaptureSide, DocumentProfile, ScannerState } from '../contracts/types.js';
import { CaptureFeedbackTone, type ScannerCaptureFeedback } from '../capture/capture-feedback.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import type { LindeIdScanner } from '../scanner/linde-id-scanner.js';

/** Variantes visuales de cámara que admite la vista reutilizable. */
export const ScannerCameraPreset = {
  /** Sigue el perfil y lado actuales de la sesión. */
  Generic: 'generic',
  /** Muestra la guía del frente de la cédula. */
  DniFront: 'dniFront',
  /** Muestra la guía del reverso de la cédula. */
  DniBack: 'dniBack',
  /** Muestra la guía de la página de datos del pasaporte. */
  Passport: 'passport',
  /** Muestra el óvalo de alineación del rostro. */
  Selfie: 'selfie',
} as const;
/** Variantes visuales de cámara para documento y rostro. */
export type ScannerCameraPreset = (typeof ScannerCameraPreset)[keyof typeof ScannerCameraPreset];

/** Colores hexadecimales del encuadre para sus estados visuales. */
export type ScannerCameraColors = Readonly<Partial<Record<CaptureFeedbackTone, string>>>;

const defaultColors: Record<CaptureFeedbackTone, string> = {
  neutral: '#ffffff',
  ready: '#13856b',
  warning: '#d92d20',
};

function resolveCameraColors(colors: ScannerCameraColors = {}): Record<CaptureFeedbackTone, string> {
  const values = { ...defaultColors, ...colors };
  if (!Object.values(values).every((color) => typeof color === 'string' && /^#[a-f0-9]{6}$/i.test(color))) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  return values;
}

/** Opciones de presentación de la cámara reutilizable. */
export interface ScannerCameraViewOptions {
  /** Variante visual de la cámara. El flujo determina el lado que se captura. */
  readonly preset?: ScannerCameraPreset;
  /** @deprecated La cámara siempre muestra la ayuda. Para ubicarla fuera del vídeo usa helpElement. */
  readonly showHelp?: boolean;
  /** Muestra el encuadre que dibuja el SDK. */
  readonly showOutline?: boolean;
  /** Colores del marco en formato hexadecimal de seis dígitos. */
  readonly colors?: ScannerCameraColors;
  /** Elemento propio que complementa el marco. */
  readonly overlay?: HTMLElement;
  /** Elemento alimentado con los mensajes del SDK. Por defecto se crea debajo del vídeo. */
  readonly helpElement?: HTMLElement;
}

/** Vista reutilizable y acciones de conexión con el scanner. */
export interface ScannerCameraView {
  /** Contenedor de vídeo, marco y ayuda. */
  readonly element: HTMLElement;
  /** Elemento de vídeo que se entrega al Builder. */
  readonly video: HTMLVideoElement;
  /** Elemento que muestra la ayuda localizada. */
  readonly help: HTMLElement;
  /** Conecta este vídeo a las notificaciones visuales de la instancia. */
  bind(scanner: LindeIdScanner): void;
  /** Retira la suscripción visual sin detener la sesión de captura. */
  unbind(): void;
  /** Cambia la guía visual conservando el mismo vídeo. */
  setPreset(preset: ScannerCameraPreset): void;
  /** Cambia visibilidad y colores sin reconstruir la vista. */
  setPresentation(options: Pick<ScannerCameraViewOptions, 'showHelp' | 'showOutline' | 'colors'>): void;
  /** Retira la vista y su suscripción. La aplicación sigue siendo dueña del scanner. */
  dispose(): void;
}

/** Cámara de presentación componible sin dependencias de UI. El SDK conserva el control de la captura. */
export function createScannerCamera(
  container: HTMLElement,
  options: ScannerCameraViewOptions = {},
): ScannerCameraView {
  const initialPreset = options.preset ?? ScannerCameraPreset.Generic;
  if (!container?.ownerDocument || !Object.values(ScannerCameraPreset).includes(initialPreset)) {
    throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
  }
  let colors = resolveCameraColors(options.colors);
  const doc = container.ownerDocument;
  const element = doc.createElement('section');
  element.className = 'scanner-camera';
  const viewport = doc.createElement('div');
  viewport.className = 'scanner-camera__viewport';
  viewport.style.position = 'relative';
  viewport.style.overflow = 'hidden';
  const video = doc.createElement('video');
  video.className = 'scanner-camera__video';
  video.playsInline = true;
  video.muted = true;
  video.autoplay = true;
  video.style.cssText = 'display:block;width:100%;height:100%;object-fit:cover';
  viewport.append(video);
  const outline = doc.createElementNS('http://www.w3.org/2000/svg', 'svg');
  outline.setAttribute('class', 'scanner-camera__outline');
  outline.setAttribute('viewBox', '0 0 100 100');
  outline.setAttribute('preserveAspectRatio', 'none');
  outline.setAttribute('aria-hidden', 'true');
  outline.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;pointer-events:none';
  const detected = doc.createElementNS('http://www.w3.org/2000/svg', 'path');
  const frame = doc.createElementNS('http://www.w3.org/2000/svg', 'path');
  frame.setAttribute('d', documentFrameCorners);
  frame.setAttribute('opacity', '0.4');
  const face = doc.createElementNS('http://www.w3.org/2000/svg', 'ellipse');
  for (const [key, value] of Object.entries(faceFrameOval)) face.setAttribute(key, String(value));
  face.setAttribute('stroke-dasharray', '8 7');
  face.style.display = 'none';
  for (const shape of [frame, detected, face]) {
    shape.setAttribute('fill', 'none');
    shape.setAttribute('stroke-width', '2');
    shape.setAttribute('vector-effect', 'non-scaling-stroke');
    outline.append(shape);
  }
  viewport.append(outline);
  if (options.overlay) viewport.append(options.overlay);
  const help = options.helpElement ?? doc.createElement('p');
  help.classList.add('scanner-camera__help');
  help.setAttribute('role', 'status');
  help.setAttribute('aria-atomic', 'true');
  const preparing = doc.createElement('progress');
  preparing.className = 'scanner-camera__preparing';
  preparing.hidden = true;
  element.append(viewport, preparing);
  if (!options.helpElement) element.append(help);
  container.append(element);

  outline.style.display = options.showOutline === false ? 'none' : '';
  let preset = initialPreset;
  element.dataset.preset = preset;
  let latest: ScannerCaptureFeedback | undefined;
  let detach: (() => void) | undefined;

  function render(feedback: ScannerCaptureFeedback): void {
    latest = feedback;
    const matches = matchesPreset(preset, feedback);
    element.dataset.tone = matches ? feedback.tone : CaptureFeedbackTone.Neutral;
    element.dataset.side = feedback.side;
    viewport.style.aspectRatio = String(feedback.viewportRatio);
    const isFace = feedback.side === CaptureSide.Face;
    outline.setAttribute('viewBox', isFace ? '0 0 320 240' : '0 0 100 100');
    outline.setAttribute('preserveAspectRatio', isFace ? 'xMidYMid meet' : 'none');
    const path = matches && !isFace ? documentOutline(feedback.outline) : undefined;
    detected.setAttribute('d', path ?? '');
    outline.setAttribute(
      'stroke',
      `var(--scanner-camera-outline, ${colors[matches ? feedback.tone : CaptureFeedbackTone.Neutral]})`,
    );
    frame.style.display = matches && !isFace ? '' : 'none';
    face.style.display = matches && isFace ? '' : 'none';
    const isPreparing = feedback.state === ScannerState.Capturing;
    preparing.hidden = !isPreparing;
    if (isPreparing) preparing.setAttribute('aria-label', feedback.message);
    const message = matches || isPreparing ? feedback.message : '';
    if (help.textContent !== message) help.textContent = message;
  }

  function bind(scanner: LindeIdScanner): void {
    detach?.();
    detach = scanner.onCaptureFeedback(render);
  }

  function setPreset(value: ScannerCameraPreset): void {
    if (!Object.values(ScannerCameraPreset).includes(value))
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    preset = value;
    element.dataset.preset = value;
    if (latest) render(latest);
  }

  function setPresentation(
    value: Pick<ScannerCameraViewOptions, 'showHelp' | 'showOutline' | 'colors'>,
  ): void {
    colors = resolveCameraColors(value.colors);
    outline.style.display = value.showOutline === false ? 'none' : '';
    if (latest) render(latest);
  }

  function unbind(): void {
    detach?.();
    detach = undefined;
    latest = undefined;
    help.textContent = '';
    preparing.hidden = true;
    detected.setAttribute('d', '');
    frame.style.display = 'none';
    face.style.display = 'none';
    delete element.dataset.side;
    delete element.dataset.tone;
  }

  function dispose(): void {
    unbind();
    element.remove();
  }

  return { element, video, help, bind, unbind, setPreset, setPresentation, dispose };
}

function matchesPreset(preset: ScannerCameraPreset, feedback: ScannerCaptureFeedback): boolean {
  switch (preset) {
    case ScannerCameraPreset.Generic:
      return true;
    case ScannerCameraPreset.DniFront:
      return feedback.profile === DocumentProfile.NationalId && feedback.side === CaptureSide.Front;
    case ScannerCameraPreset.DniBack:
      return feedback.profile === DocumentProfile.NationalId && feedback.side === CaptureSide.Back;
    case ScannerCameraPreset.Passport:
      return feedback.profile === DocumentProfile.Passport && feedback.side === CaptureSide.Front;
    case ScannerCameraPreset.Selfie:
      return feedback.side === CaptureSide.Face;
  }
}
