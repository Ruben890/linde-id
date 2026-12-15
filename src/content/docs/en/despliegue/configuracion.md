---
title: AWS, appsettings, and SDK configuration
description: Configure the Linde ID API, cloud adapters, Scanner Web, and the Connector.
---

Use `appsettings.json` for shared defaults and inject environment-specific values at deployment. In .NET,
double underscores represent configuration nesting. Store credentials and encryption material in the server's
secret provider. Restart the service after changing values bound at startup.

| Area               | Configuration                                                                                                         |
| ------------------ | --------------------------------------------------------------------------------------------------------------------- |
| API                | `Api__Version` and `Deployment__Environment` select the HTTP contract and credential environment.                     |
| Database           | `ConnectionStrings__Identity` supplies the approved PostgreSQL connection.                                            |
| Kafka and Redis    | `Captures__KafkaBootstrapServers` and `Gateway__Redis` point to the private services.                                 |
| AWS S3             | `Captures__Container`, `Captures__S3__Region`, and `Captures__LocalEmulator` configure private capture storage.       |
| Textract           | `Documents__AwsRegion` configures OCR, independently of S3.                                                           |
| Scanner            | `Scanner__AllowedOrigins__0` and subsequent indices permit explicit browser origins.                                  |
| Liveness           | `RekognitionLiveness__Enabled` and provider settings enable the authorized server integration.                        |
| Admin BFF          | `BFF_API_ORIGIN`, `BFF_PUBLIC_ORIGIN`, and `BFF_API_VERSION` set its internal API, visible origin, and route version. |
| Outgoing Connector | `Connector:Gateway`, `Connector:Id`, and `Connector:Token` configure the worker.                                      |

[Configure the .NET SDK in `appsettings.json`](/en/inicio/descargas/#net-gateway) and pass `builder.Configuration` to the SDK. Load `Connector:Token` and `ScannerHttp:ApiKey` from your server’s secret provider.

For copy-ready commands, see [DevOps](/en/devops/preparacion/) and
[Run API and Admin separately](/en/devops/hosts/). The
[Spanish configuration reference](/despliegue/configuracion/) lists the individual AWS SDK settings.
