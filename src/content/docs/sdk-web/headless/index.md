---
title: Headless
description: Integra una pantalla a la vez con tu propia interfaz.
sidebar:
  order: 1
  label: Ejemplos por pantalla
---

En Headless tu aplicación dibuja las pantallas y controla la navegación. El SDK Web administra la sesión, la cámara documental, los controles de calidad, la subida y los eventos. Puedes usar los ejemplos con JavaScript o adaptar sus llamadas a React, Angular y Vue.

Antes de montar la primera pantalla, conecta la **creación de sesiones**. En ASP.NET Core puedes usar el [SDK de backend para el Scanner](/conector/backend-scanner/). También puedes [llamar a la API desde tu servidor](/inicio/integracion/#ejemplo-servidor-a-servidor).

## Elige la pantalla que vas a integrar

| Caso                                   | Ejemplo                                              | Cómo sabes que funcionó                                                     |
| -------------------------------------- | ---------------------------------------------------- | --------------------------------------------------------------------------- |
| Preparar el SDK y el vídeo             | [Configurar Headless](./configuracion/)              | Tu aplicación tiene una instancia y recibe el estado y las indicaciones.    |
| Comprobar soporte y permisos de cámara | [Compatibilidad de cámara](./compatibilidad-camara/) | Sabes cómo recuperar el permiso y qué probar en cada dispositivo.           |
| Elegir documento e iniciar             | [Formulario de entrada](./documento/)                | Tu backend entrega una sesión temporal.                                     |
| Escanear la cédula frontal             | [Frente de la cédula](./cedula-frente/)              | El SDK genera una foto pendiente de confirmar.                              |
| Revisar la foto                        | [Confirmar o repetir](./revisar-foto/)               | La foto se sube al confirmar o se descarta al repetir.                      |
| Escanear el reverso                    | [Reverso de la cédula](./cedula-reverso/)            | El SDK habilita la cámara en el lado correcto tras validar el frente.       |
| Fotografiar un pasaporte               | [Página de datos](./pasaporte/)                      | El SDK recibe y procesa un archivo de la página de datos.                   |
| Continuar desde escritorio             | [Código QR](./qr/)                                   | El usuario continúa el mismo intento desde el móvil.                        |
| Esperar la decisión documental         | [Validación y recaptura](./validacion/)              | Tu interfaz responde al estado del servidor.                                |
| Presentar el reto facial               | [Prueba de vida personalizada](./prueba-de-vida/)    | El proveedor termina el reto y la interfaz espera la decisión del servidor. |
| Continuar o retomar el alta            | [Resultado y recuperación](./resultado/)             | Tu backend comprueba el resultado o recupera el intento autorizado.         |

Empieza por la configuración y el formulario. Para cédula, recorre frente, revisión y reverso. Para pasaporte, pasa del formulario a la página de datos. Ambas ramas vuelven a la validación. El [flujo completo en React](./flujo-completo/) muestra cómo reunir las piezas.
