import { documentViewportRatio } from '../capture/document-viewport.js';
import { waitForCamera } from './wait-for-camera.js';
import { cameraOptions, type BrowserCameraOptions } from './camera-options.js';
import { configureFocus, focusDocumentTrack } from './configure-focus.js';
import { configureResolution } from './configure-resolution.js';
import { nextVideoFrame } from './next-video-frame.js';
import { preferAutofocusLens } from './prefer-autofocus-lens.js';
import type { CameraAdapter } from './camera-adapter.js';
import { CaptureSide, DocumentProfile, type Frame } from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';

/** Adaptador de la cámara del navegador asociado a un elemento de vídeo. */
export class BrowserCamera implements CameraAdapter {
  private stream: MediaStream | undefined;
  private generation = 0;
  private pending: AbortController | undefined;
  private detach: (() => void) | undefined;
  private facing: 'user' | 'environment' = 'environment';
  private readonly options: Required<BrowserCameraOptions>;

  /** Asocia el adaptador al vídeo donde se mostrará la cámara. */
  constructor(
    private readonly video: HTMLVideoElement,
    options: BrowserCameraOptions = {},
  ) {
    this.options = cameraOptions(options);
    video.muted = true;
    video.playsInline = true;
  }

  /** Solicita permiso y abre la cámara en el vídeo asociado. */
  async start(signal: AbortSignal): Promise<void> {
    this.stop();
    const generation = this.generation;
    this.pending = new AbortController();
    const deadline = AbortSignal.any([signal, this.pending.signal, AbortSignal.timeout(30_000)]);
    deadline.throwIfAborted();
    const mediaDevices = navigator.mediaDevices;
    if (!mediaDevices?.getUserMedia) {
      throw new ScannerError(ScannerErrorCode.CameraUnavailable);
    }

    const open = (video: MediaTrackConstraints): Promise<MediaStream> =>
      waitForCamera(mediaDevices.getUserMedia({ audio: false, video }), deadline, (late) =>
        late.getTracks().forEach((track) => track.stop()),
      );

    let stream: MediaStream;
    try {
      stream = await open({ facingMode: { ideal: this.facing } });
      if (this.facing === 'environment' && this.options.autoFocus) {
        stream = await preferAutofocusLens(stream, mediaDevices, open, deadline);
      }
    } catch (error: unknown) {
      const denied = error instanceof DOMException && error.name === 'NotAllowedError';
      throw new ScannerError(
        denied ? ScannerErrorCode.CameraDenied : ScannerErrorCode.CameraUnavailable,
        true,
      );
    }
    if (signal.aborted || generation !== this.generation) {
      stream.getTracks().forEach((track) => track.stop());
      signal.throwIfAborted();
      throw new ScannerError(ScannerErrorCode.CameraStopped);
    }
    this.stream = stream;
    this.video.srcObject = stream;
    try {
      await waitForCamera(this.video.play(), deadline, () => undefined);
      const track = stream.getVideoTracks()[0];
      if (track) {
        await configureResolution(track, deadline);
        if (this.options.autoFocus) {
          await configureFocus(track, deadline, this.options.focusTimeoutMilliseconds);
        }
      }
    } catch {
      if (generation === this.generation) this.stop();
      throw new ScannerError(ScannerErrorCode.CameraUnavailable, true);
    }

    const stop = (): void => this.stop();

    signal.addEventListener('abort', stop, { once: true });
    this.detach = () => signal.removeEventListener('abort', stop);
    if (signal.aborted) {
      this.stop();
      signal.throwIfAborted();
    }
  }

  /** Obtiene la captura para el paso actual; el SDK aplica sus controles antes de subir. */
  async capture(signal: AbortSignal, profile = DocumentProfile.NationalId): Promise<Frame> {
    return this.readFrame(signal, profile, 2560);
  }

  /** Obtiene un fotograma acotado para evaluar calidad y encuadre en vivo. */
  async sample(signal: AbortSignal, profile: DocumentProfile): Promise<Frame> {
    return this.readFrame(signal, profile, 640);
  }

  private async readFrame(signal: AbortSignal, profile: DocumentProfile, maximum: number): Promise<Frame> {
    signal.throwIfAborted();
    const generation = this.generation;
    const signals = [signal, AbortSignal.timeout(this.options.frameTimeoutMilliseconds)];
    if (this.pending) signals.push(this.pending.signal);
    try {
      await nextVideoFrame(this.video, AbortSignal.any(signals));
    } catch {
      signal.throwIfAborted();
      throw new ScannerError(ScannerErrorCode.CameraUnavailable, true);
    }
    if (
      generation !== this.generation ||
      !this.stream?.getVideoTracks().some((track) => track.readyState === 'live') ||
      this.video.videoWidth === 0
    ) {
      throw new ScannerError(ScannerErrorCode.CameraStopped, true);
    }
    // Same centered region as the object-fit:cover viewport; never stretch or upscale.
    const side = this.facing === 'user' ? CaptureSide.Face : CaptureSide.Front;
    const ratio = documentViewportRatio(profile, side);
    const sourceWidth = Math.min(this.video.videoWidth, this.video.videoHeight * ratio);
    const sourceHeight = sourceWidth / ratio;
    const scale = Math.min(1, maximum / Math.max(sourceWidth, sourceHeight));
    const width = Math.floor(sourceWidth * scale);
    const height = Math.floor(sourceHeight * scale);
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const context = canvas.getContext('2d', { willReadFrequently: true });
    if (!context) {
      throw new ScannerError(ScannerErrorCode.CameraUnavailable);
    }
    context.drawImage(
      this.video,
      (this.video.videoWidth - sourceWidth) / 2,
      (this.video.videoHeight - sourceHeight) / 2,
      sourceWidth,
      sourceHeight,
      0,
      0,
      width,
      height,
    );
    const bytes = context.getImageData(0, 0, width, height).data;
    context.clearRect(0, 0, width, height);
    canvas.width = 0;
    canvas.height = 0;
    return { bytes, width, height };
  }

  async focusDocument(
    point: { x: number; y: number },
    profile: DocumentProfile,
    signal: AbortSignal,
  ): Promise<boolean> {
    const track = this.stream?.getVideoTracks()[0];
    const { videoWidth, videoHeight } = this.video;
    if (!this.options.autoFocus || this.facing !== 'environment' || !track || !videoWidth || !videoHeight) {
      return false;
    }

    const ratio = documentViewportRatio(profile, CaptureSide.Front);
    const width = Math.min(videoWidth, videoHeight * ratio);
    const height = width / ratio;
    return focusDocumentTrack(
      track,
      { x: 0.5 + ((point.x - 0.5) * width) / videoWidth, y: 0.5 + ((point.y - 0.5) * height) / videoHeight },
      signal,
      this.options.focusTimeoutMilliseconds,
    );
  }

  /** Ajusta la cámara al lado del flujo solicitado. */
  async setSide(side: CaptureSide, signal: AbortSignal): Promise<void> {
    const facing = side === CaptureSide.Face ? 'user' : 'environment';
    if (this.facing !== facing) {
      this.facing = facing;
      await this.start(signal);
    }
  }

  /** Detiene las pistas de la cámara y libera sus recursos. */
  stop(): void {
    this.generation++;
    this.pending?.abort();
    this.pending = undefined;
    this.detach?.();
    this.detach = undefined;
    this.stream?.getTracks().forEach((track) => track.stop());
    this.stream = undefined;
    this.video.srcObject = null;
  }
}
