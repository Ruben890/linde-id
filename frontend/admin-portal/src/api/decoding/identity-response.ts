import { z } from 'zod/mini';
import { Role, DeploymentEnvironment, type Identity } from '../../models/contracts.js';
import { schemaDecoder } from './schema-decoder.js';

export const decodeIdentity = schemaDecoder<Identity>(
  z.object({
    username: z.string(),
    role: z.enum(Role),
    tenantId: z._default(z.nullable(z.string()), null),
    environment: z.enum(DeploymentEnvironment),
    apiBaseUrl: z.string(),
  }),
);
