---
title: Configure Headless
description: Initialize the SDK, wire the browser video, and handle camera feedback.
sidebar:
  order: 2
---

Create a Headless instance with the backend session provider. Use the SDK camera controls if they fit your
UI, or connect your own video. Subscribe to capture feedback before starting the camera, and dispose the SDK
when the screen is no longer needed.

## Supply a video host

```html
<video id="document-camera" muted playsinline aria-describedby="camera-help"></video>
<p id="camera-help" role="status"></p>
```

## Connect the SDK and capture feedback

```ts
import {
  createLindeIdSDK,
  LindeIdMode,
  type LindeIdSdkOptions,
  type LindeIdScanner,
} from '@linde-id/scanner-web';

export function configureHeadless(
  video: HTMLVideoElement,
  help: HTMLElement,
  apiBaseUrl: string,
  sessions: LindeIdSdkOptions['sessions'],
  render: (scanner: LindeIdScanner) => void,
  events: LindeIdSdkOptions['events'] = {},
) {
  let detach = () => {};

  function connect() {
    const scanner = sdk.scanner;
    if (!scanner) return;
    detach();
    const removeFeedback = scanner.onCaptureFeedback(({ message }) => {
      if (help.textContent !== message) help.textContent = message;
    });
    const removeEvents = scanner.on(() => render(scanner));
    detach = () => {
      removeFeedback();
      removeEvents();
    };
    render(scanner);
  }

  const sdk = createLindeIdSDK({
    mode: LindeIdMode.Headless,
    sessions,
    configureScanner: (builder) => {
      builder.apiBaseUrl(apiBaseUrl).video(video).automaticCapture(false).manualCaptureRetry();
    },
    events: {
      ...events,
      onSessionCreated(session) {
        connect();
        events.onSessionCreated?.(session);
      },
      onSessionResumed(session) {
        connect();
        events.onSessionResumed?.(session);
      },
    },
  });

  return {
    sdk,
    dispose() {
      detach();
      sdk.dispose();
    },
  };
}
```

Continue with [document entry](/en/sdk-web/headless/documento/).
