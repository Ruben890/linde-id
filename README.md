# Linde ID · Instalación en un servidor

Linde ID incluye el backend .NET, Admin con su BFF, Scanner Web/Core WASM y Connector SDK.
El código se distribuye bajo la [licencia MIT](LICENSE). Las dependencias conservan sus
[avisos de licencia](LICENSE_NOTICE.txt).

## Documentación

Consulta la [documentación oficial](https://ruben890.github.io/linde-id/) para integrar Scanner Web,
configurar el conector .NET y desplegar Linde ID con Docker Compose.

## Verificación de identidad en el móvil

Con Scanner Web puedes escanear las dos caras de la cédula con la cámara o subir una foto de la
página de datos del pasaporte. Ambos videos muestran la prueba de vida y el resultado de la sesión.

|                    Cédula · Captura con cámara                     |              Pasaporte · Carga de archivo               |
| :----------------------------------------------------------------: | :-----------------------------------------------------: |
| [![Escaneo del frente y el reverso de la cédula][captura]][cedula] | [![Carga y validación del pasaporte][carga]][pasaporte] |
|             [Ver video completo · 1 min 17 s][cedula]              |       [Ver video completo · 1 min 2 s][pasaporte]       |

[captura]: .github/media/cedula.gif
[carga]: .github/media/pasaporte.gif
[cedula]: .github/media/cedula.mp4?raw=true
[pasaporte]: .github/media/pasaporte.mp4?raw=true

Los videos están en formato MP4 y sin audio. La pantalla se pone en negro mientras se abre la
galería para proteger las fotos personales.

## Elegir el paquete Docker

GitHub Actions genera dos artefactos para Linux amd64 en cada compilación de la rama de release:

| Paquete                                  | Imágenes incluidas                         | Configuración a cargo del servidor                                           |
| ---------------------------------------- | ------------------------------------------ | ---------------------------------------------------------------------------- |
| `linde-full-linux-amd64-<commit>`        | API, Admin, BFF, PostgreSQL, Redis y Kafka | S3, certificados, esquema y secretos                                         |
| `linde-application-linux-amd64-<commit>` | API, Admin y BFF                           | Los requisitos anteriores y destinos externos para PostgreSQL, Redis y Kafka |

## Levantar API y Admin por CLI

El paquete **solo aplicación** arranca API, Admin y BFF. Usa PostgreSQL, Redis y Kafka ya
aprovisionados. El **paquete completo** arranca también PostgreSQL, Redis y Kafka en la red privada
de Compose. Ambos usan un bucket privado de Amazon S3 para capturas y una identidad AWS autorizada.

Ejecuta los comandos desde el checkout de la revisión a desplegar o desde el paquete de release
descomprimido. Usa Docker Compose v2.24.4 o posterior.

### Configuración común

En los ejemplos, `/secure/linde` es un directorio privado en el servidor bajo control del operador.
Crea una copia de la plantilla por modalidad. Ejecuta este bloque una sola vez por instalación.

```sh
umask 077
install -d -m 700 /secure/linde/api-secrets
cp -n infrastructure/docker/deployment.env.example /secure/linde/application.env
cp -n infrastructure/docker/deployment.env.example /secure/linde/full.env
```

Completa estas variables en el archivo de la modalidad que vas a usar:

```dotenv
LINDE_ADMIN_BIND_ADDRESS=127.0.0.1
LINDE_ADMIN_HTTPS_PORT=8443
LINDE_ADMIN_ORIGIN=https://localhost:8443
LINDE_API_SECRETS_DIR=/secure/linde/api-secrets
LINDE_API_CERT_FILE=/secure/linde/tls/api.pfx
LINDE_API_CA_FILE=/secure/linde/tls/api-ca.pem
LINDE_ADMIN_CERT_FILE=/secure/linde/tls/admin-fullchain.pem
LINDE_ADMIN_KEY_FILE=/secure/linde/tls/admin-privkey.pem
LINDE_API_ENV_FILE=/secure/linde/api.env
LINDE_S3_BUCKET=replace-with-your-private-bucket
LINDE_S3_REGION=us-east-1
LINDE_TEXTRACT_REGION=us-east-1
```

El certificado PFX de la API necesita `api` en sus nombres DNS y la CA en PEM debe ser confiable para
el BFF. El certificado de Admin debe coincidir con `LINDE_ADMIN_ORIGIN`. En el directorio de secretos
montado por la API, suministra los archivos `Admin__BootstrapUsername`, `Admin__BootstrapPassword`,
`Scanner__SigningKey`, `Captures__WebhookKey`, `Encryption__ActiveKeyId`, `Encryption__Keys__<id>`
y `Encryption__LookupKey`. Añade `Kestrel__Certificates__Default__Password` si el PFX lo requiere.
Conserva las claves de cifrado existentes al actualizar.

La API requiere acceso a los objetos de su bucket. Si el entorno usa OCR, autoriza también
`textract:DetectDocumentText` y configura la región de Textract. Prefiere una identidad de ejecución
renovable que el contenedor pueda resolver. Si suministras una sesión temporal por archivo, provisiona
`AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` y `AWS_SESSION_TOKEN` en el archivo privado
`/secure/linde/api.env`, con permisos `0600`. Compose lo inyecta solo en el contenedor de API. Después
de renovar las credenciales del archivo, ejecuta `linde up -d --no-build --force-recreate api` con la
función de la modalidad elegida. [Cadena de credenciales del SDK de AWS para .NET](https://docs.aws.amazon.com/sdk-for-net/v4/developer-guide/creds-assign.html)

Para habilitar la subida directa desde el Scanner, añade `Scanner__AllowedOrigins__0` en `api.env`
con el origen HTTPS exacto. Configura en S3 CORS para ese origen, el método `PUT` y los encabezados
de la carga. Mantén privado el bucket. El backend integrado recibe las notificaciones de los objetos a
través del puente privado en `POST /internal/storage/s3`, autenticado con `X-Webhook-Key`.
[Configuración de CORS en S3](https://docs.aws.amazon.com/AmazonS3/latest/userguide/ManageCorsUsing.html)

### Solo aplicación con PostgreSQL, Redis y Kafka externos

Completa estos valores en `/secure/linde/application.env`:

```dotenv
LINDE_COMPOSE_PROJECT_NAME=linde-application
LINDE_KAFKA_BOOTSTRAP_SERVERS=kafka.example.invalid:9092
LINDE_REDIS_CONNECTION=redis.example.invalid:6380,ssl=true,abortConnect=false
```

Escribe la cadena de PostgreSQL en
`/secure/linde/api-secrets/ConnectionStrings__Identity`. La API lee ese archivo al arrancar.
Ejemplo con un certificado del servidor verificable desde el contenedor:

```text
Host=postgres.example.invalid;Port=5432;Database=linde;Username=linde;Password=<secreto>;SSL Mode=VerifyFull
```

Si Redis exige identidad o contraseña, guarda la cadena completa como
`/secure/linde/api-secrets/Gateway__Redis`. Ese archivo tiene precedencia sobre
`LINDE_REDIS_CONNECTION`. Usa los endpoints y puertos alcanzables desde el contenedor. La
configuración Kafka del Compose recibe la lista de brokers. La integración actual usa un listener
privado compatible con la configuración del cliente. El archivo de Compose expone únicamente
`BootstrapServers` para Kafka, sin opciones SASL ni TLS del cliente. Aplica el esquema SQL de
la revisión y crea en el Kafka externo los topics requeridos por Linde ID con la retención y replicación de ese clúster. La lista de topics está
en `infrastructure/docker/kafka/init-topics.sh` en el checkout y en el paquete completo.

```sh
linde() {
  docker compose --env-file /secure/linde/application.env \
    -f infrastructure/docker/compose.external.yaml "$@"
}

linde config --quiet
docker image load --input images.tar.gz
linde up -d --no-build --pull never --wait
linde ps
```

Desde el checkout, sustituye la carga de imágenes y el comando de arranque por
`linde up -d --build --wait`.

### Paquete completo con PostgreSQL, Redis y Kafka incluidos

Completa estos valores en `/secure/linde/full.env` y conserva también la configuración común de AWS:

```dotenv
LINDE_COMPOSE_PROJECT_NAME=linde-full
LINDE_SCHEMA_DIRECTORY=/secure/linde/sql/schema
LINDE_POSTGRES_PASSWORD_FILE=/secure/linde/postgres-password
```

Suministra los scripts SQL aprobados para la revisión. PostgreSQL los aplica al inicializar un volumen
vacío. El archivo en `LINDE_POSTGRES_PASSWORD_FILE` contiene únicamente la contraseña de PostgreSQL.
Escribe la cadena correspondiente en `/secure/linde/api-secrets/ConnectionStrings__Identity`:

```text
Host=postgres;Port=5432;Database=linde;Username=linde;Password=<mismo secreto de postgres-password>
```

Compose configura Redis en `redis:6379` y Kafka en `kafka:19092`. Si conservas un archivo
`Gateway__Redis` de una instalación externa, usa un directorio de secretos separado para la modalidad
completa. El servicio `kafka-topics` crea los topics antes de iniciar la API.

```sh
linde() {
  docker compose --env-file /secure/linde/full.env \
    -f infrastructure/docker/compose.external.yaml \
    -f infrastructure/docker/compose.bundle.yaml "$@"
}

linde config --quiet
docker image load --input images.tar.gz
linde up -d --no-build --pull never --wait
linde ps
```

Desde el checkout, usa `linde up -d --build --wait` en lugar de cargar las imágenes del paquete.
En cualquiera de las modalidades, abre [Admin](https://localhost:8443/admin/) con las credenciales de
instalación. Usa `linde down` para detener los servicios y conservar los volúmenes. Si ejecutas ambas
modalidades en el mismo servidor, asigna un puerto HTTPS y un directorio de secretos distintos a cada una.

## Integrar los SDK

- **Scanner Web y Core WASM.** Usa Node 22.13 o posterior dentro de la rama 22, pnpm 11.1.1, Rust
  1.100.0 con el target `wasm32-unknown-unknown` y `wasm-bindgen-cli` 0.2.130. Ejecuta
  `pnpm install --frozen-lockfile` y `pnpm scanner:build`. El resultado queda en
  `sdk/scanner/web/dist/`. Para generar el paquete, ejecuta
  `pnpm --filter @linde-id/scanner-web pack`.
- **Connector SDK.** Usa la versión de .NET de `global.json`. Empaqueta con
  `dotnet pack sdk/connector/Connector/Connector.csproj -c Release -o artifacts/connector-packages`.
  Empaqueta también `contracts/Connector.Contracts/Connector.Contracts.csproj` con los mismos
  argumentos. El conector se integra en el host de la empresa y abre una conexión gRPC saliente.
  Usa `sdk/connector/.env.example` como referencia y suministra el ID y token emitidos por Admin
  mediante el gestor de secretos del host.

Para las integraciones, publica las rutas necesarias de la API mediante un ingreso HTTPS confiable.
Configura el origen HTTPS del Scanner en `Scanner__AllowedOrigins__0` y en el CORS del bucket S3.
Reenvía las notificaciones de creación de objetos mediante un puente privado a
`POST /internal/storage/s3` con la clave de webhook.

## Publicar versiones de los SDK

En [GitHub Actions](https://github.com/Ruben890/linde-id/actions/workflows/sdk-publish.yaml),
**Publish SDKs** compara las versiones antes y después de cada envío a `main`. Cada SDK se publica
por separado. El tag de Git apunta al commit de la publicación y se crea cuando el registro acepta
los paquetes de ese SDK.

- **Scanner Web**. Incrementa `version` en `sdk/scanner/web/package.json` y actualiza
  `sdk/scanner/web/src/configuration/scanner-version.ts`. Si cambia la versión del Core, actualiza también
  su constante y la versión web. npm distribuye `@linde-id/scanner-web` para npm y pnpm, con `latest` para
  versiones estables y `next` para preliminares. El tag de Git es `scanner-web-v<versión>`.
- **Connector**. Asigna la misma versión a `sdk/connector/Connector/Connector.csproj` y
  `contracts/Connector.Contracts/Connector.Contracts.csproj`. NuGet recibe primero
  `LindeId.Connector.Contracts` y después `LindeId.Connector`. Comparten el tag `connector-v<versión>`.

Para probar el empaquetado sin publicar, selecciona **Run workflow**, rama `main` y opción `verify`.
Para la primera publicación o un reintento usa `connector`, `scanner` o `both`. Las versiones con
tag se omiten. Si el registro ya recibió parte de la entrega, reintenta desde el mismo commit.

Configura la publicación de confianza de [NuGet](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)
y [npm](https://docs.npmjs.com/trusted-publishers/) con el repositorio `Ruben890/linde-id` y el archivo
`sdk-publish.yaml`. Restringe los entornos de Actions a la rama `main`. El entorno `nuget` requiere
el usuario de NuGet.org en el secreto `NUGET_USER`. Para npm, tras publicar el primer paquete público,
autoriza `npm publish` para el entorno `npm` en los ajustes del paquete. Actions solicita credenciales
temporales por OIDC en cada publicación.
