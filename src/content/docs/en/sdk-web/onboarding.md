---
title: Onboarding and events
description: Use Scanner Web callbacks to connect navigation, progress, and completion.
sidebar:
  order: 2
---

Your backend creates the session, and the SDK calls the configured session provider. The server snapshot
decides the result. Events allow the application to represent that state and coordinate its onboarding.

## React integration

```tsx
import { useMemo, useRef } from 'react';
import { LindeIdMode, type LindeIdSdkOptions } from '@linde-id/scanner-web';
import { useLindeIdVerification } from '@linde-id/scanner-web/ui';

export function VerifyIdentity({
  sessions,
  apiBaseUrl,
  onVerified,
}: {
  sessions: LindeIdSdkOptions['sessions'];
  apiBaseUrl: string;
  onVerified: (verificationId: string) => void;
}) {
  const container = useRef<HTMLDivElement>(null);
  const options = useMemo<LindeIdSdkOptions>(
    () => ({
      mode: LindeIdMode.Embedded,
      sessions,
      configureScanner: (builder) => {
        builder.apiBaseUrl(apiBaseUrl);
      },
      events: {
        onCompleted: ({ verificationId }) => onVerified(verificationId),
      },
    }),
    [sessions, apiBaseUrl, onVerified],
  );

  useLindeIdVerification(options, container);
  return <div ref={container} />;
}
```

## Browser SDK configuration and events

```ts
await sdk.receiveDni({ documentNumber, issuingCountry: 'DO' });
// Para un pasaporte, usa sdk.receivePassport({ documentNumber, issuingCountry }).
```

## Completion and navigation

Handle `onCompleted` for a confirmed success. Handle cancellation, expiration and retry without exposing
the credential in logs, URLs, or persistent browser storage.

```tsx
import { useMemo, useRef, useState } from 'react';
import { LindeIdMode, type LindeIdSdkOptions } from '@linde-id/scanner-web';
import { useLindeIdVerification } from '@linde-id/scanner-web/ui';

export function CompanyOnboarding({
  number,
  issuingCountry,
  sessions,
  goBack,
  finish,
}: {
  number: string;
  issuingCountry: string;
  sessions: LindeIdSdkOptions['sessions'];
  goBack: () => void;
  finish: (verificationId: string) => void;
}) {
  const mount = useRef<HTMLDivElement>(null);
  const [loading, setLoading] = useState(false);
  const [started, setStarted] = useState(false);
  const [error, setError] = useState('');
  const options = useMemo<LindeIdSdkOptions>(
    () => ({
      mode: LindeIdMode.Embedded,
      sessions,
      features: { documentNumberScreen: { enabled: false } },
      documentTypes: { nationalId: true, passport: false },
      appearance: {
        logoUrl: '/marca/logo.svg',
        theme: { primaryColor: '#14654a', primaryTextColor: '#ffffff' },
        texts: { brand: 'My organization' },
      },
      events: {
        onBackRequested: goBack,
        onCompleted: ({ verificationId }) => finish(verificationId),
      },
    }),
    [sessions, goBack, finish],
  );
  const sdk = useLindeIdVerification(options, mount);

  async function begin() {
    if (!sdk) return;
    setLoading(true);
    setError('');
    try {
      await sdk.receiveDni({ documentNumber: number, issuingCountry });
      setStarted(true);
    } catch {
      setError('No pudimos iniciar la verificación. Intenta de nuevo.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <section aria-labelledby="identity-step">
      <h2 id="identity-step">Confirma tu identidad</h2>
      {!started && (
        <button type="button" onClick={begin} disabled={!sdk || loading}>
          {loading ? 'Conectando…' : 'Continuar con mi cédula'}
        </button>
      )}
      {error && <p role="alert">{error}</p>}
      <div ref={mount} />
    </section>
  );
}
```
