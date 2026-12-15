---
title: Document entry form
description: Collect the issuing country and document details before starting a Headless attempt.
sidebar:
  order: 3
---

Collect the document type, issuing country, and document number. Let the authorized backend provider create
the attempt for that user. Keep personal values out of public URLs and logs.

## Submit document details

```ts
import { DocumentProfile, type LindeIdSdk } from '@linde-id/scanner-web';

export async function startDocument(
  sdk: LindeIdSdk,
  profile: DocumentProfile,
  documentNumber: string,
  issuingCountry: string,
) {
  const input = { documentNumber, issuingCountry };
  if (profile === DocumentProfile.Passport) return sdk.receivePassport(input);
  return sdk.receiveDni(input);
}
```
