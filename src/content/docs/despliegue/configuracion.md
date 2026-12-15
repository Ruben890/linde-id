---
title: Configuración de AWS, appsettings y SDK
description: Configura Linde ID por entorno, desde appsettings y AWS S3 hasta las opciones del Scanner Web y el Conector .NET.
---

## Backend

`appsettings.json` define los valores comunes. Los archivos por ambiente contienen diferencias. Usa `__` para representar `:` en las variables, por ejemplo `Api__Version`. El servidor admite secretos por archivo con `Secrets__Directory`. Reinicia el servicio después de cambiar un valor que se enlaza al arrancar.

| Sección                                  | Para qué sirve                                                                                                       |
| ---------------------------------------- | -------------------------------------------------------------------------------------------------------------------- |
| `Api:Version`                            | Prefijo de rutas públicas. Predeterminado `v1`.                                                                      |
| `Deployment:Environment`                 | Entorno de emisión y uso de credenciales de la app. Define este valor fuera de Development.                          |
| `Processing:Role`                        | Selecciona la composición de API y consumidores. `Integrated` incluye el procesamiento en el host.                   |
| `ConnectionStrings:Identity`, `Database` | Conexión, timeout y tamaño del pool PostgreSQL. Guarda la conexión en servidor.                                      |
| `Encryption`                             | Llave activa, claves anteriores y clave de búsqueda. Conserva el material necesario para leer datos existentes.      |
| `Captures`                               | Almacenamiento, Kafka, permisos de carga, máximo de imágenes e intentos, limpieza y diagnóstico.                     |
| `Documents`                              | Región Textract, timeout, capacidad de documentos y grupos de procesamiento.                                         |
| `Scanner`                                | Firma de tokens, duración de sesión del navegador, QR y orígenes permitidos.                                         |
| `Gateway`                                | Redis, leases, long polling, catálogo y entrega de eventos de la organización.                                       |
| `Admin`                                  | Identidad de instalación, sesiones, límites de acceso y recuperación. Configura credenciales solo en la red privada. |
| `RekognitionLiveness`                    | Región, rol de streaming, umbrales y variante del reto.                                                              |
| `LivenessResult`                         | Credencial hasheada para el endpoint interno de resultados de un integrador autorizado.                              |
| `Telemetry`                              | Endpoint OTLP, muestreo y límites de exportación. El visor local queda separado.                                     |

## AWS por servicio

- **S3.** Usa `Captures__Container` para el nombre y `Captures__S3__Region` para la región. En producción establece `Captures__LocalEmulator=false` y deja el endpoint personalizado vacío. Las notificaciones del bucket deben llegar por un puente privado autenticado. Las claves se autorizan solo para los prefijos necesarios.
- **Textract.** `Documents__AwsRegion` elige su región independientemente de S3. Otorga al rol las operaciones que usa el adaptador y mide relecturas y concurrencia antes de publicar la demo.
- **Rekognition.** `RekognitionLiveness__Enabled` registra el adaptador. Configura `Region`, `LivenessConfidence`, `FaceSimilarity`, `TimeoutSeconds` y `StreamingRoleArn` bajo el mismo prefijo. El rol servidor debe poder crear y consultar desafíos y comparar rostros. El rol de streaming se restringe al inicio del reto, con STS y expiración. `EnableLightChallenge` es `false` por defecto. `Profile` permite seleccionar un perfil en instalaciones locales. Los endpoints actuales de desafío del navegador están limitados a Development. En producción el punto de integración vigente es el resultado firmado del proveedor por backend.

## SDK Web y BFF

| Variable                                         | Alcance                                                                                                             |
| ------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------- |
| `SCANNER_PUBLIC_API_BASE_URL`                    | Base HTTP pública opcional al compilar la librería. `.apiBaseUrl(...)` de la app tiene prioridad.                   |
| `SCANNER_API_ORIGIN`, `SCANNER_PREVIEW_PORT`     | Origen API y puerto para la vista previa local.                                                                     |
| `VITE_SCANNER_PASSPORT`, `VITE_SCANNER_LIVENESS` | Opciones públicas de compilación del demo. La autorización efectiva de documento y desafío corresponde al servidor. |
| `BFF_API_ORIGIN`, `BFF_API_VERSION`              | Origen privado y versión de rutas que usa el servidor BFF.                                                          |
| `BFF_REKOGNITION_LIVENESS`                       | Habilita el adaptador facial del demo de desarrollo cuando el backend también lo permite.                           |

Los valores `VITE_*` se incorporan al código público. En ellos solo van valores que el navegador puede conocer. Conserva API keys y secretos en el servidor de la organización.

## Conector .NET

[Configura el SDK de .NET en `appsettings.json`](/inicio/descargas/#gateway-de-net) y pasa `builder.Configuration` al registrarlo. Cada ruta `Sección:Clave` corresponde a una propiedad dentro de esa sección. Carga `Connector:Token` y `ScannerHttp:ApiKey` desde un proveedor de secretos.

- `Connector:Gateway`: obligatorio, URL del host de gRPC o REST.
- `Connector:Id` y `Connector:Token`: identidad y secreto emitidos para el conector.
- `Connector:ApiVersion` y `Connector:AllowLoopbackHttp`: versión de API y excepción HTTP de loopback para desarrollo.
- `Connector:QueryTimeoutSeconds`, `ExchangeTimeoutSeconds`, `CountriesTimeoutSeconds`, `ConnectionLifetimeSeconds`, `DocumentTagsTimeoutSeconds` y `DocumentTagsRetrySeconds`: todos pertenecen a la sección `Connector` y controlan los plazos de consultas, transporte, catálogo o clasificación.
- `ScannerHttp:Gateway`: obligatorio al activar el módulo HTTP optativo. El host consumidor carga su configuración y sus secretos.
