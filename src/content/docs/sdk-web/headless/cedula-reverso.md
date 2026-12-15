---
title: Escanear el reverso de la cédula
description: Continúa la captura Headless con el reverso de la cédula y conserva el estado de la sesión entre las dos caras.
sidebar:
  order: 6
---

Tras confirmar el frente, espera a que el SDK indique el lado posterior. Conserva la instancia y el vídeo del frente. Cambia el título a **Fotografía el reverso de la cédula** y muestra las instrucciones actuales de cámara.

## Con el componente del SDK

```tsx
import type { RefObject } from 'react';
import { CaptureSide, type LindeIdScanner } from '@linde-id/scanner-web';
import { DniScannerCamera } from '@linde-id/scanner-web/ui';

export function DocumentCamera({
  scanner,
  videoRef,
}: {
  scanner?: LindeIdScanner;
  videoRef: RefObject<HTMLVideoElement | null>;
}) {
  return <DniScannerCamera scanner={scanner} videoRef={videoRef} side={CaptureSide.Back} showOutline />;
}
```

En tu implementación, cambia la prop `side` del mismo `DniScannerCamera` al pasar al reverso. Conserva el elemento y su `videoRef` entre pantallas. Con `ScannerCamera` puedes usar `ScannerCameraPreset.DniBack`.

## Con una interfaz 100 % propia

Usa el [vídeo y las indicaciones de tu aplicación](../configuracion/#configuración-con-tu-propio-vídeo). Tu pantalla dibuja el marco, muestra el mensaje de `onCaptureFeedback` y presenta el botón de captura.

## Acción de captura para ambas opciones

```ts
import { CaptureSide, ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export function canCaptureBack(scanner: LindeIdScanner): boolean {
  return scanner.side === CaptureSide.Back && scanner.state === ScannerState.Ready;
}

export async function captureBack(scanner: LindeIdScanner): Promise<void> {
  if (canCaptureBack(scanner)) await scanner.capture();
}
```

Conecta `captureBack` al botón **Capturar reverso**. Deja que el SDK determine el siguiente lado a partir del estado del servidor. Cuando haya foto, usa la misma [pantalla de revisión](../revisar-foto/). Después de confirmarla, muestra la [validación](../validacion/) o la recaptura que solicite el servidor.
