---
title: Monolito modular y organización de archivos
description: Cómo se dividen módulos, capas, adaptadores y workers en el backend.
sidebar:
  order: 3
---

## Por qué un monolito modular

El backend se despliega como un host ASP.NET Core con módulos que tienen responsabilidades y contratos propios. Permite publicar y operar un solo ejecutable del backend y mantener separadas las reglas de sesión, documentos, credenciales y entrega de la organización. Verification y Documents se coordinan mediante eventos versionados. Documents y ConnectorGateway intercambian observaciones mediante un puerto cuyo adaptador integrado corre dentro del mismo proceso.

El despliegue integrado simplifica la composición y evita una llamada de red para esa entrega interna. HTTP y el procesamiento en segundo plano comparten CPU, memoria y destino ante fallos. Escalar OCR por separado requiere configurar otro host, decidir qué workers se trasladan y verificar la entrega de la organización en esa topología.

## Mapa del backend y los contratos

```text
backend/
├── src/
│   ├── Host/
│   │   └── Api/                        Composición DI, endpoints y arranque
│   ├── Commons/                        Capacidades transversales y contratos comunes
│   └── Modules/
│       ├── Auth/                       Identidad y acceso
│       ├── Company/                    Organizaciones, apps y credenciales
│       ├── Administration/             Operaciones privadas del panel
│       ├── Verification/               Sesión, captura, coordinación y SSE
│       ├── Documents/                  Extracción, perfiles y validación documental
│       └── ConnectorGateway/           Entrega y cotejo de observaciones
└── tests/
    ├── Unit.Tests/                     Reglas y contratos internos
    └── Integration.Tests/              Host, persistencia y transportes
contracts/                              OpenAPI, Protobuf y eventos versionados
sdk/                                    Scanner Web y Connector para consumidores
infrastructure/processing/              Composición, despliegue y traslado
```

## Cómo leer los árboles

Cada árbol muestra los proyectos y carpetas relevantes que existen en el repositorio. **Domain** contiene reglas y modelos de negocio. **Application** coordina casos de uso y define sus puertos. **Infrastructure** conecta persistencia, proveedores y consumidores. **Presentation**, cuando existe en el módulo, adapta HTTP, gRPC u otros puntos de entrada. El **Host API** registra dependencias y combina los módulos en el mismo proceso.

## Auth · Autenticación y recuperación

Establece quién llama y valida sus credenciales o su sesión. La propiedad de organizaciones, aplicaciones y API keys corresponde a Company.

```text
backend/src/Modules/Auth/
├── Auth.Domain/
│   └── Entities/                     Administrador y estado de su identidad
├── Auth.Application/
│   ├── Configuration/                Configuración que consume la aplicación
│   ├── DTOs/                         Datos de autenticación y recuperación
│   ├── Interfaces/                   Puertos de contraseñas, recuperación y acceso
│   ├── Services/                     Casos de uso de autenticación
│   └── Validation/                   Reglas para entradas del módulo
├── Auth.Infrastructure/
│   ├── Hosting/                      Aprovisionamiento inicial del administrador
│   ├── Persistence/                  Contextos, entidades y repositorios
│   ├── Recovery/                     Implementación de recuperación administrativa
│   └── Security/                     Autenticadores y manejo de contraseñas
└── Auth.Presentation/
    ├── Endpoints/                    Rutas de sesión del portal
    ├── Filters/                      Filtros aplicados al transporte
    └── Security/                     Esquemas y handlers de cookies, API key y Scanner
```

## Company · Organizaciones, aplicaciones y credenciales

Define la identidad de la organización, sus aplicaciones, sus credenciales y las políticas que aplican a las verificaciones. El identificador de la organización se conserva como `tenantId` en los contratos existentes.

```text
backend/src/Modules/Company/
├── Company.Domain/
│   ├── Entities/                     Cuenta, perfil, aplicación y credencial
│   ├── Enums/                        Permisos y valores cerrados del dominio
│   └── ValueObjects/                  Valores de negocio con sus invariantes
├── Company.Application/
│   ├── Configuration/                Configuración de los casos de uso
│   ├── DTOs/                         Datos de entrada y salida para organización y apps
│   ├── Enums/                        Opciones tipadas de la aplicación
│   ├── Interfaces/                   Puertos de persistencia y operaciones de organización
│   ├── Services/                     Administración de organización y credenciales
│   └── Validation/                   Validación de solicitudes y comandos
├── Company.Infrastructure/
│   ├── Persistence/                  EF Core, entidades, repositorios y transacciones
│   └── Security/                     Generación de claves y protección del perfil
└── Company.Presentation/
    └── Endpoints/                    Rutas del portal de la organización
```

## Administration · Operaciones del panel

Coordina tareas del panel privado, como roles, usuarios, accesos por entorno y variables. Usa los límites de autenticación de Auth y las operaciones de la organización de Company.

```text
backend/src/Modules/Administration/
├── Administration.Application/
│   ├── DTOs/                         Solicitudes y respuestas del panel
│   ├── Enums/                        Operaciones y estados de administración
│   ├── Interfaces/                   Puertos para consultas y comandos del panel
│   ├── Services/                     Operaciones administrativas
│   └── Validation/                   Validación por funcionalidad
├── Administration.Infrastructure/
│   ├── Persistence/                  Roles, permisos, variables y repositorios
│   └── Services/                     Implementación de comandos y consultas del espacio
└── Administration.Presentation/
    └── Endpoints/                    Rutas administrativas del módulo
```

## Verification · Sesión, captura y resultado

Es dueño del intento de verificación. Emite credenciales del Scanner, autoriza las cargas, coordina recapturas y aplica los resultados documentales y faciales al estado que consulta el cliente.

```text
backend/src/Modules/Verification/
├── Verification.Domain/
│   ├── Entities/                     Sesión, captura y credencial del Scanner
│   ├── Enums/                        Estados y valores cerrados de verificación
│   └── ValueObjects/                  Identificadores y valores del intento
├── Verification.Application/
│   ├── Configuration/                Opciones de los casos de uso
│   ├── Constants/                    Valores compartidos del módulo
│   ├── DTOs/                         Sesión, captura, Scanner y verificación facial
│   ├── Enums/                        Opciones tipadas de la aplicación
│   ├── Exceptions/                   Fallos propios de los casos de uso
│   ├── Interfaces/                   Puertos de persistencia, almacenamiento y biometría
│   ├── Services/                     Sesiones, autorización, ingesta y resultados
│   └── Validation/                   Reglas de entrada por operación
├── Verification.Infrastructure/
│   ├── Configuration/                Registros DI y opciones operativas
│   ├── Diagnostics/                  Copias diagnósticas temporales y su limpieza
│   ├── Liveness/                     Adaptadores de la integración facial
│   ├── Messaging/                    Eventos, handlers, workers, outbox e inbox
│   ├── Persistence/                  Contextos, registros y repositorios EF Core
│   ├── Resilience/                   Políticas técnicas de recuperación
│   ├── Security/                     Protección de credenciales y tokens del módulo
│   └── Storage/                      Ingesta, acceso y limpieza de capturas
└── Verification.Presentation/
    ├── DTOs/                         Formatos de entrada y salida HTTP
    ├── Endpoints/                    Sesiones, cargas y resultados
    ├── Filters/                      Validaciones y controles del transporte
    └── Mapping/                      Traducción entre HTTP y casos de uso
```

## Documents · Extracción y validación documental

Procesa la imagen que recibe de Verification. Interpreta OCR y MRZ, aplica el perfil del documento, compara las caras que correspondan y coordina la consulta de la organización a través de ConnectorGateway.

```text
backend/src/Modules/Documents/
├── Documents.Domain/
│   ├── Enums/                          Estados y resultados del dominio
│   ├── Services/                       Reglas documentales
│   └── ValueObjects/                   Valores del dominio
├── Documents.Application/
│   ├── DTOs/                           Datos que entran y salen de los casos de uso
│   ├── Interfaces/                     Puertos para almacenamiento, OCR y entrega
│   └── Services/                       Extracción y validación
└── Documents.Infrastructure/
    ├── Configuration/                  Registros DI y opciones
    ├── Hosting/                        Workers de extracción y validación
    ├── Messaging/                      Serialización, publicación y consumo de eventos
    ├── Mrz/Profiles/                   Reglas MRZ por país y documento
    ├── Ocr/Profiles/                   Diseños, campos impresos y relecturas por perfil
    ├── Persistence/                    Contextos y repositorios
    ├── Storage/                        Acceso a las capturas
    └── Transport/                      Entrega de observaciones al Gateway
```

La detección y las relecturas específicas de un país se resuelven con perfiles registrados por DI. Una nueva regla documental pertenece al perfil correspondiente. El motor OCR y el intérprete comunes consumen esos perfiles por sus interfaces.

## ConnectorGateway · Comunicación con la organización

Conecta a Linde ID con el Connector SDK del backend de la organización. Coordina trabajos, entrega observaciones al conector y coteja las atestaciones recibidas. La organización opera el adaptador que consulta su fuente.

```text
backend/src/Modules/ConnectorGateway/
├── ConnectorGateway/
│   └── Composition/                  Entrada de composición del módulo
├── ConnectorGateway.Domain/
│   ├── Entities/                     Registro, credencial, trabajo y etiqueta documental
│   └── Enums/                        Estados de entrega y del dominio del Gateway
├── ConnectorGateway.Application/
│   ├── Configuration/                Opciones de sus casos de uso
│   ├── DTOs/                         Operaciones y catálogo intercambiados
│   ├── Enums/                        Opciones tipadas de la aplicación
│   ├── Interfaces/                   Puertos de catálogo, trabajos y entrega
│   ├── Services/                     Casos de uso del Gateway
│   └── Validation/                   Validación de datos de entrada
├── ConnectorGateway.Infrastructure/
│   ├── Catalog/                     Catálogo documental e ISO y su refresco
│   ├── Delivery/                    Colas, despacho, mapeo y cotejo de observaciones
│   └── Persistence/                 Contextos y repositorios de registros y trabajos
└── ConnectorGateway.Presentation/
    ├── Endpoints/                    Rutas HTTP de intercambio y catálogo
    └── Services/                     Entrada gRPC y coordinación del transporte
```

## Cómo se ejecuta

- **`Processing:Role=Integrated`** es el modo predeterminado. El mismo host registra HTTP, ingesta, calidad, coordinación, extracción, validación y limpieza.
- **`Processing:Role=HttpOnly`** sirve HTTP sin los workers del pipeline integrado. Otra instancia integrada debe hacer avanzar las capturas.
- Cada worker pertenece a un módulo y se ejecuta como servicio hospedado. El Connector SDK vive en otro límite de despliegue, dentro del backend de la organización.

Consulta los [diagramas C4 del sistema](/arquitectura/sistema/) y el [flujo de validación y workers](/arquitectura/flujo-validacion/).
