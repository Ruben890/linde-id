---
title: Mostrar el resultado y recuperar el intento
description: Muestra en Headless el resultado confirmado por el servidor y recupera el intento si el usuario interrumpe la verificación.
sidebar:
  order: 11
---

En `onCompleted`, habilita **Continuar con el alta**. Antes de avanzar una operación de negocio, el backend de tu aplicación debe consultar el estado y verificar que la sesión pertenece al alta autenticada.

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

Empieza con **Continuar** deshabilitado. Para retomar el alta, implementa `sessions.resume` en tu proveedor y pasa la referencia opaca entregada por tu backend a `resumeVerification`. El SDK restaura el estado que corresponda al intento. Si el servidor devuelve rechazo o cancelación, representa ese resultado y conserva la decisión de negocio en el backend.
