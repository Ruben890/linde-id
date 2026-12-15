---
title: Integrar una verificación
description: Integra la verificación de identidad de Linde ID. Crea una sesión en tu backend y conecta el Scanner Web a tu aplicación.
sidebar:
  order: 1
---

Linde ID coordina la captura de documentos y devuelve el estado de una verificación a tu aplicación. Tu backend inicia el intento y consulta su resultado. El SDK Web guía la captura desde el navegador. Si tu política requiere una fuente autorizada, un conector .NET de tu organización responde las consultas documentales.

## Elige por dónde empezar

| Si necesitas…                                       | Empieza aquí                                                                      |
| --------------------------------------------------- | --------------------------------------------------------------------------------- |
| Comprobar que tu app puede abrir una sesión         | [Inicio rápido de API](/inicio/inicio-rapido/)                                    |
| Una página dedicada con la interfaz incluida        | [Standalone](/sdk-web/standalone/)                                                |
| La interfaz incluida dentro de tu alta              | [Embedded](/sdk-web/embedded/)                                                    |
| Controlar todas las pantallas y la navegación       | [Headless](/sdk-web/headless/)                                                    |
| Cambiar marca, textos, iconos o componentes         | [Personalización](/sdk-web/interfaz/) y [referencia](/sdk-web/referencia/)        |
| Integrar una fuente de identidad de tu organización | [Conector .NET](/conector/ejemplo/)                                               |
| Preparar un entorno y diagnosticar su operación     | [Instalación](/inicio/instalacion/) y [configuración](/despliegue/configuracion/) |
| Entender los límites entre aplicaciones y servicios | [Arquitectura](/arquitectura/sistema/)                                            |

El SDK se integra en la Web, incluidos los navegadores de Android e iOS. Para probar con un teléfono, usa una URL HTTPS accesible desde él. En escritorio, el flujo documental puede pasar al móvil mediante QR. Consulta la [compatibilidad de cámara](/sdk-web/headless/compatibilidad-camara/) y prueba la recuperación del permiso y la vuelta al alta en cada navegador que admita tu aplicación.

## Ruta recomendada para la primera integración

1. **Prepara la aplicación.** Necesitas acceso a un backend Linde ID, una app autorizada en Admin privado y una API key para tu servidor. Solicita a tu operador el origen público de la API, su versión y una clave con los permisos del [inicio rápido](/inicio/inicio-rapido/). Habilita cédula o pasaporte según [los documentos compatibles](/inicio/documentos/). Si operas tu propia instancia, sigue [la guía de instalación](/inicio/instalacion/).
2. **Instala el SDK Web.** Descarga el archivo `.tgz` del [paquete de la versión](/inicio/descargas/). Desde tu proyecto guárdalo, por ejemplo, en `vendor/` e instálalo con `pnpm add "$LINDE_SCANNER_WEB_TARBALL"`, donde la variable apunta al tarball descargado. Tu build debe conservar el worker y WASM. Comprueba en la pestaña Red que ambos cargan al iniciar una captura. Importa `@linde-id/scanner-web/ui` en cliente para montar Standalone o Embedded. Si usas TypeScript, instala `@types/react` 19 para los [tipos públicos del SDK](/sdk-web/referencia/#qué-importar).
3. **Conecta tu backend.** Implementa un endpoint autenticado de tu aplicación que cree el intento y entregue la credencial temporal. Los ejemplos de abajo conectan las dos llamadas de plataforma con el adaptador del navegador.
4. **Monta una modalidad.** Empieza con [Standalone](/sdk-web/standalone/). Si ya tienes un alta con sus rutas, usa [Embedded](/sdk-web/embedded/). Para pantallas propias, sigue el flujo completo de [Headless](/sdk-web/headless/).
5. **Prueba el resultado.** Usa HTTPS y un móvil de prueba. Verifica la rama documental y revisa [prueba de vida](/sdk-web/headless/prueba-de-vida/) si la política la exige. Usa `onCompleted` para avanzar en la UI y confirma el estado desde tu servidor antes de aplicar una decisión de negocio.

El flujo necesita el [conector de la organización](/conector/ejemplo/) si su política requiere comparar datos contra la fuente autorizada de la organización.

| Credencial                  | Quién la usa                     | Qué autoriza                                                       |
| --------------------------- | -------------------------------- | ------------------------------------------------------------------ |
| API key                     | Backend de la aplicación         | Crear sesiones y ejecutar operaciones según los scopes.            |
| Token de sesión del escáner | Navegador del usuario            | Capturar y consultar progreso dentro de una verificación temporal. |
| Token del conector          | Servicio .NET de la organización | Conectarse al gateway y recibir o contestar trabajos autorizados.  |
| Credenciales del emisor     | Adaptador de la organización     | Consultar la fuente autorizada de la organización.                 |

Cada despliegue puede configurar su versión HTTP. Los ejemplos usan `v1`. Conserva la clave de idempotencia al repetir la misma operación y usa una nueva para una operación diferente. Cuando la ruta exige `If-Match`, envía el ETag de la última lectura de la sesión.

El [contrato OpenAPI v1](/contratos/identity.v1.json) describe las rutas de sesión, QR, SSE, permisos de subida, estados y errores.

## Ejemplo servidor a servidor

El siguiente código va en el backend de tu aplicación. Llámalo solo después de autenticar al usuario y comprobar que el intento pertenece a su alta. La ruta `POST /api/identity/session` es de **tu aplicación**. Protege esa ruta según tu mecanismo de autenticación y entrega la respuesta con `Cache-Control: no-store`.

Tu backend debe guardar una referencia opaca y dos claves de idempotencia distintas por intento. Reutiliza esas mismas claves si repites la operación con el mismo cuerpo. Usa la clave que envía el SDK para identificar de forma idempotente la solicitud al backend anfitrión, dentro del alta autenticada. Si el usuario cambia de perfil después de crear un intento, resuelve ese cambio antes de emitir otra credencial. La URL `platformOrigin` apunta al origen de Linde ID. En este ejemplo, las rutas agregan el prefijo `/v1`.

```ts
import type { DocumentProfile, ScannerCredential } from '@linde-id/scanner-web';

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

async function postValue(
  url: URL,
  apiKey: string,
  idempotencyKey: string,
  body: object,
  signal: AbortSignal,
) {
  const response = await fetch(url, {
    method: 'POST',
    headers: {
      Authorization: `ApiKey ${apiKey}`,
      'Content-Type': 'application/json',
      'Idempotency-Key': idempotencyKey,
    },
    body: JSON.stringify(body),
    signal,
  });
  if (!response.ok) throw new Error(`La plataforma devolvió HTTP ${response.status}`);
  const result: unknown = await response.json();
  if (!isRecord(result) || result.isSuccess !== true || !isRecord(result.value)) {
    throw new Error('Respuesta de sesión inválida');
  }
  return result.value;
}

export async function createScannerSession(options: {
  platformOrigin: URL;
  apiKey: string;
  externalReference: string;
  createKey: string;
  grantKey: string;
  documentProfile: DocumentProfile;
  signal: AbortSignal;
}): Promise<ScannerCredential> {
  const { platformOrigin, apiKey, externalReference, createKey, grantKey, documentProfile, signal } = options;
  const session = await postValue(
    new URL('/v1/verifications', platformOrigin),
    apiKey,
    createKey,
    { externalReference },
    signal,
  );
  if (typeof session.verificationId !== 'string') throw new Error('Falta el identificador del intento');

  const grant = await postValue(
    new URL(`/v1/verifications/${encodeURIComponent(session.verificationId)}/scanner-token`, platformOrigin),
    apiKey,
    grantKey,
    { documentProfile },
    signal,
  );
  if (
    grant.verificationId !== session.verificationId ||
    typeof grant.secret !== 'string' ||
    typeof grant.expiresAt !== 'string' ||
    (grant.documentProfile != null && grant.documentProfile !== documentProfile)
  ) {
    throw new Error('Credencial de captura inválida');
  }

  return {
    verificationId: session.verificationId,
    secret: grant.secret,
    expiresAt: grant.expiresAt,
    documentProfile,
    documentNumberDeclared: grant.documentNumberDeclared === true,
  };
}
```

Valida que el perfil solicitado esté habilitado para la app. Guarda del lado del servidor la relación entre el alta del usuario y el identificador de verificación. En la respuesta de tu endpoint devuelve solo la credencial que necesita el SDK.

## Conecta el navegador

Esta función llama a la ruta anterior y se pasa como `sessions` al montar el SDK. El ejemplo envía el perfil al endpoint. El número declarado se mantiene en el flujo del SDK y se asocia a la sesión durante la captura.

```ts
import type { LindeIdSdkOptions, ScannerCredential } from '@linde-id/scanner-web';

export function createSessionProvider(csrfToken: string): LindeIdSdkOptions['sessions'] {
  return {
    async create({ profile, idempotencyKey }, signal): Promise<ScannerCredential> {
      const response = await fetch('/api/identity/session', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'X-CSRF-Token': csrfToken,
          'Idempotency-Key': idempotencyKey,
        },
        body: JSON.stringify({ documentProfile: profile }),
        signal,
      });
      if (!response.ok) throw new Error('No pudimos iniciar la verificación');
      return (await response.json()) as ScannerCredential;
    },
  };
}
```

El servidor de tu aplicación debe implementar el encabezado de idempotencia de esta ruta y aplicarlo al alta autenticada. El encabezado CSRF debe coincidir con el mecanismo que valida tu backend. Pasa la URL de la API pública con su versión, por ejemplo `https://identity.example.com/v1`, a `builder.apiBaseUrl`. Cuando tu aplicación y la API usan orígenes distintos, configura el acceso desde el origen de captura en la API y en el almacenamiento autorizado.

## Comprueba el flujo antes de entregarlo

| Prueba                                      | Resultado esperado                                                                                                                                          |
| ------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Cédula y pasaporte habilitados              | Cédula pide frente y reverso. Pasaporte pide la página de datos.                                                                                            |
| Permiso de cámara denegado                  | El usuario puede recuperar el permiso o usar una opción de captura permitida.                                                                               |
| Credencial expirada o conexión interrumpida | La aplicación permite iniciar un intento nuevo o recuperar uno autorizado con `sessions.resume`.                                                            |
| Prueba de vida requerida                    | La interfaz mantiene la espera hasta que el servidor confirme el resultado facial.                                                                          |
| Verificación aprobada                       | `onCompleted` permite avanzar. Tu backend consulta `GET /v1/verifications/{verificationId}` y comprueba `COMPLETED` para el intento asociado a ese usuario. |
| Verificación rechazada o pendiente          | El alta muestra el estado correspondiente y espera la decisión del servidor.                                                                                |

### Prueba en Android y iOS

Usa el navegador y la versión que admitirá tu aplicación. Abre la URL HTTPS de captura directamente en el
teléfono con una app y un documento de prueba.

1. Deniega el permiso de cámara. Comprueba que el alta conserva el intento y explica cómo conceder el permiso.
2. Habilita la cámara para el sitio desde el navegador y vuelve a intentarlo. Completa la captura y confirma
   que el navegador libera la cámara al volver al alta o salir de la página.
3. Inicia otra verificación en escritorio y abre el QR en el teléfono. Comprueba que la app sigue el mismo
   intento y que un QR usado o caducado requiere que tu aplicación genere otro.
4. Interrumpe la red durante el procesamiento, vuelve al alta y comprueba que el resultado coincide con
   la consulta de tu backend. Registra el dispositivo, el navegador y el estado final sin guardar imágenes
   ni credenciales.

Las vistas previas del portal sirven para revisar la interfaz. Para estos pasos necesitas tu aplicación
conectada a una instalación de prueba.
