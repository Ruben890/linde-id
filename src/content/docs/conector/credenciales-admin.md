---
title: Obtener credenciales desde Admin
description: Encuentra el Tenant ID y genera las credenciales del Scanner y del Conector de Linde ID.
sidebar:
  order: 0
---

Entra al portal **Admin de Linde ID** con un usuario administrador. Abre **Apps**, localiza tu aplicación y pulsa
**Ver detalle** en el entorno que vas a integrar. Usa el mismo entorno para la API, las credenciales y el
Conector. Las capturas muestran datos de demostración.

## Copiar el Tenant ID

En la parte superior del detalle, copia el UUID que aparece bajo **Tenant ID**. **ID de la app** identifica la
aplicación que agrupa los entornos. El **Tenant ID** identifica el entorno seleccionado y es el valor que usa
el adaptador del ejemplo para aceptar solicitudes de ese entorno.

<img src="/admin-setup/tenant-id.webp" alt="Detalle de una app en Admin con el ID de la app, el entorno QA y el Tenant ID en campos separados." width="1000" height="784" decoding="async">

En el `appsettings.json` del worker, asigna ese UUID a `TenantId` dentro de la sección `Issuer`.
El código lee `builder.Configuration["Issuer:TenantId"]`. `IssuerCompany` guarda el UUID
para que el adaptador lo compare con `document.TenantId`. Ese ajuste pertenece al adaptador de ejemplo.

## Generar la API key del Scanner

1. En el detalle abre **API keys** y pulsa **Generar API key**.
2. Selecciona el entorno donde vas a usar la clave, pulsa **Continuar** y define los días de validez.
3. Revisa el entorno, la vigencia y los permisos. Pulsa **Generar clave**.
4. En la lista del entorno correspondiente, pulsa **Copiar clave**. Guarda el valor en los secretos del backend.

<img src="/admin-setup/api-key-entorno.webp" alt="Asistente Generar API key de Admin en el paso Entorno, con QA seleccionado." width="1000" height="1078" loading="lazy" decoding="async">

<img src="/admin-setup/api-key-copiar.webp" alt="Lista de API keys en QA con la acción Copiar clave junto a la credencial emitida. El secreto permanece oculto." width="1000" height="834" loading="lazy" decoding="async">

Para Standalone, Embedded o Headless con Scanner HTTP, el backend usa esa clave en `ScannerHttp:ApiKey`.
El navegador recibe una credencial de captura temporal emitida por el backend.

## Crear la credencial del Conector

En el detalle del entorno abre **Conectores**. Pulsa **Crear conector · 30 días**. Toma el identificador de la
columna **Conector** y pulsa **Copiar token** en su fila. Ese identificador y el token se configuran juntos en
el worker que atiende consultas al emisor. El Gateway debe estar habilitado en ese entorno.

<img src="/admin-setup/credencial-conector.webp" alt="Sección Conectores de Admin con el identificador en la columna Conector y la acción Copiar token." width="1000" height="761" loading="lazy" decoding="async">

## Dónde va cada valor

[Configura el SDK de .NET en `appsettings.json`](/inicio/descargas/#gateway-de-net). La notación `Sección:Clave` indica dónde se lee cada valor. Guarda los tokens y las claves de API en el proveedor de secretos.

| Valor                           | De dónde sale                                                                                        | Dónde se configura                                                                                                                                |
| ------------------------------- | ---------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| UUID del entorno                | **Tenant ID** en el detalle de Admin.                                                                | `Issuer:TenantId` en el worker del [ejemplo de Conector](/conector/ejemplo/).                                                                     |
| API key de verificación         | **API keys → Copiar clave** en Admin.                                                                | `ScannerHttp:ApiKey` en los secretos del backend ASP.NET Core que sirve al Scanner.                                                               |
| Origen de la API                | **API del entorno** en Admin cuando aparece, o el origen que te entrega el operador.                 | `ScannerHttp:Gateway` en ese backend, por ejemplo `https://qa.linde.example`. Configura la versión en `ScannerHttp:ApiVersion`, por ejemplo `v1`. |
| URL pública del Scanner         | Origen de Linde ID accesible al navegador más la versión, por ejemplo `https://qa.linde.example/v1`. | `builder.apiBaseUrl(...)` en el SDK Web. En el ejemplo Standalone, el backend entrega esa URL mediante la configuración pública.                  |
| ID del Conector                 | Columna **Conector** en Admin.                                                                       | `Connector:Id` en el worker.                                                                                                                      |
| Token del Conector              | **Conectores → Copiar token** en Admin.                                                              | `Connector:Token` en los secretos del worker.                                                                                                     |
| Origen del Gateway del Conector | El operador del entorno proporciona la URL y el transporte habilitado.                               | `Connector:Gateway` en el worker. gRPC es el predeterminado. Usa `Rest` en `Connector:Transport` si el operador habilitó REST long polling.       |

Las credenciales del emisor se configuran en el cliente autorizado de tu organización. Si mantienes Scanner HTTP y
el Conector en el mismo proceso, conserva las secciones independientes `ScannerHttp`, `Connector` e `Issuer`.
