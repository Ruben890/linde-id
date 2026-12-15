import type { ReactNode } from 'react';
import {
  ScannerLivenessPanel,
  ScannerLivenessProgressState,
  type ScannerLivenessProgressProps,
} from '@linde-id/scanner-web/liveness';
import '@linde-id/scanner-web/liveness.css';

type FacialView =
  | { stage: 'ready'; open: () => void }
  | { stage: 'camera'; camera: ReactNode; cancel: () => void }
  | { stage: 'checking' }
  | { stage: 'pending'; check: () => void }
  | { stage: 'passed'; next: () => void }
  | { stage: 'retry'; retry: () => void; message: string };

function CompanyProgress({ label, message }: ScannerLivenessProgressProps) {
  return (
    <div>
      <progress aria-label={label} />
      <p role="status">{message}</p>
    </div>
  );
}

const messages = {
  es: {
    help: 'Mira de frente y mantén el móvil estable.',
    open: 'Abrir cámara',
    close: 'Cerrar cámara',
    title: 'Prueba de vida',
    pending: 'Aún estamos procesando el resultado.',
    checking: 'Comparando tu rostro…',
    check: 'Consultar resultado',
    next: 'Continuar',
    retry: 'Reintentar',
  },
  en: {
    help: 'Look straight ahead and hold your phone steady.',
    open: 'Open camera',
    close: 'Close camera',
    title: 'Liveness check',
    pending: 'We are still processing the result.',
    checking: 'Comparing your face…',
    check: 'Check result',
    next: 'Continue',
    retry: 'Try again',
  },
} as const;

export function CompanyFaceScreen({
  view,
  language = 'es',
}: {
  view: FacialView;
  language?: keyof typeof messages;
}) {
  const copy = messages[language];
  const cameraHelp = copy.help;
  switch (view.stage) {
    case 'ready':
      return (
        <button type="button" onClick={view.open}>
          {copy.open}
        </button>
      );
    case 'camera':
      return (
        <ScannerLivenessPanel
          camera={view.camera}
          cameraHelp={cameraHelp}
          cancel={{ label: copy.close, onClick: view.cancel }}
        />
      );
    case 'checking':
    case 'pending': {
      const pending = view.stage === 'pending';
      return (
        <ScannerLivenessPanel
          cameraHelp={cameraHelp}
          Progress={CompanyProgress}
          progress={{
            state: pending ? ScannerLivenessProgressState.Pending : ScannerLivenessProgressState.Checking,
            label: copy.title,
            message: pending ? copy.pending : copy.checking,
          }}
          {...(pending ? { action: { label: copy.check, onClick: view.check } } : {})}
        />
      );
    }
    case 'passed':
      return (
        <button type="button" onClick={view.next}>
          {copy.next}
        </button>
      );
    case 'retry':
      return (
        <ScannerLivenessPanel
          cameraHelp={cameraHelp}
          status={view.message}
          action={{ label: copy.retry, onClick: view.retry }}
        />
      );
  }
}
