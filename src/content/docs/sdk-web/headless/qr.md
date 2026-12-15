---
title: Continuar en móvil con QR
description: Transfiere una verificación Headless del escritorio al teléfono con un código QR y recupera el intento en el navegador móvil.
sidebar:
  order: 8
---

En escritorio, muestra esta pantalla cuando el SDK indique `ScannerState.Handoff`. Añade `builder.pairingProvider(mobileUrl, issuePairingCredential)` al configurar Headless. Usa un origen móvil permitido y emite la credencial desde tu backend para el intento autenticado.

```ts
import { ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export async function renderMobileQr(scanner: LindeIdScanner, canvas: HTMLCanvasElement) {
  if (scanner.state !== ScannerState.Handoff) return;
  return scanner.showPairing(canvas);
}
```

Llámalo al pulsar **Mostrar código QR**. La fecha devuelta indica hasta cuándo se puede usar. Ofrécele al usuario generar otro si caduca. La página móvil canjea el QR con `redeemPairing` y continúa el intento con la credencial recibida. Consulta la [referencia de emparejamiento](/sdk-web/referencia/) y los endpoints de pairing en el [OpenAPI](/contratos/identity.v1.json).
