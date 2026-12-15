---
title: Inicio rápido de API
description: Crea y consulta una sesión de prueba desde la terminal.
sidebar:
  order: 1.1
---

Abre una sesión de prueba desde el backend de tu aplicación. Necesitas `curl`, `jq` y `uuidgen`. Tu operador debe darte el origen HTTPS de la API, el prefijo de versión y una API key para tu app de prueba con `verifications:create` y `verifications:read`. Para emitir la credencial de captura en el paso siguiente, la ruta exige todos los scopes de verificación.

Define `LINDE_API_KEY` desde tu gestor de secretos en una terminal privada. Usa el certificado confiable del entorno. Si tu instalación local usa un certificado propio, pasa su certificado público con `curl --cacert`.

## Crea y consulta tu sesión

Cambia la URL de ejemplo por la que te dio tu operador. El ejemplo incluye `/v1` en el prefijo.

```sh
API_BASE=https://identity.example.com/v1
ATTEMPT_ID="$(uuidgen)"
CREATE_KEY="$(uuidgen)"

VERIFICATION_ID="$(
  curl --fail-with-body --silent --show-error "$API_BASE/verifications" \
    -H "Authorization: ApiKey $LINDE_API_KEY" \
    -H 'Content-Type: application/json' \
    -H "Idempotency-Key: $CREATE_KEY" \
    --data "$(jq -nc --arg ref "$ATTEMPT_ID" '{externalReference: $ref}')" |
    jq -er '.value.verificationId'
)"
printf 'Sesión: %s\n' "$VERIFICATION_ID"

curl --fail-with-body --silent --show-error "$API_BASE/verifications/$VERIFICATION_ID" \
  -H "Authorization: ApiKey $LINDE_API_KEY" |
  jq -e '.value | {verificationId, status, expiresAt}'
```

La consulta debe devolver el mismo identificador, el estado inicial `CREATED` y una fecha de expiración. Comprueba también estas variantes en tu app de prueba.

| Acción                                                       | Resultado esperado                                                   |
| ------------------------------------------------------------ | -------------------------------------------------------------------- |
| Repite la creación con la misma clave y referencia           | El identificador se conserva.                                        |
| Repite la creación con la misma clave y cambia la referencia | La API devuelve `409`. Usa una clave nueva para otra operación.      |
| Omite la API key                                             | La API devuelve `401`. Revisa cómo tu backend carga la credencial.   |
| Usa una API key sin el scope de la operación                 | La API devuelve `403`. Revisa los permisos de la app en ese entorno. |

## Abre la captura en el navegador

Conecta [el ejemplo servidor a servidor](/inicio/integracion/#ejemplo-servidor-a-servidor) para emitir la credencial temporal y móntalo en una [página Standalone](/sdk-web/standalone/). La credencial temporal pertenece al intento del usuario. Tu API key permanece en el backend.

Usa el [OpenAPI v1](/contratos/identity.v1.json) para consultar las respuestas, los scopes y las condiciones de reintento de cada operación.
