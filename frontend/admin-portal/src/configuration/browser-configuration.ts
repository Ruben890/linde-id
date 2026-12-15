import { z } from 'zod/mini';
import { AdminClient } from '../api/admin-client.js';
import { BrowserService, initializeTelemetry, telemetryFetch } from '../telemetry/browser.js';

const schema = z.object({ apiVersion: z.string().check(z.regex(/^v[1-9][0-9]{0,8}$/)) });

export async function configureAdmin(): Promise<AdminClient> {
  initializeTelemetry(BrowserService.Admin, import.meta.env.VITE_TELEMETRY_ENABLED === 'true');
  const response = await telemetryFetch('/admin/config', { cache: 'no-store', credentials: 'same-origin' });
  if (!response.ok) {
    throw new Error('CONFIGURATION_UNAVAILABLE');
  }

  const parsed = schema.safeParse(await response.json(), { jitless: true });
  if (!parsed.success) {
    throw new Error('INVALID_CONFIGURATION');
  }

  return new AdminClient(`/${parsed.data.apiVersion}`);
}
