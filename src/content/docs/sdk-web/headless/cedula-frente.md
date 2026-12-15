---
title: Escanear el frente de la cédula
description: Captura el frente de la cédula en Headless con tu propio vídeo o con el componente de cámara del Scanner Web.
sidebar:
  order: 4
---

Muestra **Fotografía el frente de la cédula** y conserva el vídeo y las indicaciones de [Configurar Headless](../configuracion/). Usa este ejemplo después de iniciar la sesión con `receiveDni`.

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
  return <DniScannerCamera scanner={scanner} videoRef={videoRef} side={CaptureSide.Front} showOutline />;
}
```

Monta el componente antes de crear la instancia y pasa el vídeo de `videoRef.current` a la configuración Headless. Cuando la sesión esté disponible, pasa el scanner activo al componente. Mantén la misma cámara montada durante toda la captura documental. Si prefieres elegir la guía directamente, usa `ScannerCamera` con `ScannerCameraPreset.DniFront`.

## Con una interfaz 100 % propia

Usa el [vídeo y las indicaciones de tu aplicación](../configuracion/#configuración-con-tu-propio-vídeo). Tu pantalla dibuja el marco, muestra el mensaje de `onCaptureFeedback` y presenta el botón de captura.

## Acción de captura para ambas opciones

```ts
import { CaptureSide, ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export function canCaptureFront(scanner: LindeIdScanner): boolean {
  return scanner.side === CaptureSide.Front && scanner.state === ScannerState.Ready;
}

export async function captureFront(scanner: LindeIdScanner): Promise<void> {
  if (canCaptureFront(scanner)) await scanner.capture();
}
```

Conecta `captureFront` al botón **Capturar frente**. Habilita el botón con `canCaptureFront` y desactívalo mientras se ejecuta la llamada. Si la calidad obliga a corregir la foto, muestra la indicación de la cámara y ofrece un reintento. La configuración de ejemplo habilita el disparo manual en `ScannerState.ActionRequired`; puedes ofrecer un botón separado que llame a `scanner.capture()` con el mismo lado activo.

Cuando el scanner cambie a `ScannerState.Preview`, pasa a [revisar la foto](../revisar-foto/). La captura manual aún está en el navegador.
