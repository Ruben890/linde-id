---
title: Capturar la página de datos del pasaporte
description: Integra la captura de la página de datos del pasaporte en Headless con selección de foto propia o el componente del SDK Web.
sidebar:
  order: 7
---

Después de `receivePassport`, el usuario puede fotografiar o elegir la imagen de la página de datos en su móvil. Pide que se vea toda la página, incluidas las líneas de lectura mecánica.

## Con una interfaz 100 % propia

Usa un selector nativo de fotos y tus propios mensajes.

```html
<label for="passport-photo">Foto de la página de datos</label>
<input id="passport-photo" type="file" accept="image/jpeg,image/png" capture="environment" />
```

## Con los componentes del SDK

```tsx
import type { ChangeEventHandler } from 'react';
import { ScannerPassportPhotoButton } from '@linde-id/scanner-web/ui';

export function PassportPhotoField({
  id,
  onChange,
}: {
  id: string;
  onChange: ChangeEventHandler<HTMLInputElement>;
}) {
  return (
    <>
      <ScannerPassportPhotoButton htmlFor={id} className="passport-action">
        Tomar foto del pasaporte
      </ScannerPassportPhotoButton>
      <input id={id} type="file" accept="image/jpeg,image/png" capture="environment" onChange={onChange} />
    </>
  );
}
```

`ScannerPassportPhotoButton` presenta la acción y el selector nativo entrega el archivo. Si necesitas dibujar una vista de vídeo guiada, `PassportScannerCamera` ofrece el marco visual de la página de datos. Para este flujo de pasaporte, entrega el archivo con `uploadPassportPhoto`.

## Enviar la foto al SDK en ambas opciones

```ts
import type { LindeIdScanner } from '@linde-id/scanner-web';

export async function submitPassportPhoto(scanner: LindeIdScanner, input: HTMLInputElement) {
  const photo = input.files?.[0];
  input.value = '';
  if (photo && scanner.requiresPassportPhoto) await scanner.uploadPassportPhoto(photo);
}
```

Conecta la función al cambio del campo y muestra el error si el SDK rechaza el archivo. Puedes añadir otro selector sin `capture` para elegir una foto existente. `accept` orienta al navegador y el SDK valida el archivo. La llamada envía una sola imagen, así que puedes pasar a la [validación](../validacion/) después de la subida.
