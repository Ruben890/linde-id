// Only the explicitly selected public URL is replaced by the SDK build.
declare const __SCANNER_API_BASE_URL__: string;

export const scannerApiBaseUrl: string =
  typeof __SCANNER_API_BASE_URL__ === 'string' ? __SCANNER_API_BASE_URL__ : '';
