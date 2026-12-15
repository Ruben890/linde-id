import { resolveScannerProblem, type ScannerProblem } from '../localization/scanner-problem.js';
import { captureInstructionKey, captureQualityKey, CaptureMode } from '../capture/capture-feedback.js';
import { documentViewportRatio } from '../capture/document-viewport.js';
import { documentFailureMessage } from '../localization/document-failure-message.js';
import { defaultPassportPhotoMaxMegabytes } from '../configuration/passport-photo.js';
import { DocumentFailureReason } from '../contracts/document-failure-reason.js';
import { currentValidationStage, currentValidationNotice } from './selectors/validation-stage.js';
import { ValidationStage, validationStage, type ValidationNotice } from '../contracts/validation-stage.js';
import { defaultScannerTexts, type ScannerTexts } from '../configuration/scanner-texts.js';
import type { LindeIdScanner } from '../scanner/linde-id-scanner.js';
import {
  CaptureSide,
  DocumentProfile,
  ScannerState,
  QualityCode,
  ScannerEventType,
  SessionStatus,
  type ScannerEvent,
} from '../contracts/types.js';
import { scannerErrorCode, ScannerErrorCode, scannerServerErrorCode } from '../contracts/errors.js';
import { DeviceKind } from '../device/device-detector.js';
import { ViewStage } from './view-stage.js';

/** Modelo de presentación del UI Kit, utilizable en pantallas personalizadas. */
export class ScannerViewModel {
  /** Textos efectivos del flujo, incluidos idioma y reemplazos del integrador. */
  texts: ScannerTexts = defaultScannerTexts;
  /** Etapa actual de la vista o de la validación. */
  stage = ViewStage.Welcome;
  /** Estado actual del scanner en el navegador. */
  state = ScannerState.Idle;
  /** Lado o región que corresponde al paso actual. */
  side = CaptureSide.Front;
  /** Indica que el tipo documental quedó confirmado. */
  selectionConfirmed = false;
  private number: string | undefined;
  /** Perfil documental seleccionado en la interfaz. */
  selected = DocumentProfile.NationalId;
  /** Mensaje localizado de estado o ayuda para el usuario. */
  message = '';
  /** Última indicación de calidad de la cámara. */
  guidance: QualityCode | undefined;
  /** Cuatro esquinas en coordenadas normalizadas o una lista vacía. */
  outline: readonly number[] = [];
  private captureFailure = '';
  /** Mensaje de error listo para presentar al usuario. */
  error = '';
  private operationProblem: ScannerProblem | undefined;
  /** Indica si una acción de la interfaz está en curso. */
  working = false;
  /** Fecha de vencimiento del QR mostrado. */
  qrExpires: Date | undefined;
  /** Historial visible de avisos de validación. */
  validationNotices: ValidationNotice[] = [];
  /** Indica que la comprobación tarda más de lo previsto. */
  validationWaiting = false;
  private validationActivity = Date.now();
  private validationAttempt = 1;
  private scanner: LindeIdScanner | undefined;

  private changed: () => void = () => undefined;

  private detach: (() => void) | undefined;

  /** Conecta el scanner y la actualización de la vista. */
  connect(scanner: LindeIdScanner | undefined, changed: () => void): void {
    this.detach?.();
    this.scanner = scanner;
    this.state = ScannerState.Idle;
    this.stage = ViewStage.Welcome;
    this.error = '';
    this.operationProblem = undefined;
    this.validationNotices = [];
    this.captureFailure = '';
    this.guidance = undefined;
    this.outline = [];
    this.changed = changed;
    if (scanner) {
      this.selected = scanner.documentProfile;
      this.selectionConfirmed = scanner.documentSelectionConfirmed;
      if (this.selectionConfirmed) {
        this.stage = scanner.documentNumberDeclared ? ViewStage.Guide : ViewStage.DocumentNumber;
      }
      this.detach = scanner.on((event) => this.update(event));
      if (scanner.state !== ScannerState.Idle) {
        this.update({
          type: ScannerEventType.State,
          state: scanner.state,
          side: scanner.side,
          attempt: scanner.attemptNumber,
          retryable: false,
        });
      }
    }
    this.changed();
  }

  /** Retira la suscripción y limpia el número transitorio del formulario. */
  disconnect(): void {
    this.detach?.();
    this.detach = undefined;
    this.number = undefined;
  }

  /** Indica si hay una operación en curso. */
  get busy(): boolean {
    return (
      this.working ||
      [ScannerState.Starting, ScannerState.Capturing, ScannerState.Uploading, ScannerState.Disposed].includes(
        this.state,
      )
    );
  }

  /** Indica que la foto se está subiendo o comprobando. */
  get awaitingPhoto(): boolean {
    return this.state === ScannerState.Uploading || this.state === ScannerState.Processing;
  }

  /** Título localizado de la revisión de la foto. */
  get reviewTitle(): string {
    return this.awaitingPhoto ? this.texts.photoPendingTitle : this.texts.reviewTitle;
  }

  /** Instrucción localizada de la revisión. */
  get reviewDescription(): string {
    return this.awaitingPhoto ? this.texts.photoPendingDescription : this.texts.reviewDescription;
  }

  /** Descripción accesible de la foto en revisión. */
  get reviewImageAlt(): string {
    return this.awaitingPhoto ? this.texts.pendingPhotoAlt : this.texts.previewAlt;
  }

  /** Mensaje localizado del estado de revisión. */
  get reviewMessage(): string {
    if (this.state === ScannerState.Uploading) return this.texts.uploading;
    if (this.state === ScannerState.Processing) return this.texts.checkingPhoto;
    return this.message;
  }

  /** Perfiles disponibles para la sesión. */
  get enabledDocuments(): readonly DocumentProfile[] {
    return this.scanner?.enabledDocuments ?? [DocumentProfile.NationalId];
  }

  /** Color efectivo del marco según el estado de calidad. */
  get guideColor(): string {
    if (this.capturing) return 'var(--scanner-on-camera)';
    if (this.error || this.captureFailure) return 'var(--scanner-error)';
    if (this.outline.length !== 8 || this.guidance === undefined) return 'var(--scanner-on-camera)';
    if (this.guidance === QualityCode.Accepted) return 'var(--scanner-primary)';
    return 'var(--scanner-error)';
  }

  /** Indica si el scanner está preparando una captura. */
  get capturing(): boolean {
    return this.state === ScannerState.Capturing;
  }

  /** Indica si se permite repetir la foto. */
  get canRetakePhoto(): boolean {
    return this.scanner?.manualCaptureRetryEnabled === true;
  }

  /** Indica si corresponde mostrar la acción de captura. */
  get showCaptureButton(): boolean {
    return (
      this.side === CaptureSide.Face ||
      this.scanner?.captureMode === CaptureMode.Manual ||
      (this.canRetakePhoto && (this.state === ScannerState.ActionRequired || Boolean(this.captureFailure)))
    );
  }

  /** Etiqueta del botón de foto según el estado. */
  get captureButtonLabel(): string {
    if (this.capturing) return this.texts.preparingPhoto;
    if (this.error || this.captureFailure) return this.texts.retryCapture;
    return this.texts.takePhoto;
  }

  /** Mensaje destinado al aviso general de la pantalla. */
  get globalError(): string {
    return this.stage === ViewStage.Camera || (this.stage === ViewStage.Guide && this.showPassportPhotoUpload)
      ? ''
      : this.error;
  }

  /** Indica si el diseño muestra el código técnico de los fallos. */
  get showErrorCode(): boolean {
    return this.scanner?.ui.showErrorCode !== false;
  }

  /** Indica si se debe presentar la pantalla única de error. */
  get showsErrorScreen(): boolean {
    return (
      this.canRetryDocument ||
      this.state === ScannerState.Error ||
      this.scanner?.sessionStatus === SessionStatus.Rejected ||
      this.scanner?.sessionStatus === SessionStatus.Expired ||
      (this.stage === ViewStage.Loading && this.validationStopped)
    );
  }

  /** Motivo localizado que se presenta debajo de la ilustración de error. */
  get screenProblem(): ScannerProblem {
    return (
      this.currentProblem ??
      this.validationProblem ??
      resolveScannerProblem(
        this.scanner?.sessionStatus === SessionStatus.Expired
          ? ScannerErrorCode.SessionExpired
          : DocumentFailureReason.ValidationUnavailable,
        this.texts,
      )
    );
  }

  /** Reintenta el documento o pide una sesión nueva si la actual terminó. */
  async retryFromError(requestNewSession?: () => void | Promise<void>): Promise<void> {
    if (
      this.canRetryDocument ||
      (this.stage === ViewStage.Loading && this.validationStopped && this.state !== ScannerState.Error)
    ) {
      await this.retryDocument();
      return;
    }
    const status = this.scanner?.sessionStatus;
    if (
      !this.scanner ||
      status === SessionStatus.Rejected ||
      status === SessionStatus.Expired ||
      this.currentProblem?.messageKey === 'accessExpired'
    ) {
      if (!requestNewSession) {
        this.operationProblem = undefined;
        this.error = this.texts.newVerificationRequiredHint;
        this.changed();
        return;
      }
      this.working = true;
      this.changed();
      try {
        await requestNewSession();
      } catch {
        this.error = this.texts.newVerificationRequiredHint;
      } finally {
        this.working = false;
        this.changed();
      }
      return;
    }
    await this.retry();
  }

  /** Motivo de validación y texto traducido para una pantalla personalizada. */
  get validationProblem(): ScannerProblem | undefined {
    const reason = currentValidationNotice(this.validationNotices, this.selected)?.reason;
    return reason ? resolveScannerProblem(reason, this.texts) : undefined;
  }

  /** Error operativo actual, si se dispone de un código. */
  get currentProblem(): ScannerProblem | undefined {
    return this.error ? this.operationProblem : undefined;
  }

  /** Última etapa visible de comprobación documental. */
  get validationStage(): ValidationStage | undefined {
    return currentValidationStage(this.validationNotices, this.selected);
  }

  /** Indica que el tipo documental fue rechazado. */
  get isDocumentInvalid(): boolean {
    const notice = currentValidationNotice(this.validationNotices, this.selected);
    return (
      notice?.stage === ValidationStage.CompanyRejected &&
      notice.reason === DocumentFailureReason.DocumentTypeMismatch
    );
  }

  /** Indica que el resultado interrumpió el avance. */
  get validationStopped(): boolean {
    const stage = this.validationStage;
    return (
      this.state === ScannerState.Error ||
      stage === ValidationStage.CompanyRejected ||
      stage === ValidationStage.FaceRejected ||
      stage === ValidationStage.CompanyUnavailable
    );
  }

  /** Indica si la interfaz puede mostrar la preparación facial. */
  get canPrepareLiveness(): boolean {
    return (
      this.scanner?.sessionStatus === SessionStatus.DocumentValidating &&
      this.validationStage === ValidationStage.CompanyMatched
    );
  }

  /** Resuelve el texto de una etapa y su motivo. */
  validationLabel(stage: ValidationStage, reason?: DocumentFailureReason | null): string {
    if (
      stage === ValidationStage.CompanyRejected ||
      stage === ValidationStage.CompanyUnavailable ||
      stage === ValidationStage.FaceRejected
    ) {
      const detail = documentFailureMessage(reason, this.texts, this.selected);
      if (detail) return detail;
    }
    const labels: Record<ValidationStage, string> = {
      [ValidationStage.Received]: this.texts.validationReceived,
      [ValidationStage.CompanyPending]: this.texts.validationCompanyPending,
      [ValidationStage.CompanyMatched]: this.texts.validationCompanyMatched,
      [ValidationStage.CompanyRejected]: this.texts.validationCompanyRejected,
      [ValidationStage.CompanyUnavailable]: this.texts.validationCompanyUnavailable,
      [ValidationStage.FaceRejected]: this.texts.livenessFaceMismatch,
    };
    return labels[stage];
  }

  /** Resuelve el nombre visible del lado de la captura. */
  validationSide(side: CaptureSide | null): string {
    if (side === CaptureSide.Back) return this.texts.validationBack;
    if (side === CaptureSide.Front) return this.texts.validationFront;
    return '';
  }

  /** Actualiza el aviso cuando la comprobación supera el tiempo esperado. */
  checkValidationWait = (): void => {
    const waiting = Date.now() - this.validationActivity >= 30000;
    if (waiting !== this.validationWaiting) {
      this.validationWaiting = waiting;
      this.changed();
    }
  };

  /** Abre las instrucciones previas al paso facial. */
  prepareLiveness = (): void => {
    if (!this.canPrepareLiveness) return;
    this.stage = ViewStage.Liveness;
    this.changed();
  };

  /** Vuelve a la pantalla de comprobación documental. */
  backToValidation = (): void => {
    this.stage = ViewStage.Loading;
    this.changed();
  };

  /** Título localizado de la comprobación documental. */
  get validationTitle(): string {
    if (this.validationStopped) return this.texts.validationStoppedTitle;
    if (this.canPrepareLiveness) return this.texts.validationMatchedTitle;
    return this.selected === DocumentProfile.Passport
      ? this.texts.validatingPassport
      : this.texts.validatingNationalId;
  }

  /** Mensaje localizado del resultado o avance documental. */
  get validationMessage(): string {
    const notice = currentValidationNotice(this.validationNotices, this.selected);
    if (notice) return this.validationLabel(notice.stage, notice.reason);
    if (this.validationStage === ValidationStage.CompanyRejected) return this.texts.validationCompanyRejected;
    if (this.validationStopped) return this.texts.validationUnavailableHint;
    if (this.validationStage) return this.validationLabel(this.validationStage);
    return this.state === ScannerState.Uploading ? this.texts.uploading : this.texts.validatingHint;
  }

  /** Indica si el servidor permite reintentar el documento. */
  get canRetryDocument(): boolean {
    return this.scanner?.sessionStatus === SessionStatus.DocumentRetryRequired;
  }

  /** Título localizado de la pantalla de cierre. */
  get closedTitle(): string {
    if (this.canRetryDocument) {
      return this.isDocumentInvalid
        ? this.texts.validationInvalidDocument
        : this.texts.validationStoppedTitle;
    }
    if (this.scanner?.sessionStatus === SessionStatus.Completed) return this.texts.successTitle;
    if (this.scanner?.sessionStatus === SessionStatus.Rejected) return this.texts.rejectedTitle;
    return this.texts.closedTitle;
  }

  /** Descripción localizada del resultado final. */
  get closedDescription(): string {
    if (this.canRetryDocument) {
      const reason = currentValidationNotice(this.validationNotices, this.selected)?.reason;
      return (
        documentFailureMessage(reason, this.texts, this.selected) ||
        this.captureFailure ||
        this.texts.retryDocumentHint
      );
    }
    if (this.captureFailure) return this.captureFailure;
    if (this.scanner?.sessionStatus === SessionStatus.Completed) return this.texts.successDescription;
    if (this.scanner?.sessionStatus === SessionStatus.Rejected) return this.texts.rejectedDescription;
    return this.texts.closedDescription;
  }

  /** Relación entre ancho y alto del área de captura. */
  get viewportRatio(): number {
    return documentViewportRatio(this.selected, this.side);
  }

  /** Texto del encuadre para la ayuda debajo de la cámara. */
  get guidanceText(): string {
    if (this.captureFailure) return this.captureFailure;
    return this.texts[
      captureQualityKey(
        this.selected,
        this.side,
        this.guidance,
        this.scanner?.captureMode ?? CaptureMode.Automatic,
      )
    ];
  }

  /** Indica si el paso actual captura la página de datos. */
  get isPassportPage(): boolean {
    return this.selected === DocumentProfile.Passport && this.side !== CaptureSide.Face;
  }

  /** Instrucción inicial para la captura actual. */
  get captureHint(): string {
    return this.texts[
      captureInstructionKey(this.selected, this.side, this.scanner?.captureMode ?? CaptureMode.Automatic)
    ];
  }

  /** Indicación predeterminada de encuadre. */
  get frameHint(): string {
    return this.isPassportPage ? this.texts.passportFrameHint : this.texts.documentGuide;
  }

  private get croppedHint(): string {
    return this.isPassportPage ? this.texts.passportCropped : this.texts.qualityCropped;
  }

  /** Título de captura para el perfil y lado actuales. */
  get title(): string {
    if (this.side === CaptureSide.Face) {
      return this.texts.faceTitle;
    }
    if (this.selected === DocumentProfile.Passport) {
      return this.texts.passportTitle;
    }
    if (this.side === CaptureSide.Back) {
      return this.texts.backTitle;
    }
    return this.texts.frontTitle;
  }

  /** Abre la selección del tipo de documento. */
  next = (): void => {
    this.stage = ViewStage.Document;
    this.changed();
  };

  /** Vuelve a la bienvenida del scanner. */
  back = (): void => {
    this.stage = ViewStage.Welcome;
    this.changed();
  };

  /** Selecciona un perfil permitido antes de capturar. */
  select = (profile: DocumentProfile): void => {
    if (!this.enabledDocuments.includes(profile)) return;
    this.number = undefined;
    this.selected = profile;
    this.changed();
  };

  /** Abre el formulario del número documental. */
  guide = (): void => {
    this.stage = ViewStage.DocumentNumber;
    this.changed();
  };

  /** Recibe el número del formulario y abre las instrucciones. */
  declareNumber = (value: string): void => {
    this.number = value;
    this.stage = ViewStage.Guide;
    this.changed();
  };

  /** Abre la cámara o el flujo de continuidad del documento seleccionado. */
  start = async (): Promise<void> => {
    await this.run(async (scanner) => {
      scanner.selectDocument(this.selected);
      if (this.number !== undefined) scanner.setDocumentNumber(this.number);
      await scanner.start();
      this.number = undefined;
    });
  };

  /** Disponible en el paso documental móvil del pasaporte. */
  get showPassportPhotoUpload(): boolean {
    return this.selected === DocumentProfile.Passport && this.scanner?.device === DeviceKind.Mobile;
  }

  /** Recupera el progreso de una sesión con pasaporte ya declarado. */
  resumePassport = async (): Promise<void> => {
    if (
      this.showPassportPhotoUpload &&
      this.scanner?.documentSelectionConfirmed &&
      this.scanner.documentNumberDeclared &&
      this.state === ScannerState.Idle
    ) {
      await this.run((scanner) => scanner.start());
    }
  };

  /** Ayuda del selector de fotos, incluida la razón de un rechazo de calidad. */
  get passportPhotoMessage(): string {
    return this.error || this.captureFailure || this.texts.passportPhotoHint;
  }

  /** Muestra el límite que aplica el mismo scanner al recibir la foto. */
  get passportPhotoSizeHint(): string {
    const size = this.scanner?.passportPhotoMaxMegabytes ?? defaultPassportPhotoMaxMegabytes;
    return this.texts.passportPhotoSizeLimit.replace('{size}', String(size));
  }

  /** Envía el archivo de la cámara nativa o del selector al mismo flujo documental. */
  uploadPassportPhoto = async (photo: File): Promise<void> => {
    await this.run(async (scanner) => {
      if (!scanner.documentSelectionConfirmed) scanner.selectDocument(this.selected);
      if (!scanner.documentNumberDeclared && this.number !== undefined)
        scanner.setDocumentNumber(this.number);
      await scanner.uploadPassportPhoto(photo);
      if (scanner.documentSelectionConfirmed) this.number = undefined;
    });
  };

  /** Obtiene la captura para el paso actual; el SDK aplica sus controles antes de subir. */
  capture = async (): Promise<void> => {
    await this.run((scanner) => scanner.capture());
  };

  /** Confirma la foto mostrada en revisión para subirla. */
  confirm = async (): Promise<void> => {
    await this.run((scanner) => scanner.confirmCapture());
  };

  /** Libera la vista previa y vuelve a la cámara. */
  retake = (): void => {
    this.error = '';
    this.scanner?.retake();
    this.stage = ViewStage.Camera;
    this.changed();
  };

  /** Solicita cancelar la verificación. */
  cancel = async (): Promise<void> => {
    await this.run((scanner) => scanner.cancel());
  };

  /** Abre un nuevo intento documental con la misma sesión. */
  retryDocument = async (): Promise<void> => {
    await this.run((scanner) => scanner.retryDocument());
  };

  /** Reintenta la operación correspondiente al estado del scanner. */
  retry = async (): Promise<void> => {
    await this.run(async (scanner) => {
      if (scanner.state === ScannerState.Error) {
        await scanner.retry();
      } else {
        await scanner.start();
      }
    });
  };

  /** Genera y muestra un QR de continuación en el lienzo indicado. */
  async pairing(canvas: HTMLCanvasElement): Promise<void> {
    await this.run(async (scanner) => {
      this.qrExpires = await scanner.showPairing(canvas);
    });
  }

  private async run(operation: (scanner: LindeIdScanner) => Promise<void>): Promise<void> {
    this.error = '';
    this.operationProblem = undefined;
    this.working = true;
    this.changed();
    try {
      if (!this.scanner) {
        this.error = this.texts.notConnected;
        return;
      }
      await operation(this.scanner);
    } catch (error: unknown) {
      this.operationProblem = resolveScannerProblem(
        scannerServerErrorCode(error) ?? scannerErrorCode(error),
        this.texts,
      );
      this.error = this.operationProblem.message;
    } finally {
      this.working = false;
      this.changed();
    }
  }

  private update(event: ScannerEvent): void {
    if (event.attempt > this.validationAttempt) {
      this.validationAttempt = event.attempt;
      this.validationNotices = [];
    }
    if (event.type === ScannerEventType.DocumentRestarted) {
      this.state = event.state;
      this.side = event.side;
      this.stage = ViewStage.Guide;
      this.error = '';
      this.captureFailure = '';
      this.validationNotices = [];
      this.validationWaiting = false;
      this.changed();
      return;
    }
    if (event.type === ScannerEventType.ValidationProgress && event.progress) {
      const stage = validationStage(event.progress.eventType);
      if (stage) {
        const { side, captureId, reason } = event.progress;
        this.validationNotices = this.validationNotices.filter(
          (notice) => notice.side !== side || notice.captureId === captureId,
        );
        if (!this.validationNotices.some((notice) => notice.stage === stage && notice.side === side)) {
          this.validationNotices = [
            ...this.validationNotices,
            { stage, side, captureId, ...(reason ? { reason } : {}) },
          ].slice(-10);
        }
        this.validationActivity = Date.now();
        this.validationWaiting = false;
        if (this.stage === ViewStage.Loading && this.canPrepareLiveness) this.stage = ViewStage.Liveness;
        this.changed();
      }
      return;
    }
    if (event.type === ScannerEventType.Error) {
      const code = Object.values(ScannerErrorCode).find((value) => value === event.code);
      this.operationProblem = resolveScannerProblem(
        event.serverCode ?? code ?? ScannerErrorCode.Network,
        this.texts,
      );
      this.error = this.operationProblem.message;
    }
    if (event.type === ScannerEventType.Guidance) {
      this.guidance = event.quality?.code;
      if (!this.canRetakePhoto && this.guidance === QualityCode.Accepted) {
        this.captureFailure = '';
      }
      this.outline = event.quality?.normalizedCorners ?? [];
      this.changed();
      return;
    }
    if (event.state === ScannerState.Capturing || event.side !== this.side) this.captureFailure = '';
    if (event.state === ScannerState.Capturing) {
      this.error = '';
      this.guidance = undefined;
    }
    this.state = event.state;
    this.side = event.side;
    if (event.state === ScannerState.Handoff) {
      this.stage = ViewStage.Handoff;
    } else if (event.state === ScannerState.Preview) {
      this.stage = ViewStage.Review;
    } else if (event.state === ScannerState.Closed) {
      this.stage = ViewStage.Closed;
    } else if ([ScannerState.Uploading, ScannerState.Processing].includes(event.state)) {
      if (this.stage !== ViewStage.Liveness) {
        const next =
          this.scanner?.sessionStatus === SessionStatus.DocumentValidating
            ? ViewStage.Loading
            : ViewStage.Review;
        if (next === ViewStage.Loading && this.stage !== next) this.validationActivity = Date.now();
        this.stage = next === ViewStage.Loading && this.canPrepareLiveness ? ViewStage.Liveness : next;
      }
    } else if ([ScannerState.Ready, ScannerState.ActionRequired].includes(event.state)) {
      this.message = '';
      this.guidance = undefined;
      this.outline = [];
      this.stage = this.scanner?.requiresPassportPhoto ? ViewStage.Guide : ViewStage.Camera;
    }
    const qualityMessages: Record<QualityCode, string> = {
      [QualityCode.Accepted]: this.texts.qualityAccepted,
      [QualityCode.Blur]: this.texts.qualityBlur,
      [QualityCode.Dark]: this.texts.qualityDark,
      [QualityCode.Glare]: this.texts.qualityGlare,
      [QualityCode.Cropped]: this.croppedHint,
      [QualityCode.MrzIncomplete]:
        this.texts[captureQualityKey(this.selected, this.side, QualityCode.MrzIncomplete)],
    };
    if (event.progress?.reason) {
      this.captureFailure = documentFailureMessage(event.progress.reason, this.texts, this.selected) ?? '';
    }
    if (event.quality) {
      this.message = qualityMessages[event.quality.code];
      if (event.quality.code !== QualityCode.Accepted) this.captureFailure = this.message;
    }
    if (event.state === ScannerState.Uploading) {
      this.message = this.texts.uploading;
    }
    if (event.state === ScannerState.Processing) {
      this.message = this.texts.processing;
    }
    this.changed();
  }
}
