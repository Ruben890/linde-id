---
title: Review or retake the photo
description: Confirm the document capture or discard it and retake it.
sidebar:
  order: 5
---

Show the pending preview before sending it. Confirm to upload, or retake to discard the pending capture.
Keep the same attempt and do not show a completed decision until the backend confirms it.

## Connect confirm and retake actions

```ts
import { ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export function photoToReview(scanner: LindeIdScanner) {
  if (scanner.state !== ScannerState.Preview || !scanner.previewUrl) return;
  return {
    src: scanner.previewUrl,
    retake: () => scanner.retake(),
    confirm: () => scanner.confirmCapture(),
  };
}
```
