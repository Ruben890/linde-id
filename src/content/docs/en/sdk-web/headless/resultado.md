---
title: Show the result and recover an attempt
description: Show the confirmed verification outcome and recover the session when allowed.
sidebar:
  order: 11
---

Use server-confirmed completion for the result screen. Recover an allowed attempt through your backend
instead of persisting its temporary credential in the browser.

## Connect completion, expiration, and resume

```ts
import type { LindeIdSdk, LindeIdSdkOptions } from '@linde-id/scanner-web';

export function resultEvents(
  status: HTMLElement,
  continueButton: HTMLButtonElement,
): LindeIdSdkOptions['events'] {
  return {
    onCompleted() {
      status.textContent = 'Verificación completada.';
      continueButton.disabled = false;
    },
    onSessionExpired() {
      status.textContent = 'La sesión caducó. Vuelve al alta para abrir un nuevo intento.';
      continueButton.disabled = true;
    },
  };
}

export function resumeVerification(sdk: LindeIdSdk, reference: string) {
  return sdk.resume(reference);
}
```
