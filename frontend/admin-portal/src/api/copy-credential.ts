import { decodeSecret } from './decoding/session-responses.js';
import type { PortalClient } from './portal-client.js';

export async function copyCredential(client: PortalClient, path: string): Promise<void> {
  if (!window.isSecureContext || !navigator.clipboard || typeof ClipboardItem === 'undefined') {
    throw new Error('CLIPBOARD_UNAVAILABLE');
  }
  // Preserve user activation: the promise fetches the secret without placing it in DOM or React state.
  const content = client
    .request(path, decodeSecret, {})
    .then((value) => new Blob([value], { type: 'text/plain' }));
  await navigator.clipboard.write([new ClipboardItem({ 'text/plain': content })]);
}
