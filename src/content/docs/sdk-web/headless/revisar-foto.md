---
title: Revisar, confirmar o repetir la foto
description: Implementa la revisión de la foto en Headless para confirmar la captura documental o repetirla antes de continuar.
sidebar:
  order: 5
---

Usa esta pantalla para el frente o el reverso. Muestra `scanner.previewUrl` como imagen con un texto alternativo y ofrece **Repetir foto** y **Usar esta foto**.

```ts
import { ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export function photoToReview(scanner: LindeIdScanner) {
  if (scanner.state !== ScannerState.Preview || !scanner.previewUrl) return;
  return {
    src: scanner.previewUrl,
    retake: () => scanner.retake(),
    confirm: () => scanner.confirmCapture(),
  };
}
```

Repite la foto para regresar al lado actual. Confirma para iniciar la subida y muestra la espera mientras se procesa. Deshabilita ambos botones durante la acción. La URL de vista previa es temporal. Úsala en la pantalla y vuelve a leerla al cambiar el estado del scanner.

Tras confirmar el frente, espera a que el SDK habilite el [reverso](../cedula-reverso/). Tras confirmar el reverso, muestra la [validación](../validacion/).
