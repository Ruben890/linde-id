import { z } from 'zod/mini';
import { schemaDecoder } from '../api/decoding/schema-decoder.js';

export enum CatalogDocumentKind {
  NationalId = 'NationalId',
  Passport = 'Passport',
  ResidencePermit = 'ResidencePermit',
  DriverLicense = 'DriverLicense',
}

export const catalogKindLabels: Record<CatalogDocumentKind, string> = {
  [CatalogDocumentKind.NationalId]: 'Cédula o DNI',
  [CatalogDocumentKind.Passport]: 'Pasaporte',
  [CatalogDocumentKind.ResidencePermit]: 'Permiso de residencia',
  [CatalogDocumentKind.DriverLicense]: 'Licencia de conducir',
};

export const catalogSideLabels: Readonly<Record<string, string>> = {
  Front: 'Frente',
  Back: 'Reverso',
};

const tagSchema = z.object({
  id: z.string(),
  country: z.string(),
  kind: z.enum(CatalogDocumentKind),
  side: z.string(),
  profile: z._default(z.nullable(z.string()), null),
  profileName: z._default(z.nullable(z.string()), null),
  edition: z._default(z.nullable(z.number()), null),
  isEnabled: z.boolean(),
});

const ruleSchema = z.object({
  country: z.string(),
  kind: z.enum(CatalogDocumentKind),
  tags: z._default(z.nullable(z.array(z.string())), null),
});

export type CatalogTag = z.infer<typeof tagSchema>;
export type AppDocumentRule = z.infer<typeof ruleSchema>;
export const decodeCatalog = schemaDecoder(z.array(tagSchema));
export const decodePolicy = schemaDecoder(
  z.object({ rules: z._default(z.nullable(z.array(ruleSchema)), null) }),
);
export const decodeTagAvailability = schemaDecoder(z.boolean());
