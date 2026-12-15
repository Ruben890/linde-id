import { z } from 'zod/mini';
import { schemaDecoder } from './schema-decoder.js';

export const decodeSecret = schemaDecoder(z.string().check(z.minLength(1), z.maxLength(8192)));
export const decodeAcknowledgement = schemaDecoder(z.boolean());
