import type { Voyage } from 'armada-ai-client/types/models';

export type VoyageSort = 'createdUtc:desc' | 'createdUtc:asc' | 'title:asc' | 'title:desc' | 'status:asc' | 'status:desc';

export const DEFAULT_VOYAGE_SORT: VoyageSort = 'createdUtc:desc';

/** Sorts the loaded voyages by title, status, or created. */
export function sortVoyages(voyages: readonly Voyage[], sort: VoyageSort): Voyage[] {
  const [field, dir] = sort.split(':') as ['createdUtc' | 'title' | 'status', 'asc' | 'desc'];
  const value = (v: Voyage): string => (field === 'createdUtc' ? v.createdUtc : (v[field] ?? '').toLowerCase());
  return [...voyages].sort((a, b) => {
    const va = value(a);
    const vb = value(b);
    if (va < vb) return dir === 'asc' ? -1 : 1;
    if (va > vb) return dir === 'asc' ? 1 : -1;
    return 0;
  });
}
