/**
 * Pure logic of a pipeline's Architect slice cap (R17-5.2): blank uses the size probe's recommendation, 0 is unlimited
 * (the 1.6.0 behavior), and 1 to 50 caps the plan.
 */

export const MAX_ARCHITECT_SLICES_MAX = 50;

export const MAX_ARCHITECT_SLICES_TIP = 'Most slices the Architect may plan. Blank uses the size probe: Armada measures the request before the Architect runs and allows 1, 2 or 4 slices for a Small, Medium or Large request. 0 allows any number. A plan over the cap is sent back once, then accepted with a warning.';

/** The form text of a stored cap: blank for null. */
export function sliceCapFormFrom(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : String(value);
}

/** Why the text is not a valid cap (English, translate with t()), or null. */
export function sliceCapFormError(text: string): string | null {
  const trimmed = text.trim();
  if (trimmed === '') return null;
  if (!/^\d+$/.test(trimmed)) return 'Enter a whole number.';
  const n = Number(trimmed);
  if (n > MAX_ARCHITECT_SLICES_MAX) return 'The slice cap must be 0 (unlimited) or between 1 and 50.';
  return null;
}

/** The value a pipeline create or update sends: null (the probe decides) for blank, else the number. */
export function sliceCapPayload(text: string): number | null {
  const trimmed = text.trim();
  if (trimmed === '' || sliceCapFormError(trimmed) !== null) return null;
  return Number(trimmed);
}

/** English label of a stored cap (translate with t()). */
export function sliceCapLabel(value: number | null | undefined): string {
  if (value === null || value === undefined) return 'Size probe decides';
  if (value === 0) return 'Unlimited';
  return value === 1 ? '1 slice' : '{{count}} slices';
}
