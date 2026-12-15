---
title: Integrate a verification
description: Create a Linde ID verification in your backend and connect the browser Scanner.
sidebar:
  order: 1
---

Install with `pnpm add @linde-id/scanner-web` or `npm install @linde-id/scanner-web`. [Set the public API URL for your deployment](/en/inicio/descargas/#domain-per-deployment) before mounting the SDK.

## Choose the UI

Use [Standalone](/en/sdk-web/standalone/) for a dedicated page, [Embedded](/en/sdk-web/embedded/) for a step
inside your application, or [Headless](/en/sdk-web/headless/) for your own screens.

## Establish the backend boundary

1. Obtain the API origin, version, and a scoped test API key in [Admin](/en/conector/credenciales-admin/).
2. Create a verification from your backend and link its ID to the authenticated user's onboarding.
3. Issue a short-lived Scanner credential for an authorized attempt. Return it to your SDK in memory.
4. Configure the exact browser origin for API capture and the storage CORS that the upload requires.
5. Treat the server snapshot as authoritative when deciding whether to continue onboarding.

Keep the API key in your server secret store. Use a different idempotency key per operation and reuse it when
retrying the same operation. Supply `If-Match` on routes that require version checks.

## Server-to-server bootstrap

```ts
import type { DocumentProfile, ScannerCredential } from '@linde-id/scanner-web';

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

async function postValue(
  url: URL,
  apiKey: string,
  idempotencyKey: string,
  body: object,
  signal: AbortSignal,
) {
  const response = await fetch(url, {
    method: 'POST',
    headers: {
      Authorization: `ApiKey ${apiKey}`,
      'Content-Type': 'application/json',
      'Idempotency-Key': idempotencyKey,
    },
    body: JSON.stringify(body),
    signal,
  });
  if (!response.ok) throw new Error(`La plataforma devolvió HTTP ${response.status}`);
  const result: unknown = await response.json();
  if (!isRecord(result) || result.isSuccess !== true || !isRecord(result.value)) {
    throw new Error('Respuesta de sesión inválida');
  }
  return result.value;
}

export async function createScannerSession(options: {
  platformOrigin: URL;
  apiKey: string;
  externalReference: string;
  createKey: string;
  grantKey: string;
  documentProfile: DocumentProfile;
  signal: AbortSignal;
}): Promise<ScannerCredential> {
  const { platformOrigin, apiKey, externalReference, createKey, grantKey, documentProfile, signal } = options;
  const session = await postValue(
    new URL('/v1/verifications', platformOrigin),
    apiKey,
    createKey,
    { externalReference },
    signal,
  );
  if (typeof session.verificationId !== 'string') throw new Error('Falta el identificador del intento');

  const grant = await postValue(
    new URL(`/v1/verifications/${encodeURIComponent(session.verificationId)}/scanner-token`, platformOrigin),
    apiKey,
    grantKey,
    { documentProfile },
    signal,
  );
  if (
    grant.verificationId !== session.verificationId ||
    typeof grant.secret !== 'string' ||
    typeof grant.expiresAt !== 'string' ||
    (grant.documentProfile != null && grant.documentProfile !== documentProfile)
  ) {
    throw new Error('Credencial de captura inválida');
  }

  return {
    verificationId: session.verificationId,
    secret: grant.secret,
    expiresAt: grant.expiresAt,
    documentProfile,
    documentNumberDeclared: grant.documentNumberDeclared === true,
  };
}
```

## Connect the session provider

```ts
import type { LindeIdSdkOptions, ScannerCredential } from '@linde-id/scanner-web';

export function createSessionProvider(csrfToken: string): LindeIdSdkOptions['sessions'] {
  return {
    async create({ profile, idempotencyKey }, signal): Promise<ScannerCredential> {
      const response = await fetch('/api/identity/session', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'X-CSRF-Token': csrfToken,
          'Idempotency-Key': idempotencyKey,
        },
        body: JSON.stringify({ documentProfile: profile }),
        signal,
      });
      if (!response.ok) throw new Error('No pudimos iniciar la verificación');
      return (await response.json()) as ScannerCredential;
    },
  };
}
```

If you use ASP.NET Core, [Scanner HTTP](/en/conector/backend-scanner/) provides reusable business endpoints and
hooks for ownership checks. Test permissions, capture and recapture on Android and iOS, and confirm result
processing against your test environment before activating it for customers.
