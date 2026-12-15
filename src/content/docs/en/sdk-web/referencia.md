---
title: Scanner Web SDK reference
description: Reference for public imports, camera configuration, UI components, and lifecycle.
---

Use `@linde-id/scanner-web` for the core browser SDK. The `/ui` subpath provides UI and camera controls,
and `/liveness` and `/liveness.css` provide liveness panel assets. Keep the worker and WASM in the build.

## Install the packaged SDK

[Install Scanner Web with npm or pnpm](/en/inicio/descargas/#scanner-web) and [set your API domain](/en/inicio/descargas/#domain-per-deployment). For TypeScript, install the React declarations even in Headless mode.

```sh
pnpm add -D @types/react@19
```

## Configure the builder and the UI

```ts
import { ScannerUiLayout, type LindeIdSdkOptions } from '@linde-id/scanner-web';

export const appearance = {
  layout: ScannerUiLayout.Embedded,
  showHeader: true,
  showErrorCode: false,
  localization: { language: 'es', defaultLanguage: 'es' },
  texts: { brand: 'Alta de clientes', welcomeTitle: 'Confirma tu identidad' },
  theme: { primaryColor: '#8FA2B8', primaryTextColor: '#182F3C' },
} satisfies NonNullable<LindeIdSdkOptions['appearance']>;
```

```ts
import {
  createScannerCamera,
  LindeIdScanner,
  ScannerCameraPreset,
  type ScannerCredential,
} from '@linde-id/scanner-web';

export async function openDocumentCamera(
  host: HTMLElement,
  apiBaseUrl: string,
  credential: ScannerCredential,
) {
  // La credencial viene de tu servidor y corresponde a un documento ya declarado.
  const view = createScannerCamera(host, {
    preset: ScannerCameraPreset.Generic,
    showHelp: true,
    showOutline: true,
  });
  const scanner = LindeIdScanner.builder()
    .apiBaseUrl(apiBaseUrl)
    .sessionCredential(credential)
    .video(view.video)
    .useDefaultUi(false)
    .automaticCapture(false)
    .build();

  view.bind(scanner);

  function dispose() {
    view.dispose();
    scanner.dispose();
  }

  try {
    await scanner.start();
    return { scanner, dispose };
  } catch (error) {
    dispose();
    throw error;
  }
}
```

## Use the published components

```tsx
import type { LindeIdScanner } from '@linde-id/scanner-web';
import { ScannerButton, ScannerPhotoPreview, useScannerCapture } from '@linde-id/scanner-web/ui';

export function ReviewDocument({
  scanner,
  onError,
}: {
  scanner: LindeIdScanner;
  onError: (error: unknown) => void;
}) {
  const { reviewing, previewUrl, confirm, retake } = useScannerCapture(scanner);
  if (!reviewing) return null;

  return (
    <section>
      <h2>Revisa tu documento</h2>
      {previewUrl && <ScannerPhotoPreview src={previewUrl} alt="Foto del documento" />}
      <ScannerButton type="button" onClick={retake}>
        Repetir foto
      </ScannerButton>
      <ScannerButton type="button" onClick={() => void confirm().catch(onError)}>
        Usar esta foto
      </ScannerButton>
    </section>
  );
}
```

Use `dispose` to release resources. Keep API keys on the backend. The Scanner uses a temporary credential
and receives processing status from the server. For the exhaustive configuration tables and the published
type names, see the [detailed reference in Spanish](/sdk-web/referencia/).
