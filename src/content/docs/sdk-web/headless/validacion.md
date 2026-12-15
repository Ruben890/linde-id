---
title: Validación documental y recaptura
description: Presenta el estado de la validación documental en Headless y solicita una nueva captura cuando el servidor lo indique.
sidebar:
  order: 9
---

Después de confirmar, presenta una espera mientras el servidor procesa la captura. En el paso de frente, el siguiente resultado puede habilitar el reverso. Después de las capturas requeridas, el resultado puede pedir una recaptura, habilitar la prueba de vida o finalizar.

```html
<p id="document-progress" role="status">Comprobando tu documento…</p>
```

```ts
import { SessionStatus, type LindeIdScanner } from '@linde-id/scanner-web';

export function renderValidation(scanner: LindeIdScanner, status: HTMLElement) {
  if (scanner.sessionStatus === SessionStatus.DocumentValidating) {
    status.textContent = 'Comprobando tu documento…';
  }
  if (scanner.sessionStatus === SessionStatus.DocumentRetryRequired) {
    status.textContent = 'Repite la captura del documento.';
  }
}
```

Llama a esta función desde el callback `render` de [Configurar Headless](../configuracion/).
Conecta el botón de recaptura a `sdk.retryDocument()` cuando el servidor confirme `DocumentRetryRequired`. Usa `onDocumentValidated` para presentar el avance documental y reserva `onCompleted` para mostrar el [resultado final](../resultado/).
