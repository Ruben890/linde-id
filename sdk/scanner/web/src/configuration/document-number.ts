export function validDocumentNumber(value: string): boolean {
  if (value.length < 2 || value.length > 40 || !/^[a-zA-Z0-9 -]+$/.test(value)) return false;
  const normalized = value.replace(/[ -]/g, '');
  return normalized.length >= 2 && normalized.length <= 32;
}
