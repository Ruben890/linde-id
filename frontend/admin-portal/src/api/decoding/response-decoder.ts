/** Owned boundary: provider schemas and failures never leave the API adapter. */
export type ResponseDecoder<T> = (input: unknown) => T;
