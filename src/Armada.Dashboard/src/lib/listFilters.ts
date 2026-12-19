/** Voyage statuses, in lifecycle order (the choices of the status filter). */
export const VOYAGE_STATUSES = ['Building', 'Open', 'InProgress', 'Complete', 'Failed', 'Cancelled'] as const;

/** Merge queue statuses, in lifecycle order (the choices of the status filter). */
export const MERGE_STATUSES = ['Queued', 'Testing', 'Passed', 'Failed', 'Landed', 'Cancelled'] as const;

/** The filters a list request sends: those that are set. The server applies them to every page, not to the one shown. */
export function listFilters(values: Record<string, string>): Record<string, string> {
  return Object.fromEntries(Object.entries(values).map(([key, value]) => [key, value.trim()]).filter(([, value]) => value));
}
