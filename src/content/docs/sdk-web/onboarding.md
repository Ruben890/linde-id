---
title: Onboarding y eventos
description: Usa los eventos del SDK Web para coordinar la navegación, el estado del documento y el resultado de la verificación.
sidebar:
  order: 2
---

Usa `Standalone` para una página de verificación con navegación propia, `Embedded` para un paso dentro de tu aplicación y `Headless` si la aplicación controla todas las pantallas.

## React y navegación del host

El ejemplo recibe `sessions` como adaptador tipado. Impleméntalo mediante peticiones a tu backend con el `AbortSignal` del SDK.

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

Mantén la configuración y los callbacks estables durante la sesión. Desmontar el hook libera la instancia.

## Reusar un número que tu aplicación ya pidió

Configura `features.documentNumberScreen.enabled: false`. Cuando tu formulario anterior haya validado la entrada, llama al SDK con el número y el país desde memoria.

```ts
await sdk.receiveDni({ documentNumber, issuingCountry: 'DO' });
// Para un pasaporte, usa sdk.receivePassport({ documentNumber, issuingCountry }).
```

Pasa el dato con el estado de la aplicación o resuélvelo desde una sesión autenticada. Evita números de documento en URLs, almacenamiento del navegador y analítica. Para retomar un flujo existente, implementa `sessions.resume` y llama a `sdk.resume(reference)` con una referencia opaca.

## Qué significa cada evento

| Evento                                       | Cuándo usarlo                                                   |
| -------------------------------------------- | --------------------------------------------------------------- |
| `onSessionCreated`, `onSessionResumed`       | Guardar una referencia opaca en el flujo.                       |
| `onStepChanged`, `onBackRequested`           | Sincronizar rutas o volver al formulario de la organización.    |
| `onQrGenerated`                              | Mostrar el vencimiento del QR de continuación en móvil.         |
| `onDocumentCaptured`                         | Mostrar que se envió un lado del documento.                     |
| `onDocumentValidated`                        | Informar el resultado de la etapa documental.                   |
| `onProgressChanged`                          | Actualizar pasos con los eventos del servidor.                  |
| `onSelfieValidated`                          | Escuchar la confirmación facial del flujo que emite ese evento. |
| `onCompleted`                                | Avanzar tras el éxito confirmado de la verificación completa.   |
| `onError`, `onCancelled`, `onSessionExpired` | Ofrecer recuperación según el estado.                           |

La entrada principal también exporta `createLindeIdSDK(options)` para JavaScript sin React. Llama a `sdk.mount(host)` con la UI incluida y a `sdk.dispose()` cuando salga la pantalla.

## Onboarding propio con el SDK embebido

En este ejemplo tu aplicación conserva el paso anterior y la navegación final. El SDK maneja cámara y resultados dentro del contenedor. La app entrega el número declarado previamente; los datos permanecen en memoria.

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
        texts: { brand: 'Mi organización' },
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

En **Standalone**, usa `LindeIdMode.Standalone` y omite la opción que desactiva el formulario para entregar una página de verificación completa. En **Headless**, crea las vistas del formulario, la cámara y los estados según [el ejemplo sin UI Kit](/sdk-web/interfaz/#interfaz-propia-y-cámara). Mantén la ayuda de cámara y conecta los eventos antes de llamar a `start()`.

Para elegir una modalidad y entender sus etapas, abre la [guía de onboarding](/sdk-web/onboarding-desde-cero/).
