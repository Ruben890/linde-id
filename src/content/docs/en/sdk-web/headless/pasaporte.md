---
title: Capture the passport data page
description: Accept the passport data page through a file selector or the SDK component.
sidebar:
  order: 7
---

A passport uses its biographical page. Ask for a sharp image containing the whole page and both MRZ lines.
Pass the selected image to the SDK to apply its file, type and size checks.

## Provide a file input

```html
<label for="passport-photo">Foto de la página de datos</label>
<input id="passport-photo" type="file" accept="image/jpeg,image/png" capture="environment" />
```

## Use the SDK passport button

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

## Connect your own selector

```ts
import type { LindeIdScanner } from '@linde-id/scanner-web';

export async function submitPassportPhoto(scanner: LindeIdScanner, input: HTMLInputElement) {
  const photo = input.files?.[0];
  input.value = '';
  if (photo && scanner.requiresPassportPhoto) await scanner.uploadPassportPhoto(photo);
}
```
