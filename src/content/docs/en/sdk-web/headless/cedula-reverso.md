---
title: Scan the back of a national ID
description: Continue the same attempt with the back of the national ID.
sidebar:
  order: 6
---

Wait for the server state that requests the back. Keep the same session and let the SDK enforce the side
and capture order.

## Reuse the SDK camera component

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
  return <DniScannerCamera scanner={scanner} videoRef={videoRef} side={CaptureSide.Back} showOutline />;
}
```

## Implement a custom back-capture screen

```ts
import { CaptureSide, ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export function canCaptureBack(scanner: LindeIdScanner): boolean {
  return scanner.side === CaptureSide.Back && scanner.state === ScannerState.Ready;
}

export async function captureBack(scanner: LindeIdScanner): Promise<void> {
  if (canCaptureBack(scanner)) await scanner.capture();
}
```
