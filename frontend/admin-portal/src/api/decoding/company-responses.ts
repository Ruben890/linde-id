import { z } from 'zod/mini';
import { DeploymentEnvironment } from '../../models/contracts.js';
import type { Tenant, TenantPage, Credential, Receipt } from '../../models/contracts.js';
import type { Reader } from '../../models/reader.js';
import { schemaDecoder } from './schema-decoder.js';

const identifier = z.string().check(z.minLength(1), z.maxLength(128));
const optionalText = z._default(z.nullable(z.string()), null);
const tenant = z.object({
  id: identifier,
  appId: z.optional(identifier),
  environment: z.optional(z.enum(DeploymentEnvironment)),
  name: z.string(),
  address: optionalText,
  website: optionalText,
  rnc: optionalText,
  isEnabled: z.boolean(),
  sessionMinutes: z.int().check(z.gte(1)),
  activeCredentials: z.int().check(z.gte(0)),
});
const credential = z.object({
  id: identifier,
  scopes: z.string(),
  expiresAt: z.iso.datetime({ offset: true }),
  revoked: z.boolean(),
  environment: z.enum(DeploymentEnvironment),
  canCopy: z.boolean(),
});
export const decodeTenant = schemaDecoder<Tenant>(tenant);
export const decodeTenantPage = schemaDecoder<TenantPage>(
  z.object({
    items: z.array(tenant),
    total: z.int().check(z.gte(0)),
    page: z.int().check(z.gte(1)),
    pageSize: z.int().check(z.gte(1)),
  }),
);
export const decodeCredentials = schemaDecoder<Credential[]>(z.array(credential));
export const decodeReceipt = schemaDecoder<Receipt>(
  z.object({
    tenantId: identifier,
    credentialId: z._default(z.nullable(identifier), null),
    accountId: z._default(z.nullable(identifier), null),
  }),
);
export const decodeReaders = schemaDecoder<Reader[]>(
  z.array(z.object({ id: identifier, username: z.string() })),
);
