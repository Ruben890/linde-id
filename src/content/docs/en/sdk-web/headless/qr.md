---
title: Continue on a phone with QR
description: Hand off the current verification to a mobile browser.
sidebar:
  order: 8
---

Generate QR pairing for the existing session from an authorized backend. Place the mobile capture endpoint
on HTTPS. Redeem the temporary pairing reference on the phone and recover the same attempt.

## Connect and show the pairing flow

```ts
import { ScannerState, type LindeIdScanner } from '@linde-id/scanner-web';

export async function renderMobileQr(scanner: LindeIdScanner, canvas: HTMLCanvasElement) {
  if (scanner.state !== ScannerState.Handoff) return;
  return scanner.showPairing(canvas);
}
```
