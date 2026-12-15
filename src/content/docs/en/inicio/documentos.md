---
title: Supported documents and how they are read
description: Review eligible national IDs and passports and their capture requirements.
sidebar:
  order: 3
---

Document availability depends on the app and the environment. Check **Allowed documents** in Admin and allow
the Scanner to offer only supported selections.

| Document                     | Capture                                     | Reading                                     |
| ---------------------------- | ------------------------------------------- | ------------------------------------------- |
| National ID or identity card | Front and back when required by the profile | Visible fields and, where present, the MRZ. |
| Passport                     | The biographical data page                  | Visible fields and the two MRZ lines.       |

Use the whole document, with edges visible and without blur, glare, or obstructed text. A supported capture
flow does not imply every country and edition has a specialized OCR profile. The server validates document
format, field agreement, and checksums where applicable.

See [front of a national ID](/en/sdk-web/headless/cedula-frente/),
[back of a national ID](/en/sdk-web/headless/cedula-reverso/),
[passport capture](/en/sdk-web/headless/pasaporte/), and [OCR profiles](/en/arquitectura/perfiles-ocr/).
