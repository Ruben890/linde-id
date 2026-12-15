---
title: Configurar Headless
description: Inicializa el Scanner Web en Headless y conecta la sesión, el vídeo, las indicaciones de captura y la limpieza de recursos.
sidebar:
  order: 2
---

Si tu backend es ASP.NET Core, sigue primero [SDK de backend para el Scanner](/conector/backend-scanner/) para instalarlo, registrar las rutas y emitir la credencial temporal.

Crea una instancia por intento. Prepara el [proveedor de sesiones](/inicio/integracion/#conecta-el-navegador), un elemento de vídeo y la URL pública de la API con su versión.

Puedes reutilizar el backend del [ejemplo ejecutable Standalone con .NET](/sdk-web/standalone/#levanta-el-ejemplo-con-net). Conserva el proveedor de sesiones y cambia el modo a `LindeIdMode.Headless`.

## Elige cómo construir la cámara

| Opción                                     | Qué usas                                                                                                                                                                                                                             |
| ------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Interfaz 100 % propia                      | Tu `<video>`, tus controles y tus indicaciones. El SDK sigue gestionando el stream, la sesión y la captura. Para controlar el dispositivo desde tu propio código, implementa `CameraAdapter` y pásalo con `builder.camera(adapter)`. |
| Componentes del SDK en React               | `DniScannerCamera` para cédula, `ScannerCamera` para escoger la guía y `PassportScannerCamera` para una vista guiada de pasaporte.                                                                                                   |
| Vista del SDK en JavaScript, Angular o Vue | Usa `createScannerCamera` y entrega `view.video` al Builder, o usa `<linde-id-scanner-camera>` desde `@linde-id/scanner-web/ui`. Consulta el [ejemplo JavaScript](/sdk-web/referencia/#ejemplo-con-javascript).                      |

## Configuración con tu propio vídeo

```html
<video id="document-camera" muted playsinline aria-describedby="camera-help"></video>
<p id="camera-help" role="status"></p>
```

```ts
import {
  createLindeIdSDK,
  LindeIdMode,
  type LindeIdSdkOptions,
  type LindeIdScanner,
} from '@linde-id/scanner-web';

export function configureHeadless(
  video: HTMLVideoElement,
  help: HTMLElement,
  apiBaseUrl: string,
  sessions: LindeIdSdkOptions['sessions'],
  render: (scanner: LindeIdScanner) => void,
  events: LindeIdSdkOptions['events'] = {},
) {
  let detach = () => {};

  function connect() {
    const scanner = sdk.scanner;
    if (!scanner) return;
    detach();
    const removeFeedback = scanner.onCaptureFeedback(({ message }) => {
      if (help.textContent !== message) help.textContent = message;
    });
    const removeEvents = scanner.on(() => render(scanner));
    detach = () => {
      removeFeedback();
      removeEvents();
    };
    render(scanner);
  }

  const sdk = createLindeIdSDK({
    mode: LindeIdMode.Headless,
    sessions,
    configureScanner: (builder) => {
      builder.apiBaseUrl(apiBaseUrl).video(video).automaticCapture(false).manualCaptureRetry();
    },
    events: {
      ...events,
      onSessionCreated(session) {
        connect();
        events.onSessionCreated?.(session);
      },
      onSessionResumed(session) {
        connect();
        events.onSessionResumed?.(session);
      },
    },
  });

  return {
    sdk,
    dispose() {
      detach();
      sdk.dispose();
    },
  };
}
```

Llama a esta función con el vídeo montado. Mantén ese elemento y la instancia al cambiar de pantalla. Pasa una función `render` que actualice tu vista con `scanner.state`, `scanner.side` y `scanner.previewUrl`. Registra las indicaciones antes de que el SDK abra la cámara y llama a `dispose` al salir del alta.

El ejemplo configura captura manual para incluir una revisión antes de subir la foto. Sirve la aplicación por HTTPS para usar la cámara del móvil. Consulta [compatibilidad, selección de lente y autozoom](../compatibilidad-camara/). [Iniciar con un documento](../documento/).
