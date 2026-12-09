export function extractInitials(value: string | null | undefined, fallback = 'PG'): string {
  const cleaned = (value ?? '').trim();
  if (!cleaned) {
    return fallback;
  }

  const words = cleaned.split(/\s+/).filter(Boolean);
  if (words.length >= 2) {
    return `${words[0][0]}${words[1][0]}`.toUpperCase();
  }

  return words[0].slice(0, 2).toUpperCase();
}
