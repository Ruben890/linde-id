import { z } from 'zod/mini';
import { ApiError } from '../api-error.js';
import type { ResponseDecoder } from './response-decoder.js';

export function schemaDecoder<T>(schema: z.ZodMiniType<T>): ResponseDecoder<T> {
  const envelope = z.object({ value: schema });
  return (input: unknown): T => {
    // No generated functions: compatible with a CSP without unsafe-eval.
    const result = envelope.safeParse(input, { jitless: true });
    if (!result.success) {
      throw new ApiError(502, 'INVALID_RESPONSE');
    }
    return result.data.value;
  };
}
