---
title: API quickstart
description: Create and read a verification session from the terminal.
---

Ask the operator for the HTTPS API origin, HTTP version, and a test API key with the scopes for the
operations you intend to call. Run the request from your backend or a terminal with `curl` and `jq`.
Choose a fresh idempotency key for each new attempt and reuse it when retrying the same request.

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

The session response contains the authoritative verification ID and expiry. To open the Scanner, issue
a short-lived capture credential and pass it to the SDK. Use the [integration guide](/en/inicio/integracion/)
or the [OpenAPI contract](/contratos/identity.v1.json) for the next call.
