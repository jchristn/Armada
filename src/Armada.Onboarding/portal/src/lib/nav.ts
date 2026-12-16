/** Accepts only same-site paths for `?next=`, so a link cannot send the person to another site after sign-in. */
export function safeNext(next: string | null | undefined, fallback: string): string {
  if (!next || !next.startsWith('/') || next.startsWith('//') || next.startsWith('/\\')) return fallback;
  return next;
}
