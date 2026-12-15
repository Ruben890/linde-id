import { z } from 'zod/mini';
import type { ConnectorKey } from '../../models/connector-key.js';
import { schemaDecoder } from './schema-decoder.js';

const connector = z.object({
  id: z.string().check(z.minLength(1)),
  connectorId: z.string().check(z.minLength(1)),
  expiresAt: z.iso.datetime({ offset: true }),
  revoked: z.boolean(),
  lastSeenAt: z.iso.datetime({ offset: true }),
});
export const decodeConnector = schemaDecoder<ConnectorKey>(connector);
export const decodeConnectors = schemaDecoder<ConnectorKey[]>(z.array(connector));
