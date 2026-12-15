import { SessionStatus } from '@linde-id/scanner-web';

export const previewId = '11111111-1111-1111-1111-111111111111';
export const previewApi = '/sdk-preview-fixture';
const sessionPath = `${previewApi}/scanner/verifications/${previewId}`;

export function installPreviewSession(status: SessionStatus) {
  const originalFetch = window.fetch;
  const expiresAt = new Date(Date.now() + 600_000).toISOString();

  window.fetch = async (input, options) => {
    const url = new URL(input instanceof Request ? input.url : input, location.href);
    if (url.origin !== location.origin || !url.pathname.startsWith(`${previewApi}/`)) {
      return originalFetch(input, options);
    }
    const signal = options?.signal;
    signal?.throwIfAborted();

    if (url.pathname === `${sessionPath}/events`) {
      const stream = new ReadableStream<Uint8Array>({
        start(controller) {
          controller.enqueue(new TextEncoder().encode(': fixture\n\n'));
          signal?.addEventListener('abort', () => controller.error(signal.reason), { once: true });
        },
      });
      return new Response(stream, { headers: { 'Content-Type': 'text/event-stream' } });
    }
    if (url.pathname === `${sessionPath}/document-profile` && options?.method === 'POST') {
      return Response.json({ value: {} });
    }
    if (url.pathname !== sessionPath || (options?.method && options.method !== 'GET')) {
      return new Response(null, { status: 404 });
    }
    return Response.json({
      value: {
        tenantId: '22222222-2222-2222-2222-222222222222',
        verificationId: previewId,
        status,
        version: 1,
        attemptNumber: 1,
        expiresAt,
        createdAt: new Date().toISOString(),
      },
    });
  };

  return { expiresAt, restore: () => (window.fetch = originalFetch) };
}
