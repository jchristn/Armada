/**
 * Pure logic of a pipeline's parallel slice limit (R17-5.14): blank uses the server's MaxParallelSlices (default 2),
 * 0 is no slice limit, and 1 to 20 limits how many slices of one plan run at once. Slices run together only when they
 * are disjoint.
 */

export const MAX_PARALLEL_SLICES_MAX = 20;

export const MAX_PARALLEL_SLICES_TIP = 'Most slices of one plan that run at once. Blank uses the server setting (default 2). 0 is no slice limit; 1 runs slices one at a time. Slices run together only when the files they own do not overlap, neither owns a file the other reads, and neither depends on the other; the voyage and captain limits still apply.';

/** The form text of a stored limit: blank for null. */
export function parallelSlicesFormFrom(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : String(value);
}

/** Why the text is not a valid limit (English, translate with t()), or null. */
export function parallelSlicesFormError(text: string): string | null {
  const trimmed = text.trim();
  if (trimmed === '') return null;
  if (!/^\d+$/.test(trimmed)) return 'Enter a whole number.';
  if (Number(trimmed) > MAX_PARALLEL_SLICES_MAX) return 'The parallel slice limit must be 0 (no limit) or between 1 and 20.';
  return null;
}

/** The value a pipeline create or update sends: null (the server setting) for blank, else the number. */
export function parallelSlicesPayload(text: string): number | null {
  const trimmed = text.trim();
  if (trimmed === '' || parallelSlicesFormError(trimmed) !== null) return null;
  return Number(trimmed);
}

/** English label of a stored limit (translate with t()). */
export function parallelSlicesLabel(value: number | null | undefined): string {
  if (value === null || value === undefined) return 'Server setting';
  if (value === 0) return 'No slice limit';
  return value === 1 ? 'One at a time' : '{{count}} at once';
}
