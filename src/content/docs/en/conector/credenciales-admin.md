---
title: Get credentials from Admin
description: Find the tenant ID, issue an API key, and configure an outgoing Connector.
sidebar:
  order: 0
---

Sign in as an administrator. Open **Apps**, select the intended environment, and open its details.
The following screenshots show a demonstration environment.

## Tenant ID

Copy the UUID labeled **Tenant ID**. The app ID identifies the app grouping; the tenant ID identifies the
selected environment. Set `TenantId` in the `Issuer` section of the worker’s `appsettings.json`.

<img src="/admin-setup/tenant-id.webp" alt="Admin app details showing the app ID, QA environment, and Tenant ID." width="1000" height="784">

## Scanner API key

Open **API keys**, generate a key for the intended environment, and choose its validity. Once generated,
copy the key and store it as `ScannerHttp:ApiKey` in the Scanner backend.

<img src="/admin-setup/api-key-entorno.webp" alt="Admin API key wizard with QA selected." width="1000" height="1078" loading="lazy" decoding="async">

<img src="/admin-setup/api-key-copiar.webp" alt="QA API key list and the copy action, with secret values hidden." width="1000" height="834" loading="lazy" decoding="async">

## Outgoing Connector credentials

Open **Conectores**, create a credential, copy the ID from the **Conector** column, and use **Copiar token**.
Set `Connector:Id` in the worker’s `appsettings.json` and load `Connector:Token` from its secret store. Ask the operator for the
Gateway HTTPS origin and enabled transport.

<img src="/admin-setup/credencial-conector.webp" alt="Admin Connectors list with the connector ID and copy token action." width="1000" height="761" loading="lazy" decoding="async">

Use the [Scanner backend guide](/en/conector/backend-scanner/) or the
[.NET Connector example](/en/conector/ejemplo/) for the next step.
