import { useEffect, useRef, useState, type ReactNode } from 'react';
import {
  CaptureSide,
  LindeIdMode,
  LindeIdScanner,
  ScannerState,
  SessionStatus,
  createLindeIdSDK,
  type LindeIdResult,
  type LindeIdSdk,
  type LindeIdSdkOptions,
  type SessionResult,
} from '@linde-id/scanner-web';

export interface CompanyVerificationOptions {
  apiBaseUrl: string;
  sessions: LindeIdSdkOptions['sessions'];
  configurePairing?: LindeIdSdkOptions['configureScanner'];
  // Presenta el reto y entrega el resultado al backend de la organización.
  verifyFace: (session: SessionResult, signal: AbortSignal) => Promise<void>;
  // Componente del proveedor que se monta durante el reto facial, si se realiza dentro de la página.
  faceCamera?: ReactNode;
  onComplete: (result: LindeIdResult) => void;
  onRestart: () => void;
}

function snapshot(scanner: LindeIdScanner) {
  return {
    state: scanner.state,
    side: scanner.side,
    status: scanner.sessionStatus,
    preview: scanner.previewUrl,
    passport: scanner.requiresPassportPhoto,
  };
}

export function useCompanyVerification(options: CompanyVerificationOptions) {
  const video = useRef<HTMLVideoElement>(null);
  const instance = useRef<LindeIdSdk>(null);
  const activeSession = useRef<SessionResult>(null);
  const facialRequest = useRef<AbortController>(null);
  const working = useRef(false);
  const [capture, setCapture] = useState<ReturnType<typeof snapshot>>();
  const [result, setResult] = useState<LindeIdResult>();
  const [notice, setNotice] = useState('');
  const [expired, setExpired] = useState(false);
  const [busy, setBusy] = useState(false);
  const [waitingForFaceResult, setWaitingForFaceResult] = useState(false);
  const [faceChallengeActive, setFaceChallengeActive] = useState(false);
  const { apiBaseUrl, sessions, configurePairing } = options;

  useEffect(() => {
    if (!video.current) return;
    const element = video.current;
    let unsubscribe: (() => void) | undefined;

    const connect = (session: SessionResult) => {
      activeSession.current = session;
      const scanner = sdk.scanner;
      if (!scanner) return;
      unsubscribe?.();
      setCapture(snapshot(scanner));
      unsubscribe = scanner.on(() => setCapture(snapshot(scanner)));
    };

    const sdk = createLindeIdSDK({
      mode: LindeIdMode.Headless,
      sessions,
      configureScanner: (builder) => {
        configurePairing?.(builder);
        // ScannerCamera entrega su vídeo interno. El SDK controla el stream y la captura.
        builder.apiBaseUrl(apiBaseUrl).video(element).manualCaptureRetry();
      },
      events: {
        onSessionCreated: connect,
        onSessionResumed: connect,
        onCompleted: setResult,
        onSessionExpired: () => setExpired(true),
        onError: () => setNotice('Revisa tu conexión o vuelve a intentar este paso.'),
      },
    });
    instance.current = sdk;
    return () => {
      // Al salir del alta, cancela el reto, retira la suscripción y libera el SDK.
      facialRequest.current?.abort();
      unsubscribe?.();
      sdk.dispose();
      instance.current = null;
    };
  }, [apiBaseUrl, sessions, configurePairing]);

  async function perform(action: () => void | Promise<void>) {
    if (working.current) return;
    working.current = true;
    setBusy(true);
    setNotice('');
    try {
      await action();
    } catch (error) {
      if (!(error instanceof DOMException && error.name === 'AbortError')) {
        setNotice('No pudimos completar este paso. Inténtalo otra vez.');
      }
    } finally {
      working.current = false;
      setBusy(false);
    }
  }

  async function begin(form: FormData) {
    await perform(async () => {
      const sdk = instance.current;
      if (!sdk) return;
      const input = {
        documentNumber: String(form.get('number') ?? '').trim(),
        issuingCountry: String(form.get('country') ?? '')
          .trim()
          .toUpperCase(),
      };
      if (form.get('document') === 'passport') await sdk.receivePassport(input);
      else await sdk.receiveDni(input);
    });
  }

  async function verifyFace() {
    await perform(async () => {
      const session = activeSession.current;
      if (!session) return;
      const controller = new AbortController();
      facialRequest.current = controller;
      setFaceChallengeActive(true);
      try {
        await options.verifyFace(session, controller.signal);
        // El proveedor terminó el reto. El resultado final aún llega por onCompleted.
        if (!controller.signal.aborted) setWaitingForFaceResult(true);
      } catch (error) {
        if (!controller.signal.aborted) throw error;
      } finally {
        facialRequest.current = null;
        setFaceChallengeActive(false);
      }
    });
  }

  async function pair(canvas: HTMLCanvasElement) {
    await perform(async () => {
      await instance.current?.scanner?.showPairing(canvas);
    });
  }

  const scanner = () => instance.current?.scanner;

  return {
    video,
    scanner: scanner(),
    capture,
    result,
    notice,
    expired,
    busy,
    waitingForFaceResult,
    faceChallengeActive,
    isFace: capture?.side === CaptureSide.Face || capture?.status === SessionStatus.FacePending,
    begin,
    pair,
    verifyFace,
    cancelFace: () => facialRequest.current?.abort(),
    takePicture: () => perform(() => scanner()?.capture()),
    choosePhoto: (file: File) => perform(() => scanner()?.uploadPassportPhoto(file)),
    confirm: () => perform(() => scanner()?.confirmCapture()),
    retake: () => perform(() => scanner()?.retake()),
    retry: () => perform(() => scanner()?.retry()),
    retryDocument: () => perform(() => instance.current?.retryDocument()),
    canTakePicture: capture?.state === ScannerState.Ready || capture?.state === ScannerState.ActionRequired,
  };
}
