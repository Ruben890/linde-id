---
title: Document validation and recapture
description: Show the processing result and recover from a directed recapture.
sidebar:
  order: 9
---

Show a processing state after confirming the capture. Use the authoritative update to request only the
recapture allowed by the server.

## Provide an accessible status region

```html
<p id="document-progress" role="status">Comprobando tu documento…</p>
```

## Handle progress and document recapture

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
