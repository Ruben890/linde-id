---
title: Usar la plataforma paso a paso
description: Configura una app en Linde ID, genera sus credenciales y recorre una verificación documental de principio a fin.
sidebar:
  order: 2
---

## Configura tu aplicación en Admin

1. Abre el **Admin privado**, el panel donde tu equipo controla las apps y sus permisos.
2. Crea una **app**, que representa el producto que solicitará las verificaciones. Elige los documentos permitidos y el entorno que usarás.
3. Emite una **API key**, la credencial que identifica al backend de tu app cuando inicia o consulta una verificación. Entrégala al equipo de backend por un canal seguro.
4. Si compararás los documentos con una fuente propia, registra un **conector**, el servicio que corre en la organización y responde al backend de verificación. Asígnale su token independiente.
5. Si vas a agregar etiquetas de documento, revisa país, tipo y cara. Una **etiqueta** describe un diseño o variante que tu app puede usar en sus políticas.

Crea credenciales separadas para pruebas y producción. Si una clave se expone, rótala desde el panel y actualiza el servicio que la usa.

## Si integras el SDK Web

1. [Elige una modalidad](/sdk-web/modalidades/) según cuántas pantallas quieras controlar.
2. Crea la sesión desde el backend y emite su credencial temporal. Tu UI recibe esa credencial por la sesión autenticada del usuario.
3. El usuario usa el móvil para capturar la cédula o adjuntar una foto del pasaporte. En escritorio puede continuar mediante un **QR**, un código temporal que abre la captura en el teléfono.
4. El backend extrae los datos mediante **OCR**, lectura automática del texto de una imagen. Cuando corresponde, interpreta la **MRZ**, que son las líneas impresas para lectura automática al pie del documento.
5. Tras confirmar el documento, la **prueba de vida** comprueba la presencia de una persona y compara su rostro con el retrato del documento. Espera el éxito final antes de avanzar.

## Qué mostrar en situaciones frecuentes

| Situación                                         | Qué hace la aplicación                                                         |
| ------------------------------------------------- | ------------------------------------------------------------------------------ |
| El usuario ya declaró el número                   | Continúa en el SDK con el dato recibido, dentro de la sesión de tu app.        |
| El teléfono bloquea la cámara                     | Explica cómo conceder el permiso y vuelve a ofrecer la acción.                 |
| La imagen es borrosa o la MRZ no se puede leer    | Pide una nueva captura con luz uniforme y los caracteres completos a la vista. |
| La foto ya se envió y el servidor está procesando | Mantén la barra de progreso y espera un estado del servidor.                   |
| La sesión venció                                  | Solicita otra sesión al backend y mantén el contexto general de onboarding.    |
| La prueba terminó correctamente                   | Usa `onCompleted` para pasar a la siguiente etapa de la aplicación.            |

Al probar, usa una app y una fuente de prueba. Antes de abrir el flujo al público, acuerda con tu equipo qué datos guardar, su tiempo de retención y el volumen que puedes sostener.
