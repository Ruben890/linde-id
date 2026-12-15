import {
  captureErrorKey,
  captureInstructionKey,
  captureQualityKey,
  CaptureFeedbackTone,
  CaptureMode,
  type ScannerCaptureFeedback,
} from '../capture/capture-feedback.js';
import { documentViewportRatio } from '../capture/document-viewport.js';
import { hasTd1LineCoverage } from '../core/mrz-line-coverage.js';
import { resolveDocumentTypes } from '../configuration/document-types.js';
import type { ScannerUiOptions } from '../configuration/scanner-ui-options.js';
import { ValidationStage, validationStage } from '../contracts/validation-stage.js';
import { CaptureMonitor } from '../capture/capture-monitor.js';
import { DeviceKind } from '../device/device-detector.js';
import { renderPairing } from './pairing.js';
import { ScannerApi } from '../transport/scanner-api.js';
import { ScannerMachine } from '../state/scanner-machine.js';
import {
  CaptureSide,
  DocumentProfile,
  QualityCode,
  ScannerEventType,
  ScannerState,
  SessionStatus,
  type ProcessedFrame,
  type Progress,
  type ScannerEvent,
  type UploadGrant,
} from '../contracts/types.js';
import { ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import { decodePassportPhoto } from '../core/decode-passport-photo.js';
import {
  bytesPerMegabyte,
  defaultPassportPhotoMaxMegabytes,
  validatePassportPhotoMaxMegabytes,
} from '../configuration/passport-photo.js';
import { encodeFrame } from '../core/encode-frame.js';
import type { ScannerOptions } from './scanner-options.js';
import { ScannerBuilder } from './scanner-builder.js';
import { resolveAppReturn } from '../navigation/resolve-app-return.js';
import { validDocumentNumber } from '../configuration/document-number.js';

interface PendingUpload {
  blob: Blob;
  side: CaptureSide;
  key: string;
  grant?: UploadGrant;
}

const pendingCaptureSide: Partial<Record<SessionStatus, CaptureSide>> = {
  [SessionStatus.Created]: CaptureSide.Front,
  [SessionStatus.Waiting]: CaptureSide.Front,
  [SessionStatus.FrontPending]: CaptureSide.Front,
  [SessionStatus.BackPending]: CaptureSide.Back,
  [SessionStatus.FacePending]: CaptureSide.Face,
};

/** Fachada del flujo Web; publica eventos y conserva credenciales solo en memoria. */
export class LindeIdScanner {
  private readonly monitor = new CaptureMonitor();
  private readonly api: ScannerApi;
  private readonly machine = new ScannerMachine();
  private latestValidationProgress: Progress | undefined;
  private failureAttempt: number | undefined;
  private readonly captureFeedbackListeners = new Set<() => void>();
  private readonly listeners = new Set<(event: ScannerEvent) => void>();
  private lifetime: AbortController | undefined;
  private pending: PendingUpload | undefined;
  private submittedSide: CaptureSide | undefined;
  private preview: string | undefined;
  private busy = false;
  private cameraOpen = false;
  private disposed = false;
  private refreshing = false;
  private nextRefresh = 0;
  private refreshTimer: ReturnType<typeof setTimeout> | undefined;
  private generation = 0;
  private autoReturnAttempted = false;
  private documentRetry: { key: string; version: number } | undefined;
  private automaticCaptureAllowed = true;
  private captureErrorCode: ScannerErrorCode | undefined;
  private lastCaptureQuality: { code: QualityCode; outline: readonly number[] } | undefined;

  /** Último estado confirmado por el servidor, si ya se consultó. */
  get sessionStatus(): SessionStatus | undefined {
    return this.machine.snapshot?.status;
  }

  /** Configuración de la acción de retorno tras finalizar la sesión. */
  get appReturn(): ScannerOptions['appReturn'] {
    return this.options.appReturn;
  }

  /** Indica si el resultado permite mostrar el enlace de retorno. */
  get canOpenApp(): boolean {
    return (
      !this.disposed &&
      Boolean(this.options.appReturn) &&
      (this.machine.snapshot?.status === SessionStatus.Completed ||
        this.machine.snapshot?.status === SessionStatus.Rejected)
    );
  }

  /** Intenta abrir la URL de retorno tras el resultado final; devuelve si se pudo solicitar navegación. */
  openApp(): boolean {
    if (!this.canOpenApp || !this.options.appReturn) return false;
    try {
      // No tokens, OCR fields or result claims are appended to the company's configured URL.
      window.location.assign(this.options.appReturn.url);
      return true;
    } catch {
      // A browser can deny navigation; this must not alter the authoritative verification result.
      return false;
    }
  }

  private returnToApp(): void {
    if (!this.canOpenApp || !this.options.appReturn?.automatic || this.autoReturnAttempted) return;
    this.autoReturnAttempted = true;
    this.openApp();
  }

  /** Recibe dependencias de cámara, transporte y presentación. En aplicaciones nuevas usa el Builder. */
  constructor(private readonly options: ScannerOptions) {
    this.passportPhotoMaxMegabytes = validatePassportPhotoMaxMegabytes(
      options.passportPhotoMaxMegabytes ?? defaultPassportPhotoMaxMegabytes,
    );
    if (options.appReturn) {
      options.appReturn = resolveAppReturn(options.appReturn);
    }
    this.options.enabledDocuments = Object.freeze([...(options.enabledDocuments ?? resolveDocumentTypes())]);
    if (
      !this.options.enabledDocuments.length ||
      !this.options.enabledDocuments.includes(options.profile) ||
      this.options.enabledDocuments.some((profile) => !Object.values(DocumentProfile).includes(profile))
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    this.api = new ScannerApi(
      options.apiBaseUrl,
      options.verificationId,
      options.sessionToken,
      options.deviceDiagnostics,
    );
    options.sessionToken = '';
  }

  /** Crea un Builder nuevo con cédula activa, pasaporte inactivo y UI predeterminada. */
  static builder(): ScannerBuilder {
    return new ScannerBuilder();
  }

  /** Indica si se debe mostrar el componente visual incluido. */
  get useDefaultUi(): boolean {
    return this.options.useDefaultUi !== false;
  }

  /** Indica si el flujo permite repetir la captura desde la interfaz. */
  get manualCaptureRetryEnabled(): boolean {
    return this.options.manualCaptureRetry === true || this.captureMode === CaptureMode.Manual;
  }

  /** Modo configurado de disparo documental. */
  get captureMode(): CaptureMode {
    return this.options.automaticCapture === false ? CaptureMode.Manual : CaptureMode.Automatic;
  }

  /** Último evento documental recibido para el intento vigente. */
  get validationProgress(): Progress | undefined {
    const progress = this.latestValidationProgress;
    return progress?.attemptNumber === this.attemptNumber ? progress : undefined;
  }

  /** Indicaciones y marco de la cámara para componentes propios. */
  get captureFeedback(): ScannerCaptureFeedback {
    const { profile, texts } = this.options;
    const { side, state } = this;
    const mode = side === CaptureSide.Face ? CaptureMode.Manual : this.captureMode;
    const quality = this.lastCaptureQuality;
    const canCapture =
      !this.requiresPassportPhoto &&
      (state === ScannerState.Ready ||
        (state === ScannerState.ActionRequired && this.manualCaptureRetryEnabled));
    let tone: CaptureFeedbackTone = CaptureFeedbackTone.Neutral;
    if (this.captureErrorCode) {
      tone = CaptureFeedbackTone.Warning;
    } else if (quality && (state === ScannerState.Ready || state === ScannerState.ActionRequired)) {
      tone = quality.code === QualityCode.Accepted ? CaptureFeedbackTone.Ready : CaptureFeedbackTone.Warning;
    }
    const hintKey = captureInstructionKey(profile, side, mode);
    let messageKey = captureQualityKey(profile, side, quality?.code, mode);
    if (this.captureErrorCode) messageKey = captureErrorKey(this.captureErrorCode);
    if (state === ScannerState.Capturing) messageKey = 'preparingPhotoHint';
    return {
      mode,
      profile,
      side,
      state,
      canCapture,
      tone,
      ...(quality ? { qualityCode: quality.code } : {}),
      outline: quality?.outline ?? [],
      viewportRatio: documentViewportRatio(profile, side),
      hintKey,
      hint: texts[hintKey],
      messageKey,
      message: texts[messageKey],
    };
  }

  /** Conecta las indicaciones de cámara y entrega el estado actual de inmediato.
   * En una interfaz propia registra este callback antes de iniciar la cámara y mantenlo activo.
   */
  onCaptureFeedback(listener: (feedback: ScannerCaptureFeedback) => void): () => void {
    this.ensureAvailable();

    const notify = () => listener(this.captureFeedback);

    notify();
    this.captureFeedbackListeners.add(notify);
    const unsubscribe = this.on(notify);
    return () => {
      this.captureFeedbackListeners.delete(notify);
      unsubscribe();
    };
  }

  /** Opciones de presentación resueltas y validadas. */
  get ui(): Readonly<ScannerUiOptions> {
    return this.options.ui ?? {};
  }

  /** Textos efectivos del flujo, incluidos idioma y reemplazos del integrador. */
  get texts(): ScannerOptions['texts'] {
    return this.options.texts;
  }

  /** Clasificación del dispositivo para decidir entre cámara local y QR. */
  get device(): DeviceKind {
    return this.options.deviceDetector.detect();
  }

  /** URL temporal de la foto manual. Queda indefinida en captura automática o con showPhotoPreview en false.
   * Se revoca al reemplazar la captura o liberar el SDK.
   */
  get previewUrl(): string | undefined {
    return this.preview;
  }

  /** Indica si el tipo ya quedó vinculado a la sesión. */
  get documentSelectionConfirmed(): boolean {
    return this.options.documentSelectionConfirmed === true;
  }

  /** Tipos habilitados por el Builder; la lista es inmutable. */
  get enabledDocuments(): readonly DocumentProfile[] {
    return this.options.enabledDocuments!;
  }

  /** Tipo de documento seleccionado para el intento actual. */
  get documentProfile(): DocumentProfile {
    return this.options.profile;
  }

  /** Indica si el servidor ya vinculó el número declarado. */
  get documentNumberDeclared(): boolean {
    return this.options.documentNumberDeclared === true;
  }

  /** Recibe el número declarado como string antes de iniciar; el servidor lo compara sin omitir controles. */
  setDocumentNumber(value: string): void {
    this.ensureAvailable();
    if (this.lifetime || !validDocumentNumber(value)) {
      throw new ScannerError(ScannerErrorCode.DocumentNumberRequired);
    }
    this.options.documentNumber = value;
  }

  /** Selecciona un DocumentProfile habilitado antes de iniciar; rechaza cambios después del QR. */
  selectDocument(profile: DocumentProfile): void {
    this.ensureAvailable();
    if (
      this.lifetime ||
      (this.documentSelectionConfirmed && profile !== this.options.profile) ||
      !this.enabledDocuments.includes(profile)
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    this.options.profile = profile;
  }

  /** Dibuja en HTMLCanvasElement el QR de un solo uso y devuelve su fecha de expiración. */
  async showPairing(canvas: HTMLCanvasElement): Promise<Date> {
    this.ensureAvailable();
    if (!this.options.pairingProvider || !this.options.mobileUrl) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    const grant = await this.options.pairingProvider(
      this.options.profile,
      this.options.pairingValidityMinutes ?? 15,
    );
    await renderPairing(canvas, this.options.mobileUrl, grant);
    this.emit(ScannerEventType.QrGenerated, { expiresAt: grant.expiresAt });
    return new Date(grant.expiresAt);
  }

  /** Estado actual del scanner en el navegador. */
  get state(): ScannerState {
    return this.machine.state;
  }

  /** Identificador ordinal del intento de verificación. */
  get attemptNumber(): number {
    return this.machine.attempt;
  }

  /** Lado o región que corresponde al paso actual. */
  get side(): CaptureSide {
    return this.machine.side;
  }

  /** Indica que el pasaporte se recibe como foto en el paso documental. */
  get requiresPassportPhoto(): boolean {
    return this.options.profile === DocumentProfile.Passport && this.machine.side === CaptureSide.Front;
  }

  /** Tamaño máximo del archivo original de pasaporte, en MB decimales. */
  readonly passportPhotoMaxMegabytes: number;

  /** Tokens de presentación de la interfaz del SDK. */
  get theme(): ScannerOptions['theme'] {
    return { ...this.options.theme };
  }

  /** Recibe un callback de ScannerEvent y devuelve una función para cancelar la suscripción. */
  on(listener: (event: ScannerEvent) => void): () => void {
    this.listeners.add(listener);
    return () => this.listeners.delete(listener);
  }

  /** Inicia o reanuda la sesión; PC muestra QR y móvil puede abrir la cámara. */
  async start(): Promise<void> {
    this.ensureAvailable();
    if (this.lifetime) {
      return;
    }
    const controller = new AbortController();
    this.lifetime = controller;
    this.machine.state = ScannerState.Starting;
    this.emit(ScannerEventType.State);
    try {
      this.machine.restore(await this.api.get(controller.signal));
      if (this.state === ScannerState.Closed) {
        this.stopResources();
        await this.restoreFailureNotice();
        this.emit(ScannerEventType.State);
        this.returnToApp();
        return;
      }
      if (this.state !== ScannerState.Processing) {
        if (!this.requiresPassportPhoto) {
          await this.options.documentCaptureValidator?.initialize?.(controller.signal);
        }
        if (!this.documentNumberDeclared && !this.options.documentNumber) {
          throw new ScannerError(ScannerErrorCode.DocumentNumberRequired);
        }
        await this.api.selectDocument(this.options.profile, controller.signal, this.options.documentNumber);
        delete this.options.documentNumber;
        this.options.documentNumberDeclared = true;
        this.options.documentSelectionConfirmed = true;
      }
      if (this.device !== DeviceKind.Mobile) {
        this.machine.state = ScannerState.Handoff;
        this.emit(ScannerEventType.State);
        void this.listen(controller.signal);
        return;
      }
      if (this.state !== ScannerState.Processing) {
        if (this.requiresPassportPhoto) {
          this.machine.state = ScannerState.Ready;
          this.emit(ScannerEventType.State);
        } else {
          await this.openCamera(controller.signal);
          this.machine.state = ScannerState.Ready;
          this.emit(ScannerEventType.CameraReady);
          this.startMonitor();
        }
      } else {
        this.emit(ScannerEventType.Processing);
      }
      void this.listen(controller.signal);
    } catch (error: unknown) {
      this.stopResources();
      this.report(error);
      throw error;
    }
  }

  /** Toma una foto manual para revisión. Solo prepara la carga si supera los controles de calidad. */
  async capture(side: CaptureSide = this.machine.side): Promise<void> {
    if (this.state === ScannerState.ActionRequired && !this.manualCaptureRetryEnabled) {
      throw new ScannerError(ScannerErrorCode.ManualCaptureRetryDisabled);
    }
    await this.captureFrame(side, CaptureMode.Manual);
  }

  /** Procesa una foto JPG o PNG del pasaporte y la envía por la misma carga autorizada. */
  async uploadPassportPhoto(photo: File): Promise<void> {
    this.ensureAvailable();
    if (this.device !== DeviceKind.Mobile) throw new ScannerError(ScannerErrorCode.MobileRequired);
    if (!this.requiresPassportPhoto) throw new ScannerError(ScannerErrorCode.UnsupportedDocumentType);
    await this.start();
    if (
      !this.requiresPassportPhoto ||
      ![ScannerState.Ready, ScannerState.ActionRequired, ScannerState.Error].includes(this.state)
    ) {
      throw new ScannerError(ScannerErrorCode.Busy);
    }
    await this.captureFrame(CaptureSide.Front, CaptureMode.Automatic, photo);
  }

  private async captureFrame(side: CaptureSide, mode: CaptureMode, photo?: File): Promise<void> {
    this.ensureAvailable();
    if (this.device !== DeviceKind.Mobile) {
      this.options.camera.stop();
      throw new ScannerError(ScannerErrorCode.MobileRequired);
    }
    if (this.busy || this.pending) {
      throw new ScannerError(ScannerErrorCode.Busy);
    }
    const signal = this.lifetime?.signal;
    if (!signal || this.state === ScannerState.Closed) {
      throw new ScannerError(ScannerErrorCode.CameraStopped);
    }
    if (
      !Object.values(CaptureSide).includes(side) ||
      (this.options.profile === DocumentProfile.Passport && side === CaptureSide.Back)
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    if (side === CaptureSide.Front && this.options.profile === DocumentProfile.Passport && !photo) {
      throw new ScannerError(ScannerErrorCode.PassportPhotoRequired);
    }
    const generation = this.generation;
    this.busy = true;
    this.automaticCaptureAllowed = false;
    this.machine.side = side;
    this.machine.state = ScannerState.Capturing;
    this.emit(ScannerEventType.State);
    try {
      await this.monitor.pause();
      if (photo) {
        const frame = await decodePassportPhoto(
          photo,
          this.passportPhotoMaxMegabytes * bytesPerMegabyte,
          signal,
        );
        const blob = await encodeFrame(frame, signal);
        signal.throwIfAborted();
        if (generation !== this.generation) return;
        this.pending = { blob, side, key: crypto.randomUUID() };
        await this.sendPending(signal);
        return;
      }

      this.ensureCameraHelp();
      await this.options.camera.setSide?.(side, signal);
      const frame = await this.options.camera.capture(signal, this.options.profile);
      const processed = await this.options.core.process(
        frame,
        side,
        this.options.profile,
        this.options.quality,
        signal,
        true,
      );
      if (generation !== this.generation || signal.aborted) {
        processed.frame.bytes.fill(0);
        return;
      }
      this.checkMrzCoverage(processed, side);
      this.emit(ScannerEventType.Quality, { quality: processed.quality });
      if (processed.quality.corners.length === 8) {
        this.emit(ScannerEventType.Detected, { quality: processed.quality });
      }
      if (processed.quality.code !== QualityCode.Accepted) {
        processed.frame.bytes.fill(0);
        this.machine.state = ScannerState.ActionRequired;
        this.automaticCaptureAllowed =
          !this.manualCaptureRetryEnabled || processed.quality.code === QualityCode.MrzIncomplete;
        this.emit(ScannerEventType.ActionRequired, { code: processed.quality.code, retryable: true });
        return;
      }
      const blob = await encodeFrame(processed.frame, signal);
      await this.options.documentCaptureValidator?.validate(blob, side, this.options.profile, signal);
      signal.throwIfAborted();
      if (generation !== this.generation) {
        return;
      }
      this.pending = { blob, side, key: crypto.randomUUID() };
      this.automaticCaptureAllowed = true;
      if (mode === CaptureMode.Automatic) {
        await this.sendPending(signal);
        return;
      }
      if (this.ui.showPhotoPreview !== false) {
        this.preview = URL.createObjectURL(blob);
      }
      this.machine.state = ScannerState.Preview;
      this.emit(ScannerEventType.State);
    } catch (error: unknown) {
      if (!signal.aborted) {
        if (error instanceof ScannerError && error.code === ScannerErrorCode.CameraHelpRequired) {
          this.stopResources();
        }
        this.report(error);
      }
      throw error;
    } finally {
      this.busy = false;
      this.startMonitor();
    }
  }

  /** Confirma la imagen revisada y solicita su carga autorizada al servidor. */
  async confirmCapture(): Promise<void> {
    this.ensureAvailable();
    if (this.device !== DeviceKind.Mobile) {
      throw new ScannerError(ScannerErrorCode.MobileRequired);
    }
    if (!this.pending || this.busy || !this.lifetime) {
      throw new ScannerError(ScannerErrorCode.Busy);
    }
    this.busy = true;
    try {
      await this.sendPending(this.lifetime.signal);
    } catch (error: unknown) {
      this.report(error);
      throw error;
    } finally {
      this.busy = false;
    }
  }

  /** Descarta la vista previa y permite repetir la captura del mismo lado. */
  retake(): void {
    this.ensureAvailable();
    if (!this.manualCaptureRetryEnabled) {
      throw new ScannerError(ScannerErrorCode.ManualCaptureRetryDisabled);
    }
    if (this.busy) {
      throw new ScannerError(ScannerErrorCode.Busy);
    }
    this.clearPending();
    this.machine.state = ScannerState.Ready;
    this.automaticCaptureAllowed = true;
    this.emit(ScannerEventType.State);
    this.startMonitor();
  }

  /** Reintenta la operación permitida por el estado actual conservando la idempotencia. */
  async retry(): Promise<void> {
    this.ensureAvailable();
    if (this.state === ScannerState.Error && !this.lifetime && !this.pending) {
      await this.start();
      return;
    }
    if (this.device !== DeviceKind.Mobile) {
      throw new ScannerError(ScannerErrorCode.MobileRequired);
    }
    if (this.busy) {
      throw new ScannerError(ScannerErrorCode.Busy);
    }
    if (!this.pending) {
      if (this.requiresPassportPhoto) {
        this.machine.state = ScannerState.Ready;
        this.emit(ScannerEventType.State);
        return;
      }
      const signal = this.lifetime?.signal;
      if (
        signal &&
        (this.captureErrorCode === ScannerErrorCode.ImageReused ||
          (this.side !== CaptureSide.Face &&
            this.captureMode === CaptureMode.Automatic &&
            this.options.camera.sample))
      ) {
        await this.openCamera(signal);
        this.machine.state = ScannerState.Ready;
        this.automaticCaptureAllowed = true;
        this.emit(ScannerEventType.CameraReady);
        this.startMonitor();
        return;
      }
      await this.capture();
      return;
    }
    const signal = this.lifetime?.signal;
    if (!signal) {
      throw new ScannerError(ScannerErrorCode.CameraStopped);
    }
    this.busy = true;
    try {
      await this.sendPending(signal);
    } catch (error: unknown) {
      this.report(error);
      throw error;
    } finally {
      this.busy = false;
    }
  }

  /** Abre un nuevo intento de documento dentro de la sesión confirmada por el servidor. */
  async retryDocument(): Promise<void> {
    this.ensureAvailable();
    if (this.busy) {
      throw new ScannerError(ScannerErrorCode.Busy);
    }
    this.busy = true;
    try {
      const signal = AbortSignal.timeout(15_000);
      if (!this.documentRetry) {
        const current = await this.api.get(signal);
        if (current.status !== SessionStatus.DocumentRetryRequired) {
          throw new ScannerError(ScannerErrorCode.InvalidResponse);
        }
        this.documentRetry = { version: current.version, key: crypto.randomUUID() };
      }
      const result = await this.api.retryDocument(this.documentRetry.version, this.documentRetry.key, signal);
      if (this.disposed) return;
      this.documentRetry = undefined;
      this.stopResources();
      this.machine.restore(result);
      this.machine.state = ScannerState.Idle;
      this.emit(ScannerEventType.DocumentRestarted);
    } finally {
      this.busy = false;
    }
  }

  /** Solicita cancelar la sesión y libera la cámara. */
  async cancel(): Promise<void> {
    this.ensureAvailable();
    this.stopResources();
    const signal = AbortSignal.timeout(15_000);
    try {
      const current = await this.api.get(signal);
      const result = await this.api.cancel(current.version, crypto.randomUUID(), signal);
      this.machine.restore(result);
      this.machine.state = ScannerState.Closed;
      this.emit(ScannerEventType.State);
    } catch (error: unknown) {
      this.report(error);
      throw error;
    }
  }

  /** Actualiza la credencial temporal y reinicia la conexión del scanner. */
  async setSessionToken(token: string): Promise<void> {
    this.ensureAvailable();
    if (!/^[A-Fa-f0-9]{64}$/.test(token)) {
      throw new ScannerError(ScannerErrorCode.InvalidConfiguration);
    }
    this.stopResources();
    this.api.setToken(token);
    this.options.documentCaptureValidator?.setSessionToken?.(token);
    await this.start();
  }

  /** Libera cámara, buffers, listeners y tareas; no completa la sesión en el servidor. */
  dispose(): void {
    if (this.disposed) {
      return;
    }
    this.disposed = true;
    this.stopResources();
    delete this.options.documentNumber;
    this.options.core.dispose();
    this.api.setToken('');
    this.machine.state = ScannerState.Disposed;
    this.listeners.clear();
    this.captureFeedbackListeners.clear();
  }

  private async sendPending(signal: AbortSignal): Promise<void> {
    const pending = this.pending;
    if (!pending) {
      return;
    }
    this.machine.state = ScannerState.Uploading;
    this.emit(ScannerEventType.State);
    pending.grant ??= await this.api.authorize(pending.side, pending.blob, pending.key, signal);
    if (Date.parse(pending.grant.expiresAt) <= Date.now()) {
      this.clearPending();
      this.machine.state = ScannerState.ActionRequired;
      throw new ScannerError(ScannerErrorCode.UploadExpired, true);
    }
    await this.api.upload(pending.grant, pending.blob, signal);
    if (this.pending !== pending || signal.aborted) {
      return;
    }
    this.submittedSide = pending.side;
    this.clearPending(true);
    this.options.camera.stop();
    this.cameraOpen = false;
    this.machine.state = ScannerState.Processing;
    this.emit(ScannerEventType.Captured, { side: pending.side });
    this.emit(ScannerEventType.Processing);
    clearTimeout(this.refreshTimer);
    this.refreshTimer = setTimeout(() => {
      void this.refreshStatus(signal);
    }, 1000);
  }

  private async listen(signal: AbortSignal): Promise<void> {
    let failures = 0;
    while (!signal.aborted) {
      try {
        await this.api.events(this.machine.cursor, (event) => this.apply(event), signal);
        await this.refreshStatus(signal);
        failures = 0;
      } catch (error: unknown) {
        if (signal.aborted) {
          return;
        }
        if (error instanceof ScannerError && !error.retryable) {
          this.report(error);
          this.stopResources();
          return;
        }
        if (++failures >= 6) {
          this.report(new ScannerError(ScannerErrorCode.Network, true));
          this.stopResources();
          return;
        }
      }
      try {
        await new Promise<void>((resolve, reject) => {
          const done = (): void => {
            signal.removeEventListener('abort', abort);
            resolve();
          };

          const timer = setTimeout(done, Math.min(10_000, 500 * 2 ** failures) + Math.random() * 200);

          const abort = (): void => {
            clearTimeout(timer);
            reject(new DOMException('Aborted', 'AbortError'));
          };

          signal.addEventListener('abort', abort, { once: true });
        });
      } catch {
        return;
      }
    }
  }

  private apply(event: Progress): void {
    if (event.sequence <= this.machine.cursor) return;
    if (validationStage(event.eventType)) {
      this.machine.cursor = event.sequence;
      if (event.attemptNumber === this.machine.attempt) {
        this.publishValidationNotice(event);
      }
      return;
    }
    if (!this.machine.apply(event)) return;
    if (this.machine.state === ScannerState.ActionRequired) {
      this.submittedSide = undefined;
      this.monitor.stop();
      this.generation++;
      this.clearPending();
      this.emit(ScannerEventType.ActionRequired, { progress: event, retryable: true });
    } else {
      if (this.machine.state === ScannerState.Processing) this.monitor.stop();
      this.emit(ScannerEventType.Processing, { progress: event });
    }
    if (this.machine.state === ScannerState.Closed) {
      this.stopResources();
    }
    // Event payloads deliberately omit final status. Read authoritative snapshot before final UI events.
    if (this.lifetime && !this.busy) {
      void this.refreshStatus(this.lifetime.signal);
    }
  }

  private publishValidationNotice(event: Progress): void {
    this.latestValidationProgress = Object.freeze({ ...event });
    if (
      event.reason &&
      (event.eventType === ValidationStage.CompanyRejected ||
        event.eventType === ValidationStage.FaceRejected ||
        event.eventType === ValidationStage.CompanyUnavailable)
    ) {
      this.failureAttempt = event.attemptNumber;
    }
    this.emit(ScannerEventType.ValidationProgress, { progress: event });
  }

  private async restoreFailureNotice(): Promise<void> {
    if (
      (this.sessionStatus !== SessionStatus.DocumentRetryRequired &&
        this.sessionStatus !== SessionStatus.Rejected) ||
      this.failureAttempt === this.attemptNumber
    ) {
      return;
    }
    const found = new AbortController();
    try {
      await this.api.events(
        0,
        (event) => {
          if (
            !this.disposed &&
            event.attemptNumber === this.attemptNumber &&
            event.reason &&
            (event.eventType === ValidationStage.CompanyRejected ||
              event.eventType === ValidationStage.FaceRejected ||
              event.eventType === ValidationStage.CompanyUnavailable)
          ) {
            this.publishValidationNotice(event);
            found.abort();
          }
        },
        AbortSignal.any([found.signal, AbortSignal.timeout(1500)]),
      );
    } catch {
      // The session can still be retried when its diagnostic event cannot be recovered.
    }
  }

  private async refreshStatus(signal: AbortSignal): Promise<void> {
    if (signal.aborted) return;
    if (this.refreshing || Date.now() < this.nextRefresh) {
      clearTimeout(this.refreshTimer);
      this.refreshTimer = setTimeout(() => {
        void this.refreshStatus(signal);
      }, 1000);
      return;
    }
    this.refreshing = true;
    this.nextRefresh = Date.now() + 1000;
    try {
      const snapshot = await this.api.get(signal);
      if (signal.aborted || snapshot.version < this.machine.version) {
        return;
      }
      const nextSide = pendingCaptureSide[snapshot.status];
      // Storage can confirm the upload before ingestion advances the session.
      // A pending snapshot for the same side must not trigger another capture.
      if (nextSide !== undefined && nextSide === this.submittedSide) return;

      if (!this.busy && !this.pending && this.device === DeviceKind.Mobile && nextSide !== undefined) {
        this.submittedSide = undefined;
        this.clearPending();
        this.machine.restore(snapshot);
        if (this.requiresPassportPhoto) {
          this.machine.state = ScannerState.Ready;
          this.emit(ScannerEventType.State);
        } else {
          await this.openCamera(signal);
          await this.options.camera.setSide?.(this.machine.side, signal);
          this.machine.state = ScannerState.Ready;
          this.emit(ScannerEventType.CameraReady);
          this.startMonitor();
        }
      } else if (!this.busy && !this.pending) {
        this.machine.snapshot = snapshot;
        if (
          snapshot.status === SessionStatus.DocumentValidating &&
          this.machine.state === ScannerState.Processing
        ) {
          this.emit(ScannerEventType.Processing);
        }
      }
      if (
        [
          SessionStatus.DocumentRetryRequired,
          SessionStatus.Completed,
          SessionStatus.Rejected,
          SessionStatus.Review,
          SessionStatus.Cancelled,
          SessionStatus.Expired,
        ].includes(snapshot.status)
      ) {
        this.machine.restore(snapshot);
        this.stopResources();
        await this.restoreFailureNotice();
        let event = ScannerEventType.State;
        if (snapshot.status === SessionStatus.Completed) {
          event = ScannerEventType.Completed;
        }
        if (snapshot.status === SessionStatus.Rejected) {
          event = ScannerEventType.Rejected;
        }
        this.emit(event);
        this.returnToApp();
      }
    } catch (error) {
      if (error instanceof ScannerError && error.code === ScannerErrorCode.CameraHelpRequired) {
        this.stopResources();
        this.report(error);
      }
      /* SSE/reconnect reports authentication and network failures; no payload logging. */
    } finally {
      this.refreshing = false;
      if (!signal.aborted && this.machine.state === ScannerState.Processing) {
        clearTimeout(this.refreshTimer);
        this.refreshTimer = setTimeout(() => {
          void this.refreshStatus(signal);
        }, 1500);
      }
    }
  }

  private ensureCameraHelp(): void {
    if (!this.useDefaultUi && this.captureFeedbackListeners.size === 0) {
      throw new ScannerError(ScannerErrorCode.CameraHelpRequired);
    }
  }

  private async openCamera(signal: AbortSignal): Promise<void> {
    this.ensureCameraHelp();
    if (this.cameraOpen) return;
    await this.options.camera.start(signal);
    this.cameraOpen = true;
  }

  private startMonitor(): void {
    if (
      this.requiresPassportPhoto ||
      !this.options.camera.sample ||
      this.busy ||
      this.pending ||
      !this.lifetime ||
      this.machine.side === CaptureSide.Face ||
      ![ScannerState.Ready, ScannerState.ActionRequired].includes(this.state)
    )
      return;
    this.monitor.start(
      (signal, profile) => this.options.camera.sample!(signal, profile),
      async (frame, signal) => {
        const result = await this.options.core.process(
          frame,
          this.machine.side,
          this.options.profile,
          this.options.quality,
          signal,
        );
        this.checkMrzCoverage(result, this.machine.side);
        result.frame.bytes.fill(0);
        return result.quality;
      },
      this.options.profile,
      (quality) => this.emit(ScannerEventType.Guidance, { quality }),
      this.automaticCaptureAllowed && this.captureMode === CaptureMode.Automatic
        ? () => {
            void this.captureFrame(this.machine.side, CaptureMode.Automatic).catch(() => undefined);
          }
        : undefined,
      this.options.automaticCaptureDelayMs,
      this.options.camera.focusDocument
        ? (point, signal) => this.options.camera.focusDocument!(point, this.options.profile, signal)
        : undefined,
      this.machine.side === CaptureSide.Back ? 0.67 : 0.5,
    );
  }

  private checkMrzCoverage(result: ProcessedFrame, side: CaptureSide): void {
    if (result.quality.code !== QualityCode.Accepted) return;

    const missingIdLines =
      side === CaptureSide.Back && this.options.requireBackTd1Lines && !hasTd1LineCoverage(result.frame);
    if (missingIdLines) {
      result.quality = { ...result.quality, code: QualityCode.MrzIncomplete };
    }
  }

  private clearPending(keepPreview = false): void {
    this.pending = undefined;
    if (keepPreview) return;
    if (this.preview) {
      URL.revokeObjectURL(this.preview);
    }
    this.preview = undefined;
  }

  private stopResources(): void {
    this.monitor.stop();
    this.lastCaptureQuality = undefined;
    clearTimeout(this.refreshTimer);
    this.generation++;
    this.lifetime?.abort();
    this.lifetime = undefined;
    this.options.camera.stop();
    this.cameraOpen = false;
    this.submittedSide = undefined;
    this.clearPending();
  }

  private ensureAvailable(): void {
    if (this.disposed) {
      throw new ScannerError(ScannerErrorCode.Disposed);
    }
  }

  private report(error: unknown): void {
    const failure = error instanceof ScannerError ? error : new ScannerError(ScannerErrorCode.Network, true);
    if (failure.code === ScannerErrorCode.ImageReused) {
      this.clearPending();
    }
    this.machine.state = ScannerState.Error;
    this.emit(ScannerEventType.Error, {
      code: failure.code,
      retryable: failure.retryable,
      ...(failure.serverCode ? { serverCode: failure.serverCode } : {}),
    });
  }

  private emit(type: ScannerEventType, data: Partial<ScannerEvent> = {}): void {
    if (type === ScannerEventType.Error) {
      this.captureErrorCode =
        Object.values(ScannerErrorCode).find((code) => code === data.code) ?? ScannerErrorCode.Network;
    } else if (
      [
        ScannerState.Starting,
        ScannerState.Ready,
        ScannerState.Idle,
        ScannerState.Capturing,
        ScannerState.Closed,
      ].includes(this.state)
    ) {
      this.captureErrorCode = undefined;
    }
    if (data.quality) {
      this.lastCaptureQuality = {
        code: data.quality.code,
        outline: Object.freeze([...(data.quality.normalizedCorners ?? [])]),
      };
    } else if (
      [ScannerEventType.CameraReady, ScannerEventType.DocumentRestarted, ScannerEventType.Error].includes(
        type,
      ) ||
      this.state === ScannerState.Capturing ||
      this.state === ScannerState.Processing ||
      this.state === ScannerState.Uploading ||
      this.state === ScannerState.Closed
    ) {
      this.lastCaptureQuality = undefined;
    }
    const event: ScannerEvent = {
      type,
      state: this.machine.state,
      side: this.machine.side,
      attempt: this.machine.attempt,
      retryable: false,
      ...data,
    };
    for (const listener of this.listeners) {
      try {
        listener(event);
      } catch {
        /* Subscriber errors must not leak images or interrupt cleanup. */
      }
    }
  }
}
