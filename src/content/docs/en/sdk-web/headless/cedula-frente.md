---
title: Scan the front of a national ID
description: Capture the front of a national ID with the SDK camera or your own interface.
sidebar:
  order: 4
---

Start with the front capture step. Display camera feedback, ask the user to position the whole card,
and prepare a photo for review before confirming the upload.

## Use the SDK camera component

```tsx
import type { RefObject } from 'react';
import { CaptureSide, type LindeIdScanner } from '@linde-id/scanner-web';
import { DniScannerCamera } from '@linde-id/scanner-web/ui';

export function DocumentCamera({
  scanner,
  videoRef,
}: {
  scanner?: LindeIdScanner;
  videoRef: RefObject<HTMLVideoElement | null>;
}) {
  return <DniScannerCamera scanner={scanner} videoRef={videoRef} side={CaptureSide.Front} showOutline />;
}
```

## Implement a custom camera screen

```ts
import { CaptureSide, ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export function canCaptureFront(scanner: LindeIdScanner): boolean {
  return scanner.side === CaptureSide.Front && scanner.state === ScannerState.Ready;
}

export async function captureFront(scanner: LindeIdScanner): Promise<void> {
  if (canCaptureFront(scanner)) await scanner.capture();
}
```

Continue with [photo review](/en/sdk-web/headless/revisar-foto/).
