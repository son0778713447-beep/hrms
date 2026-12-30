// src/shared/text/search.ts
const DIACRITIC = /[\u0300-\u036f]/g;

/** Lowercase, strip Vietnamese diacritics, and fold đ/Đ so "nguyen" matches "Nguyễn". */
export function normalizeSearchText(value: string): string {
  return value
    .normalize("NFD")
    .replace(DIACRITIC, "")
    .replace(/[đĐ]/g, "d")
    .toLowerCase();
}

/** Returns true when any provided field contains the normalized search needle. */
export function matchesSearch(fields: Array<string | null | undefined>, query: string): boolean {
  const needle = normalizeSearchText(query.trim());
  if (!needle) return true;
  return fields.some(field => normalizeSearchText(field ?? "").includes(needle));
}
