import type { ScannerBackendErrorCode } from '../contracts/backend-error-code.js';
import type { ScannerUiComponents } from '../ui/contracts/ui-components.js';
import { resolveDocumentTypes } from '../configuration/document-types.js';
import { resolveLocalization } from '../localization/resolve-localization.js';
import { resolveScannerTexts } from '../configuration/scanner-texts.js';
import { validDocumentNumber } from '../configuration/document-number.js';
import { resolveScannerUi, ScannerUiLayout } from '../configuration/scanner-ui-options.js';
import { scannerErrorCode, ScannerError, ScannerErrorCode } from '../contracts/errors.js';
import {
  CaptureSide,
  DocumentProfile,
  ScannerEventType,
  ScannerState,
  SessionStatus,
  type ScannerCredential,
  type ScannerEvent,
} from '../contracts/types.js';
import { ValidationStage, validationStage } from '../contracts/validation-stage.js';
import { LindeIdScanner } from '../scanner/linde-id-scanner.js';
import {
  LindeIdMode,
  LindeIdStep,
  type DniInput,
  type DocumentInput,
  type LindeIdEvents,
  type LindeIdSdkOptions,
  type PassportInput,
  type SessionResult,
} from './contracts.js';
import { identityRoutes } from './routing.js';
import { documentForm } from './document-form.js';

interface ScannerHost extends HTMLElement {
  scanner?: LindeIdScanner;
  components?: ScannerUiComponents;
}

/** Fachada de integración para los modos standalone, embedded y headless. */
export class LindeIdSdk {
  /** Modo de integración visual o de disparo, según el contrato. */
  readonly mode: LindeIdMode;
  /** Indica si la experiencia incluye el formulario de número documental. */
  readonly documentNumberScreenEnabled: boolean;
  private readonly route: (step: LindeIdStep) => void;
  private readonly texts;
  private readonly ui;
  private readonly enabledDocuments;
  private host?: HTMLElement;
  private scannerHost?: ScannerHost;
  private activeScanner: LindeIdScanner | undefined;
  private session: SessionResult | undefined;
  private request: AbortController | undefined;
  private retryRequest: { value: string; key: string } | undefined;
  private step: LindeIdStep | undefined;
  private terminal: SessionStatus | undefined;
  private expired = false;
  private disposed = false;

  /** Valida la configuración e inicializa la fachada de onboarding. */
  constructor(private readonly options: LindeIdSdkOptions) {
    this.mode = options?.mode ?? LindeIdMode.Standalone;
    this.documentNumberScreenEnabled = options?.features?.documentNumberScreen?.enabled ?? true;
    if (
      !Object.values(LindeIdMode).includes(this.mode) ||
      typeof this.documentNumberScreenEnabled !== 'boolean' ||
      typeof options?.sessions?.create !== 'function' ||
      (options.sessions.resume !== undefined && typeof options.sessions.resume !== 'function') ||
      (options.configureScanner !== undefined && typeof options.configureScanner !== 'function') ||
      Object.values(options.events ?? {}).some((callback) => typeof callback !== 'function')
    ) {
      throw new ScannerError(ScannerErrorCode.InvalidSdkConfiguration);
    }
    try {
      this.texts = resolveScannerTexts({
        ...resolveLocalization(options.appearance?.localization, options.appearance?.localizationAdapter),
        ...options.appearance?.texts,
      });
      this.ui = resolveScannerUi({
        ...(this.mode === LindeIdMode.Embedded ? { layout: ScannerUiLayout.Embedded } : {}),
        ...options.appearance,
      });
      this.enabledDocuments = resolveDocumentTypes(
        options.documentTypes ?? { nationalId: true, passport: true },
      );
    } catch {
      throw new ScannerError(ScannerErrorCode.InvalidSdkConfiguration);
    }
    this.route = identityRoutes(options.routing, this.mode === LindeIdMode.Standalone);
  }

  /** Instancia activa del scanner a la que se conecta la interfaz. */
  get scanner(): LindeIdScanner | undefined {
    return this.activeScanner;
  }

  /** Monta la interfaz en un contenedor del cliente. */
  mount(container: HTMLElement): void {
    if (
      this.disposed ||
      this.host ||
      this.activeScanner ||
      this.request ||
      this.mode === LindeIdMode.Headless ||
      !container?.ownerDocument.defaultView?.customElements.get('linde-id-scanner')
    ) {
      throw this.error(ScannerErrorCode.InvalidSdkConfiguration);
    }
    this.host = container.ownerDocument.createElement('section');
    container.append(this.host);
    if (this.documentNumberScreenEnabled) {
      this.host.append(
        documentForm(
          this.texts,
          this.enabledDocuments,
          (profile, input) => this.receive(profile, input),
          this.embeddedBack,
        ),
      );
      this.setStep(LindeIdStep.DocumentNumber);
    }
  }

  private get embeddedBack(): (() => void) | undefined {
    return this.mode === LindeIdMode.Embedded && this.options.events?.onBackRequested
      ? () => this.notify('onBackRequested')
      : undefined;
  }

  /** Inicia el scanner activo o espera el documento en el formulario incluido. */
  async start(): Promise<void> {
    if (this.disposed) throw this.error(ScannerErrorCode.Disposed);
    if (this.activeScanner) return this.activeScanner.start();
    if (!this.documentNumberScreenEnabled || !this.host) {
      throw this.error(ScannerErrorCode.DocumentInputRequired);
    }
  }

  /** Reinicia el documento después de un rechazo, conservando la sesión actual. */
  async retryDocument(): Promise<void> {
    if (!this.activeScanner) throw this.error(ScannerErrorCode.DocumentInputRequired);
    try {
      await this.activeScanner.retryDocument();
    } catch (failure) {
      throw this.error(scannerErrorCode(failure));
    }
  }

  /** Valida la entrada preliminar de DNI y solicita al proveedor una sesión. */
  receiveDni(input: DniInput): Promise<SessionResult> {
    return this.receive(DocumentProfile.NationalId, input);
  }

  /** Valida la entrada preliminar de pasaporte y solicita al proveedor una sesión. */
  receivePassport(input: PassportInput): Promise<SessionResult> {
    return this.receive(DocumentProfile.Passport, input);
  }

  /** Recupera una sesión autorizada mediante una referencia opaca. */
  async resume(reference: string): Promise<SessionResult> {
    if (
      typeof reference !== 'string' ||
      !/^[a-z0-9_-]{1,256}$/i.test(reference) ||
      !this.options.sessions.resume
    ) {
      throw this.error(ScannerErrorCode.InvalidSdkConfiguration);
    }
    const provider = this.options.sessions.resume;
    return this.connect((signal) => provider(reference, signal));
  }

  /** Libera los recursos y suscripciones que posee esta instancia. */
  dispose(): void {
    this.disposed = true;
    this.request?.abort();
    this.retryRequest = undefined;
    this.activeScanner?.dispose();
    this.activeScanner = undefined;
    this.session = undefined;
    this.host?.remove();
  }

  private async receive(profile: DocumentProfile, input: DocumentInput): Promise<SessionResult> {
    if (!this.enabledDocuments.includes(profile)) throw this.error(ScannerErrorCode.UnsupportedDocumentType);
    if (!input || typeof input.documentNumber !== 'string' || !input.documentNumber.trim()) {
      throw this.error(ScannerErrorCode.DocumentInputRequired);
    }
    const country = typeof input.issuingCountry === 'string' ? input.issuingCountry.trim().toUpperCase() : '';
    if (!/^[A-Z]{2}$/.test(country)) throw this.error(ScannerErrorCode.InvalidDocumentNumber);
    const number = input.documentNumber.trim().toUpperCase();
    if (!validDocumentNumber(number)) throw this.error(ScannerErrorCode.InvalidDocumentNumber);
    const normalized = number.replace(/[ -]/g, '');
    if (profile === DocumentProfile.NationalId && country === 'DO' && !/^\d{11}$/.test(normalized)) {
      throw this.error(ScannerErrorCode.InvalidDocumentNumber);
    }
    const value = `${profile}:${country}:${normalized}`;
    return this.connect(
      (signal) => {
        if (this.retryRequest?.value !== value) this.retryRequest = { value, key: crypto.randomUUID() };
        return this.options.sessions.create(
          {
            profile,
            documentNumber: normalized,
            issuingCountry: country,
            idempotencyKey: this.retryRequest.key,
          },
          signal,
        );
      },
      profile,
      normalized,
    );
  }

  private async connect(
    acquire: (signal: AbortSignal) => Promise<ScannerCredential>,
    profile?: DocumentProfile,
    number?: string,
  ): Promise<SessionResult> {
    if (this.disposed) throw this.error(ScannerErrorCode.Disposed);
    if (this.request || this.activeScanner) throw this.error(ScannerErrorCode.DuplicateSessionRequest);
    if (this.mode !== LindeIdMode.Headless && !this.host)
      throw this.error(ScannerErrorCode.InvalidSdkConfiguration);
    const request = new AbortController();
    this.request = request;
    let credential: ScannerCredential;
    try {
      credential = await acquire(request.signal);
      request.signal.throwIfAborted();
    } catch (cause) {
      if (request.signal.aborted) throw new ScannerError(ScannerErrorCode.Disposed);
      const code = scannerErrorCode(cause);
      throw this.error(
        code === ScannerErrorCode.AccessExpired || code === ScannerErrorCode.SessionExpired
          ? ScannerErrorCode.SessionExpired
          : ScannerErrorCode.SessionCreationFailed,
      );
    } finally {
      this.request = undefined;
    }
    this.retryRequest = undefined;
    if (!credential || !Number.isFinite(Date.parse(credential.expiresAt)))
      throw this.error(ScannerErrorCode.InvalidResponse);
    if (Date.parse(credential.expiresAt) <= Date.now()) {
      throw this.error(ScannerErrorCode.SessionExpired);
    }
    if (credential.documentProfile && !this.enabledDocuments.includes(credential.documentProfile)) {
      throw this.error(ScannerErrorCode.UnsupportedDocumentType);
    }
    if (profile && credential.documentProfile && profile !== credential.documentProfile) {
      throw this.error(ScannerErrorCode.UnsupportedDocumentType);
    }
    if (!profile && !credential.documentNumberDeclared)
      throw this.error(ScannerErrorCode.DocumentInputRequired);
    const scanner = this.buildScanner(credential, profile, number);
    const session = Object.freeze({
      verificationId: credential.verificationId,
      expiresAt: credential.expiresAt,
    });
    this.session = session;
    this.activeScanner = scanner;
    scanner.on((event) => this.update(event, scanner));
    if (this.host && this.scannerHost) {
      this.scannerHost.scanner = scanner;
      this.host.replaceChildren(this.scannerHost);
    }
    this.notify(profile ? 'onSessionCreated' : 'onSessionResumed', session);
    this.setStep(this.captureStep(scanner));
    try {
      await scanner.start();
    } catch (failure) {
      if (scanner.state !== ScannerState.Error) this.error(scannerErrorCode(failure));
      throw new ScannerError(
        scannerErrorCode(failure),
        false,
        undefined,
        failure instanceof ScannerError ? failure.serverCode : undefined,
      );
    }
    return session;
  }

  private buildScanner(
    credential: ScannerCredential,
    profile?: DocumentProfile,
    number?: string,
  ): LindeIdScanner {
    const builder = LindeIdScanner.builder().documentTypes(
      this.options.documentTypes ?? { nationalId: true, passport: true },
    );
    if (this.host) {
      const doc = this.host.ownerDocument;
      this.scannerHost = doc.createElement('linde-id-scanner') as ScannerHost;
      const onBackRequested = this.embeddedBack;
      this.scannerHost.components = {
        ...this.options.appearance?.components,
        ...(onBackRequested ? { onBackRequested } : {}),
      };
      const video = doc.createElement('video');
      video.slot = 'camera';
      video.muted = true;
      video.playsInline = true;
      video.style.cssText = 'width:100%;height:100%;object-fit:cover';
      this.scannerHost.append(video);
      builder.video(video);
    }
    try {
      this.options.configureScanner?.(builder);
      builder
        .sessionCredential(credential)
        .useDefaultUi(this.mode !== LindeIdMode.Headless)
        .ui(this.ui);
      const appearance = this.options.appearance;
      if (appearance?.localization || appearance?.localizationAdapter) {
        builder.texts(this.texts);
      } else if (appearance?.texts) {
        builder.texts(appearance.texts);
      }
      if (this.options.appearance?.theme) builder.theme(this.options.appearance.theme);
      if (profile) builder.documents(profile);
      if (number && !credential.documentNumberDeclared) builder.documentNumber(number);
      return builder.build();
    } catch {
      throw this.error(ScannerErrorCode.InvalidSdkConfiguration);
    }
  }

  private captureStep(scanner: LindeIdScanner): LindeIdStep {
    if (scanner.side === CaptureSide.Face) return LindeIdStep.Selfie;
    if (scanner.documentProfile === DocumentProfile.Passport) return LindeIdStep.Passport;
    return scanner.side === CaptureSide.Back ? LindeIdStep.DocumentBack : LindeIdStep.DocumentFront;
  }

  private update(event: ScannerEvent, scanner: LindeIdScanner): void {
    if (event.type === ScannerEventType.DocumentRestarted) {
      this.terminal = undefined;
      this.setStep(this.captureStep(scanner));
      return;
    }
    if (event.type === ScannerEventType.QrGenerated && event.expiresAt)
      this.notify('onQrGenerated', { expiresAt: event.expiresAt });
    if (event.type === ScannerEventType.Captured)
      this.notify('onDocumentCaptured', { side: event.side, attempt: event.attempt });
    if (event.progress) {
      this.notify('onProgressChanged', event.progress);
      const stage = validationStage(event.progress.eventType);
      if (
        stage &&
        [
          ValidationStage.CompanyMatched,
          ValidationStage.CompanyRejected,
          ValidationStage.CompanyUnavailable,
        ].includes(stage)
      ) {
        this.notify('onDocumentValidated', event.progress);
      }
    }
    const status = scanner.sessionStatus;
    if (event.state === ScannerState.Closed) {
      if (!status || status === this.terminal) return;
      this.terminal = status;
      if (status === SessionStatus.Completed && this.session) {
        this.setStep(LindeIdStep.Completed);
        const result = { ...this.session, status };
        if (event.side === CaptureSide.Face) this.notify('onSelfieValidated', result);
        this.notify('onCompleted', result);
      } else if (status === SessionStatus.Cancelled) {
        this.setStep(LindeIdStep.Error);
        this.notify('onCancelled');
      } else if (status === SessionStatus.Expired) {
        this.error(ScannerErrorCode.SessionExpired);
      } else {
        this.setStep(LindeIdStep.Error);
      }
      return;
    }
    if (event.type === ScannerEventType.Error) {
      this.setStep(LindeIdStep.Error);
      const code =
        Object.values(ScannerErrorCode).find((candidate) => candidate === event.code) ??
        ScannerErrorCode.Network;
      this.error(
        code === ScannerErrorCode.AccessExpired ? ScannerErrorCode.SessionExpired : code,
        event.serverCode,
      );
    } else if (event.state === ScannerState.Handoff) this.setStep(LindeIdStep.Qr);
    else if (event.state === ScannerState.Processing || event.state === ScannerState.Uploading)
      this.setStep(LindeIdStep.Processing);
    else if (event.state === ScannerState.Ready || event.state === ScannerState.ActionRequired)
      this.setStep(this.captureStep(scanner));
  }

  private setStep(step: LindeIdStep): void {
    if (step === this.step) return;
    this.step = step;
    this.route(step);
    this.notify('onStepChanged', step);
  }

  private error(code: ScannerErrorCode, serverCode?: ScannerBackendErrorCode): ScannerError {
    if (code === ScannerErrorCode.SessionExpired && !this.expired) {
      this.expired = true;
      this.notify('onSessionExpired');
    }
    const error = new ScannerError(code, false, undefined, serverCode);
    this.notify('onError', error);
    return error;
  }

  private notify<K extends keyof LindeIdEvents>(
    key: K,
    ...args: Parameters<NonNullable<LindeIdEvents[K]>>
  ): void {
    try {
      const callback = this.options.events?.[key] as ((...values: typeof args) => void) | undefined;
      callback?.(...args);
    } catch {
      // External callbacks cannot interrupt camera, storage or session operations.
    }
  }
}

/** Crea una instancia de onboarding con sesiones, apariencia y eventos configurables. */
export function createLindeIdSDK(options: LindeIdSdkOptions): LindeIdSdk {
  return new LindeIdSdk(options);
}
