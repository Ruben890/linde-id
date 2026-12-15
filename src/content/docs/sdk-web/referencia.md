---
title: Referencia del SDK Web
description: Configuración, componentes, cámaras, temas y ciclo de vida del SDK Web.
sidebar:
  order: 3.4
---

Usa esta referencia para saber qué importar, qué opciones puedes cambiar y qué debes conectar desde tu aplicación. Los ejemplos usan el SDK Web 1.0.0.

- [Configurar el flujo y sus eventos](#fachada-de-onboarding)
- [Cambiar el tema, los textos y los componentes](#personalización-de-la-ui)
- [Montar y conectar una cámara](#cámara-reutilizable)
- [Elegir componentes independientes](#componentes-independientes)
- [Configurar el Builder de captura](#builder-por-responsabilidad)

## Qué importar

| Entrada de `@linde-id/scanner-web` | Qué contiene                                                                                                                            |
| ---------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| Paquete principal                  | Fachada de onboarding, Builder, motor de captura, sesiones, adaptadores, tipos y cámara DOM.                                            |
| `/ui`                              | Elementos web y componentes React de captura, revisión, validación y errores. Importar esta entrada registra los elementos web del SDK. |
| `/liveness`                        | Panel y estados visuales para una prueba de vida integrada con un proveedor facial.                                                     |
| `/liveness.css`                    | Hoja de estilos del panel facial para la aplicación que lo monta.                                                                       |

El motor Rust se distribuye como WebAssembly (WASM), código que ejecuta el navegador. El paquete es privado en el repositorio. Para consumirlo, usa el [paquete distribuido](/inicio/descargas/) o un registro autorizado.

Instala `react` 19 si usas los componentes React del SDK en tu app. En un proyecto TypeScript que
comprueba las declaraciones del paquete, instala `@types/react` 19 también para Standalone,
Embedded o Headless. Los tipos públicos incluyen los puntos de personalización del UI Kit.

```sh
pnpm add -D @types/react@19
```

## Fachada de onboarding

`createLindeIdSDK(options)` crea una instancia de `LindeIdSdk`. Usa [Standalone](/sdk-web/standalone/) para una página dedicada, [Embedded](/sdk-web/embedded/) para un paso dentro de tu alta y [Headless](/sdk-web/headless/) para pantallas propias.

| Opción                                  | Qué hace                                                                                                                                                                           |
| --------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `mode`                                  | Elige la modalidad. Por defecto, Standalone.                                                                                                                                       |
| `documentTypes`                         | Decide qué perfiles puede seleccionar el usuario. La fachada admite cédula o DNI y pasaporte por defecto. La política del servidor también debe admitirlos.                        |
| `features.documentNumberScreen.enabled` | Muestra el formulario de número en los modos con interfaz. Por defecto está habilitado. Si tu aplicación recoge el número, desactívalo y llama a `receiveDni` o `receivePassport`. |
| `routing.enabled`, `basePath`, `routes` | Reflejan el paso del SDK en la URL. Standalone activa esta opción por defecto. Embedded puede conservar el router del alta. Las claves de `routes` usan `LindeIdStep`.             |
| `sessions.create(input, signal)`        | Pide una credencial temporal al servidor. Recibe el perfil, el documento declarado y la clave de idempotencia.                                                                     |
| `sessions.resume(reference, signal)`    | Adaptador opcional para recuperar un intento autorizado con una referencia opaca.                                                                                                  |
| `configureScanner(builder)`             | Configura la API, la cámara, el QR o las reglas de captura antes de crear el scanner.                                                                                              |
| `appearance` y `events`                 | Configuran la presentación y las funciones que la aplicación ejecuta al recibir cambios del SDK.                                                                                   |

`mount(container)` monta la UI incluida en Standalone o Embedded. En Headless la aplicación conecta sus propias vistas. `receiveDni` y `receivePassport` declaran el documento e inician la sesión y el scanner. `dispose()` libera la instancia al salir. Consulta [onboarding y eventos](/sdk-web/onboarding/) para conectar transición de paso, progreso, recuperación y `onCompleted`. Usa este último para continuar después de la confirmación del servidor.

## Personalización de la UI

Pasa las opciones visuales a `appearance` en `createLindeIdSDK`. Si construyes el scanner directamente, usa `builder.ui()`, `builder.theme()`, `builder.texts()` y `builder.localization()`.

### Opciones del contenedor

| Opción              | Qué cambia                                                                                                            |
| ------------------- | --------------------------------------------------------------------------------------------------------------------- |
| `layout`            | `ScannerUiLayout.Card` presenta la tarjeta completa. `ScannerUiLayout.Embedded` se adapta al contenedor de tu página. |
| `logoUrl`           | Sustituye el escudo de cabecera por una imagen HTTPS o una ruta del mismo origen.                                     |
| `logoFile`          | Usa un archivo PNG, SVG o JPEG elegido localmente. Escoge esta opción o `logoUrl`.                                    |
| `showHeader`        | Muestra la cabecera con logo y nombre.                                                                                |
| `showProgress`      | Muestra el progreso incluido o el componente de progreso que proporciones.                                            |
| `showDocumentIcons` | Muestra las ilustraciones del documento en las pantallas que las incluyen.                                            |
| `showPhotoPreview`  | Habilita la revisión visual de una captura manual y su `previewUrl`.                                                  |
| `showErrorCode`     | Muestra el código técnico junto a la explicación del error.                                                           |
| `icons`             | Cambia ilustraciones concretas mediante fábricas locales de elementos DOM identificadas por `ScannerIcon`.            |

Las opciones `showHeader`, `showProgress`, `showDocumentIcons`, `showPhotoPreview` y `showErrorCode` se comportan como habilitadas de fábrica. Para personalizar un icono, usa una ranura como `ScannerIcon.DocumentFront`, `Passport`, `Qr`, `CaptureFrame` o `Success`. La fábrica recibe el `Document` que debe usar para crear el elemento.

### Tema, textos e idiomas

| Campos                                                        | Qué cambian                                           |
| ------------------------------------------------------------- | ----------------------------------------------------- |
| `primaryColor`, `primaryTextColor`                            | Acciones principales, acentos y texto de los botones. |
| `backgroundColor`, `surfaceColor`, `softColor`, `borderColor` | Fondo, superficies, ayudas y bordes.                  |
| `textColor`, `mutedColor`                                     | Texto principal y secundario.                         |
| `errorColor`, `errorTextColor`                                | Fondo visual del error y su texto.                    |
| `cameraColor`, `cameraTextColor`, `overlayColor`              | Fondo de cámara, guías y superposición.               |
| `fontFamily`, `frameRadius`                                   | Tipografía y radio, en píxeles, entre 0 y 64.         |

Los colores del tema se expresan en hexadecimal de seis dígitos. En `texts` puedes ajustar claves de `ScannerTexts`, como `brand`, `welcomeTitle`, `begin`, `documentTitle` y `validatingTitle`. Usa `localization.language` para elegir el idioma, `defaultLanguage` para el respaldo, `detectDeviceLanguage` para la preferencia del navegador y `resources` para añadir textos por idioma. `localizationAdapter` permite resolver esos textos con tu propia implementación. La ayuda de cámara sigue siendo necesaria en tu flujo.

### Sustitución de componentes

Configura `appearance.components` para cambiar una parte de la UI incluida. Si montas `<linde-id-scanner>` directamente, asigna los componentes a la propiedad `components` del elemento.

| Ranura                                     | Qué recibe y qué puedes hacer                                                                                                                                |
| ------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `header`                                   | `ScannerHeaderProps` con textos y scanner opcional. Usa tus propios encabezado y marca.                                                                      |
| `progress`                                 | `{ stage: ViewStage }`. Muestra el paso actual según el estado del SDK.                                                                                      |
| `button`                                   | `ScannerButtonProps`. Conserva `onClick`, `type`, `disabled`, atributos accesibles y contenido del botón.                                                    |
| `passportTakePhoto`, `passportUploadPhoto` | `ScannerPassportPhotoButtonProps`. Conserva `htmlFor` para activar el input correcto y aplica tus estilos.                                                   |
| `screens[ViewStage.*]`                     | `ScannerScreenProps`. Reemplaza una pantalla. Su `model` entrega textos, estado y acciones.                                                                  |
| `onBackRequested`, `requestNewSession`     | Acciones del UI Kit para solicitar volver o iniciar una sesión nueva. En la fachada Embedded, usa `events.onBackRequested` para conectar el router del alta. |

Por ejemplo, puedes reemplazar solo la pantalla identificada por `ViewStage.Error` y reutilizar las demás. El [ejemplo Embedded](/sdk-web/embedded/#personaliza-las-pantallas-del-sdk) combina tema, textos, botón y progreso en la misma configuración.

```ts
import { ScannerUiLayout, type LindeIdSdkOptions } from '@linde-id/scanner-web';

export const appearance = {
  layout: ScannerUiLayout.Embedded,
  showHeader: true,
  showErrorCode: false,
  localization: { language: 'es', defaultLanguage: 'es' },
  texts: { brand: 'Alta de clientes', welcomeTitle: 'Confirma tu identidad' },
  theme: { primaryColor: '#8FA2B8', primaryTextColor: '#182F3C' },
} satisfies NonNullable<LindeIdSdkOptions['appearance']>;
```

## Cámara reutilizable

La vista de cámara presenta el vídeo, el encuadre y las indicaciones de calidad. El scanner gestiona la sesión, los permisos y la captura. Conecta los dos mediante el mismo elemento `video`.

| Entrada                                                    | Cuándo usarla                                                                                                                                                                                                       |
| ---------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `ScannerCamera` de `/ui`                                   | En React, cuando quieres elegir la guía con `preset` y conectar la instancia activa con `scanner`. `videoRef` entrega el vídeo interno, `showOutline` controla el encuadre y `colors` colorea los estados visuales. |
| `DniScannerCamera` de `/ui`                                | Usa `side={CaptureSide.Front}` o `side={CaptureSide.Back}` para el documento nacional. El lado visual debe coincidir con el paso activo de la sesión.                                                               |
| `PassportScannerCamera` de `/ui`                           | Usa el marco de la página de datos del pasaporte. Para un flujo de carga de foto, usa los controles de pasaporte.                                                                                                   |
| `ScannerCameraElement` de `/ui`                            | En DOM, Angular o Vue, trabaja con `<linde-id-scanner-camera>` y asigna las propiedades `config` y `scanner` al elemento.                                                                                           |
| `createScannerCamera(host, options)` del paquete principal | Crea la vista desde JavaScript sin React. Expone `video`, `help`, `bind`, `unbind`, `setPreset`, `setPresentation` y `dispose`.                                                                                     |
| `BrowserCamera` y `CameraAdapter` del paquete principal    | El adaptador controla el acceso a la cámara. Úsalos al cambiar el mecanismo de captura.                                                                                                                             |

Los valores de `ScannerCameraPreset` son `Generic`, `DniFront`, `DniBack`, `Passport` y `Selfie`. `Generic` sigue el perfil y lado activos. `Selfie` guía el encuadre. El reto de prueba de vida se conecta por separado. En 1.0.0, `showHelp` se aplica mediante `ScannerCameraElement.config` o `setPresentation`. El wrapper React no reenvía esa opción.

### Ejemplo con JavaScript

```ts
import {
  createScannerCamera,
  LindeIdScanner,
  ScannerCameraPreset,
  type ScannerCredential,
} from '@linde-id/scanner-web';

export async function openDocumentCamera(
  host: HTMLElement,
  apiBaseUrl: string,
  credential: ScannerCredential,
) {
  // La credencial viene de tu servidor y corresponde a un documento ya declarado.
  const view = createScannerCamera(host, {
    preset: ScannerCameraPreset.Generic,
    showHelp: true,
    showOutline: true,
  });
  const scanner = LindeIdScanner.builder()
    .apiBaseUrl(apiBaseUrl)
    .sessionCredential(credential)
    .video(view.video)
    .useDefaultUi(false)
    .automaticCapture(false)
    .build();

  view.bind(scanner);

  function dispose() {
    view.dispose();
    scanner.dispose();
  }

  try {
    await scanner.start();
    return { scanner, dispose };
  } catch (error) {
    dispose();
    throw error;
  }
}
```

En una aplicación real, llama a esta función desde una acción del usuario. Usa HTTPS para la cámara y deja la referencia del vídeo montada mientras cambian sus pantallas. Si el scanner pasa a escritorio, encamina el flujo por QR. En React, consulta el [flujo Headless con `videoRef`](/sdk-web/headless/flujo-completo/).

## Componentes independientes

Usa estas piezas para componer pantallas propias. Algunos componentes solo dibujan información. Los que reciben `model` dependen del contexto de una pantalla del UI Kit.

### Captura, revisión y archivos

| Componente de `/ui`          | Entrada y uso                                                                                                       |
| ---------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| `ScannerDocumentFrame`       | Dibuja el marco de documento. Puede recibir `corners` normalizadas, `color`, `cornerColor` y `className`.           |
| `ScannerPassportFrame`       | Dibuja la guía de la página de datos con las mismas opciones de marco.                                              |
| `ScannerFaceOval`            | Dibuja el óvalo de posición con `color` y `className`.                                                              |
| `ScannerCaptureScreen`       | Pantalla incluida que recibe `ScannerScreenProps`, con un modelo visual y el scanner de su sesión.                  |
| `ScannerCaptureProgress`     | Indicador durante la preparación de la foto. Recibe `label`, `barLabel` y clases opcionales.                        |
| `ScannerPhotoPreview`        | Muestra una foto temporal con `src`, `alt` y `className`. Usa `scanner.previewUrl` tras una captura manual.         |
| `ScannerPassportPhotoPicker` | Controles de tomar o subir la foto. Recibe `model` y `controls` opcionales en una pantalla del UI Kit.              |
| `ScannerPassportPhotoButton` | Etiqueta independiente para activar tu input de foto. Recibe `htmlFor`, `className` y texto en `children`.          |
| `ScannerButton`              | Botón que conserva los atributos y acciones nativos. Dentro del UI Kit utiliza la personalización que configuraste. |

Para una página Headless, conecta el archivo elegido a `scanner.uploadPassportPhoto(file)`. El límite predeterminado es **12 MB decimales**. Cambia solo el tamaño con `passportPhotoMaxMegabytes`. Los tipos admitidos siguen siendo **JPG y PNG**. El atributo `accept` orienta al selector y el SDK comprueba el archivo.

Este ejemplo muestra solo la revisión e invoca las acciones del scanner al repetir o confirmar.

```tsx
import type { LindeIdScanner } from '@linde-id/scanner-web';
import { ScannerButton, ScannerPhotoPreview, useScannerCapture } from '@linde-id/scanner-web/ui';

export function ReviewDocument({
  scanner,
  onError,
}: {
  scanner: LindeIdScanner;
  onError: (error: unknown) => void;
}) {
  const { reviewing, previewUrl, confirm, retake } = useScannerCapture(scanner);
  if (!reviewing) return null;

  return (
    <section>
      <h2>Revisa tu documento</h2>
      {previewUrl && <ScannerPhotoPreview src={previewUrl} alt="Foto del documento" />}
      <ScannerButton type="button" onClick={retake}>
        Repetir foto
      </ScannerButton>
      <ScannerButton type="button" onClick={() => void confirm().catch(onError)}>
        Usar esta foto
      </ScannerButton>
    </section>
  );
}
```

### Procesamiento, recuperación y retorno

| Componente de `/ui`       | Entrada y uso                                                                                                                  |
| ------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| `ScannerValidationStatus` | Recibe `label`, `message`, `loading` y `className`. Presenta la espera mientras el servidor valida.                            |
| `ScannerErrorDetails`     | Muestra el `problem` localizado devuelto por `resolveScannerProblem`. Usa `showCode` para controlar el detalle técnico.        |
| `ScannerErrorScreen`      | Pantalla de error incluida que recibe `ScannerScreenProps`. Puedes proporcionar `requestNewSession` para iniciar otro intento. |
| `AppReturnButton`         | Recibe `scanner` y muestra el retorno cuando la sesión y la configuración lo permiten.                                         |

### Prueba de vida

| Componente                               | Entrada y uso                                                                                                                                                                         |
| ---------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `ScannerLivenessPreparation` de `/ui`    | Recibe `profile` y `texts`. Muestra la preparación y las recomendaciones de iluminación y posición.                                                                                   |
| `ScannerLivenessCamera` de `/ui`         | Envuelve la cámara en `children` con ayuda localizada. Pasa `texts` y, si tienes indicaciones del detector, un `ScannerLivenessCameraHint`.                                           |
| `ScannerLivenessNotice` de `/ui`         | Presenta un aviso con `title` y `description`.                                                                                                                                        |
| `ScannerLivenessPanel` de `/liveness`    | Recibe la vista del proveedor en `camera`, `cameraHelp`, `title`, `status`, `progress`, `action` y `cancel`. También admite un componente `Progress` propio. Importa `/liveness.css`. |
| `ScannerLivenessProgress` de `/liveness` | Muestra `label`, `message` y el estado `Checking` o `Pending` mientras esperas el resultado.                                                                                          |

El backend y el proveedor ejecutan la prueba y la comparación facial. Estas piezas presentan la cámara, instrucciones y estados. Consulta [la guía de prueba de vida](/sdk-web/headless/prueba-de-vida/) para integrar la preparación, la espera y el reintento.

### Hooks de React

| Hook                                          | Uso                                                                                                                                                       |
| --------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `useLindeIdVerification(options, container?)` | Crea la fachada, monta la interfaz si proporcionas un contenedor y libera el SDK cuando el efecto termina. Mantén estable la configuración entre renders. |
| `useScannerCapture(scanner)`                  | Expone `state`, `reviewing`, `previewUrl`, `takePhoto`, `retake` y `confirm` para tu pantalla de captura.                                                 |
| `useScannerValidationProgress(scanner)`       | Devuelve el último evento de validación documental, si existe. Úsalo para mostrar el avance comunicado por el servidor.                                   |

## Builder por responsabilidad

| Grupo              | Métodos y configuración                                                                                                                                                                                                                                                                                             |
| ------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Sesión             | `apiBaseUrl` recibe la URL de la API pública, incluido el prefijo de versión. `sessionCredential` recibe la credencial temporal completa. `verificationId` y `sessionToken` permiten configurar esas dos partes por separado.                                                                                       |
| Documentos         | `documents` fija el perfil inicial. `documentTypes` habilita los perfiles de la instancia. `documentNumber` indica el número declarado. `documentCaptureValidator` añade clasificación local. `requireBackTd1Lines` activa la comprobación visual de las tres líneas del reverso ID-1 cuando el perfil lo requiere. |
| Cámara y calidad   | `video` conecta el vídeo. `camera` y `core` sustituyen adaptadores de captura y tratamiento de imagen. `qualityPolicy` ajusta los controles locales de calidad.                                                                                                                                                     |
| Disparo y revisión | `automaticCapture` viene activado de fábrica. `automaticCaptureDelayMs` admite entre 250 y 10 000 ms y usa 500 ms por defecto. `manualCaptureRetry` habilita el reintento manual. `passportPhotoMaxMegabytes` cambia el límite de tamaño de la foto original.                                                       |
| Apariencia         | `useDefaultUi` controla la interfaz incluida. `ui`, `theme`, `texts`, `localization` y `localizationAdapter` configuran su presentación.                                                                                                                                                                            |
| Continuidad        | `deviceDetector` orienta el flujo móvil o escritorio. `pairingProvider` conecta la emisión del QR. `pairingValidityMinutes` acepta de 1 a 30 minutos, con 15 por defecto. `appReturn` configura el regreso al enlace de la aplicación.                                                                              |
| Construcción       | `build()` valida la configuración y crea `LindeIdScanner`.                                                                                                                                                                                                                                                          |

### Acciones del scanner

- **Inicia y observa.** Usa `start()` para abrir o recuperar la sesión y `on(listener)` para observar cambios. Conserva la función que devuelve `on` para retirar la suscripción.
- **Captura y revisa.** Usa `capture()` para tomar la foto del lado activo, `confirmCapture()` para enviarla y `retake()` para repetir la captura. Para un pasaporte cargado, usa `uploadPassportPhoto(file)`.
- **Continúa en móvil.** `showPairing(canvas)` muestra el QR y devuelve su vencimiento. `redeemPairing` ayuda al móvil a recuperar la credencial usando el código de continuidad.
- **Recupera o cierra.** Usa `retry()` para la operación local, `retryDocument()` cuando el servidor permite repetir el intento documental, `cancel()` para cancelar la sesión y `dispose()` para liberar los recursos locales.

### Adaptadores y errores

| Entrada del paquete principal                                           | Qué hace                                                                                |
| ----------------------------------------------------------------------- | --------------------------------------------------------------------------------------- |
| `WasmCore` y `CoreAdapter`                                              | Procesan imágenes en el navegador y permiten sustituir la implementación.               |
| `HttpDocumentCaptureValidator` y `DocumentCaptureValidator`             | Conectan la clasificación de la captura. La verificación final sigue en el servidor.    |
| `renderPairing` y `redeemPairing`                                       | Dibujan y canjean el código de continuidad entre dispositivos.                          |
| `BrowserDeviceDetector` y `DeviceDetector`                              | Orientan la presentación de captura móvil o continuidad por QR.                         |
| `resolveScannerProblem`, `ScannerErrorCode` y `ScannerBackendErrorCode` | Identifican el error para presentar un mensaje traducible y una acción de recuperación. |
| `ScannerLocalizationAdapter` e `I18nextLocalizationAdapter`             | Resuelven idioma y diccionario.                                                         |

Mantén las credenciales permanentes en tu servidor. El navegador recibe solo la credencial temporal de su intento. Consulta el [ejemplo completo en Headless](/sdk-web/headless/) o vuelve a [cámara, pantallas y componentes](/sdk-web/interfaz/) para ver cómo componer las piezas en tu aplicación.
