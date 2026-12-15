import {
  DeviceKind,
  DocumentProfile,
  LindeIdScanner,
  ScannerUiLayout,
  SessionStatus,
} from '@linde-id/scanner-web';
import '@linde-id/scanner-web/ui';
import type { ScannerUiComponents } from '@linde-id/scanner-web/ui';
import { onboardingAppearance } from './embedded-identity-step';
import { installPreviewSession, previewApi, previewId } from './sdk-preview-session';

const params = new URLSearchParams(location.search);
const language = params.get('language') === 'en' ? 'en' : 'es';
const embedded = params.get('mode') === 'embedded';
const stage = Number(params.get('stage'));
const statuses: Readonly<Record<number, SessionStatus>> = {
  2: SessionStatus.FrontPending,
  3: SessionStatus.BackPending,
  4: SessionStatus.DocumentValidating,
  5: SessionStatus.FacePending,
  6: SessionStatus.Completed,
  7: SessionStatus.FrontPending,
};
const status = statuses[stage] ?? SessionStatus.Created;
document.documentElement.lang = language;

const widget = document.querySelector<
  HTMLElement & { scanner?: LindeIdScanner; components?: ScannerUiComponents }
>('#sdk-screen');
if (widget) {
  const fixture = installPreviewSession(status);
  const builder = LindeIdScanner.builder()
    .apiBaseUrl(location.origin + previewApi)
    .sessionCredential({
      verificationId: previewId,
      secret: 'a'.repeat(64),
      expiresAt: fixture.expiresAt,
      documentNumberDeclared: stage > 1,
      ...(stage === 7 ? { documentProfile: DocumentProfile.Passport } : {}),
    })
    .ui({ layout: embedded ? ScannerUiLayout.Embedded : ScannerUiLayout.Card })
    .localization({ language })
    .documentTypes({ nationalId: true, passport: true })
    .deviceDetector({ detect: () => DeviceKind.Mobile })
    .camera({
      start: async () => undefined,
      stop: () => undefined,
      capture: async () => {
        throw new Error('Sample session');
      },
    });
  if (embedded) {
    builder.theme(onboardingAppearance.theme).texts(onboardingAppearance.texts);
    widget.components = onboardingAppearance.components;
  }
  const scanner = builder.build();
  widget.scanner = scanner;
  if (stage > 1) void scanner.start().catch(() => undefined);
  if (stage === 1) {
    const selectDocument = new MutationObserver(() => {
      const begin = Array.from(widget.shadowRoot?.querySelectorAll('button') ?? []).find(
        (button) => button.textContent?.trim() === scanner.texts.begin,
      );
      if (!begin) return;
      selectDocument.disconnect();
      requestAnimationFrame(() => begin.click());
    });
    if (widget.shadowRoot) selectDocument.observe(widget.shadowRoot, { childList: true, subtree: true });
  }
  window.addEventListener(
    'pagehide',
    () => {
      scanner.dispose();
      fixture.restore();
    },
    { once: true },
  );
}
