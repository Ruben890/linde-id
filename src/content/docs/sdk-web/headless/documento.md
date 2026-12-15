---
title: Formulario de entrada
description: Crea el formulario de entrada Headless para recibir el país emisor y los datos del documento antes de iniciar la captura.
sidebar:
  order: 3
---

Muestra el tipo, el número y el país emisor en el formulario del alta. Al pulsar **Continuar**, pasa los valores a la instancia creada en [Configurar Headless](../configuracion/).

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

Usa el código de país de dos letras, por ejemplo `DO`. Tu proveedor de sesiones llama al backend de tu aplicación. Deshabilita el envío mientras esperas y muestra un aviso si falla. Al repetir la misma entrada tras un fallo de creación, conserva la instancia para que el SDK reutilice la clave de idempotencia.

Una sesión creada en móvil lleva al [frente de la cédula](../cedula-frente/) o a la [página de datos del pasaporte](../pasaporte/). En escritorio, muestra el [traspaso por QR](../qr/) cuando el scanner indique `ScannerState.Handoff`.
