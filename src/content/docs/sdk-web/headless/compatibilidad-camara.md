---
title: Compatibilidad de cámara
description: Integra una cámara web adaptable para capturar documentos en Android y iPhone.
sidebar:
  order: 2.1
---

El SDK Web adapta la captura documental a las funciones de cámara que expone el navegador del móvil. Tu aplicación puede ofrecer el mismo flujo en **Android y iPhone** desde el navegador, sin instalar una app ni mantener integraciones de cámara por cada sistema operativo.

## Una integración de cámara para tu alta

- **Encuadre guiado.** El SDK muestra indicaciones durante la captura. Puedes reutilizar `ScannerCamera` o presentar las indicaciones con `onCaptureFeedback` en [tu propia interfaz Headless](../configuracion/).
- **Captura adaptable.** El SDK aprovecha el enfoque continuo y el aviso de fotograma cuando están disponibles. Si el navegador carece de estas funciones, puede continuar con las capacidades de su cámara.
- **Recuperación del permiso.** Si el usuario deniega el acceso, tu aplicación puede explicar cómo habilitarlo y ofrecer un reintento desde el mismo flujo.

## Autozoom, enfoque y recorte

**La cámara del SDK no aplica zoom automático.** El encuadre adaptable, la selección de lente y el recorte son operaciones distintas:

| Operación          | Cómo funciona                                                                                                                                                                                                                                                                                                                                                       |
| ------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Selección de lente | Para documentos, el SDK prefiere la cámara trasera. Con `autoFocus` activado, si la lente elegida declara únicamente enfoque manual, puede probar hasta tres alternativas expuestas por el navegador. Conserva una cámara trasera que anuncie enfoque continuo o de toma única. Si ninguna cumple, vuelve a solicitar la cámara trasera preferida por el navegador. |
| Enfoque            | En el vídeo activo, el SDK solicita enfoque continuo si está anunciado. Si el navegador rechaza el ajuste o se agota el tiempo de espera, el vídeo sigue con el enfoque que ofrece la cámara.                                                                                                                                                                       |
| Encuadre y recorte | La guía se ajusta al documento detectado. Al leer el vídeo, el SDK toma una región centrada con la proporción de la vista y reduce la resolución si supera el límite de la captura. El análisis puede corregir la perspectiva a partir de las cuatro esquinas.                                                                                                      |

Si el documento se ve muy pequeño, acércalo de forma gradual. Si queda borroso, aléjalo un poco hasta recuperar nitidez. Mantén visibles las cuatro esquinas y sigue las indicaciones del encuadre. Estas indicaciones funcionan tanto con los componentes del SDK como con una interfaz Headless que se suscriba a `onCaptureFeedback`.

## Comportamiento por escenario

| Situación                       | Comportamiento                                                                                                                                                       |
| ------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Cédula en un navegador móvil    | El adaptador solicita vídeo y prefiere la cámara trasera. El navegador elige la cámara disponible.                                                                   |
| Enfoque automático              | El SDK solicita el enfoque continuo si la cámara lo anuncia. Si el dispositivo rechaza la solicitud o esta agota su tiempo, la captura sigue disponible.             |
| Lectura del siguiente fotograma | Usa el aviso de fotograma del navegador cuando está disponible. Si falta, espera un intervalo antes de leer el vídeo.                                                |
| Permiso denegado                | El adaptador devuelve `ScannerErrorCode.CameraDenied`. La aplicación puede explicar cómo habilitar el permiso del sitio y permitir que el usuario vuelva a intentar. |
| Escritorio                      | El flujo documental ofrece el [traspaso al móvil por QR](../qr/) si la app lo configuró. Las señales del navegador orientan el flujo.                                |
| Pasaporte                       | El [ejemplo de pasaporte](../pasaporte/) usa una foto JPG o PNG de la página de datos mediante el selector del navegador.                                            |
| Prueba de vida                  | La disponibilidad y los requisitos de cámara dependen del proveedor que conectaste. Consulta [Prueba de vida personalizada](../prueba-de-vida/).                     |

## Alcance validado

- **Chromium y WebKit automatizados.** Se comprobó la recuperación después de una denegación simulada, la liberación del vídeo al salir y el comportamiento con o sin funciones de enfoque y aviso de fotograma.
- **Perfiles móviles emulados.** Las vistas Standalone y Embedded se revisaron con perfiles Pixel 7 e iPhone 15. Los tests de captura usan imágenes y cámaras sintéticas.
- **Dispositivos físicos.** Falta confirmar el permiso del sistema, la selección de lente, el enfoque y el regreso al alta en los modelos y navegadores que vaya a ofrecer tu aplicación.

## Cómo usarla en tu integración

Sirve la captura por HTTPS, abre el alta en el navegador móvil y conserva el elemento `<video>` al cambiar entre frente, revisión y reverso. Si el usuario deniega el permiso, ofrece volver a intentarlo después de habilitar la cámara en los permisos del sitio. Al salir de la verificación, llama a `dispose` para liberar recursos.

Sigue la [lista de pruebas en Android e iOS](/inicio/integracion/#prueba-en-android-y-ios) para comprobar esas acciones con una cámara física.
