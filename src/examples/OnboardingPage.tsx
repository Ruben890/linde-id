import { useMemo, useRef, useState, type FormEvent } from 'react';
import { LindeIdMode, type LindeIdSdkOptions } from '@linde-id/scanner-web';
import { useLindeIdVerification } from '@linde-id/scanner-web/ui';

type DocumentType = 'cedula' | 'pasaporte';

interface DeclaredDocument {
  type: DocumentType;
  documentNumber: string;
  issuingCountry: string;
}

export interface OnboardingPageProps {
  sessions: LindeIdSdkOptions['sessions'];
  apiBaseUrl: string;
  // 'sdk' pide el documento en el formulario incluido; 'app' usa tu formulario o tu prop.
  entry: 'sdk' | 'app';
  declaredDocument?: DeclaredDocument;
  appearance?: LindeIdSdkOptions['appearance'];
  onBack: () => void;
  onNext: (verificationId: string) => void;
}

export function OnboardingPage({
  sessions,
  apiBaseUrl,
  entry,
  declaredDocument,
  appearance,
  onBack,
  onNext,
}: OnboardingPageProps) {
  const scannerHost = useRef<HTMLDivElement>(null);
  const [type, setType] = useState<DocumentType>('cedula');
  const [number, setNumber] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [started, setStarted] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [completed, setCompleted] = useState<string>();

  const options = useMemo<LindeIdSdkOptions>(
    () => ({
      mode: LindeIdMode.Embedded,
      sessions,
      configureScanner: (builder) => {
        builder.apiBaseUrl(apiBaseUrl);
      },
      features: { documentNumberScreen: { enabled: entry === 'sdk' } },
      ...(appearance ? { appearance } : {}),
      events: {
        onBackRequested: onBack,
        onCompleted: ({ verificationId }) => setCompleted(verificationId),
      },
    }),
    [apiBaseUrl, appearance, entry, onBack, sessions],
  );
  const sdk = useLindeIdVerification(options, scannerHost);

  async function begin(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!sdk || busy) return;
    const input = declaredDocument ?? { type, documentNumber: number, issuingCountry: 'DO' };
    setBusy(true);
    setError('');
    try {
      if (input.type === 'pasaporte') await sdk.receivePassport(input);
      else await sdk.receiveDni(input);
      setStarted(true);
    } catch {
      setError('No pudimos iniciar la verificación. Revisa el documento e inténtalo de nuevo.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <main>
      <header>
        <a href="/alta">Mi organización</a>
        <p>Alta de cliente · Verificación de identidad</p>
      </header>
      <section aria-labelledby="identity-heading">
        <h1 id="identity-heading">Confirma tu identidad</h1>
        {!showForm && (
          <>
            <p>Ten a mano el documento original y busca buena iluminación.</p>
            <button type="button" onClick={() => setShowForm(true)}>
              Iniciar verificación
            </button>
          </>
        )}
        {showForm && entry === 'app' && !started && !completed && (
          <form onSubmit={begin}>
            {declaredDocument ? (
              <p>Usaremos el documento que ya indicaste en el paso anterior.</p>
            ) : (
              <>
                <label>
                  Tipo de documento
                  <select
                    value={type}
                    onChange={(event) => setType(event.target.value === 'pasaporte' ? 'pasaporte' : 'cedula')}
                  >
                    <option value="cedula">Cédula dominicana</option>
                    <option value="pasaporte">Pasaporte dominicano</option>
                  </select>
                </label>
                <label>
                  Número del documento
                  <input value={number} onChange={(event) => setNumber(event.target.value)} required />
                </label>
              </>
            )}
            <button type="submit" disabled={!sdk || busy}>
              {busy ? 'Conectando…' : 'Empezar verificación'}
            </button>
          </form>
        )}
        {error && <p role="alert">{error}</p>}
        <div ref={scannerHost} hidden={!showForm || Boolean(completed)} />
        {completed && (
          <div>
            <p role="status">Tu identidad se verificó correctamente.</p>
            <button type="button" onClick={() => onNext(completed)}>
              Continuar con el alta
            </button>
          </div>
        )}
      </section>
    </main>
  );
}
