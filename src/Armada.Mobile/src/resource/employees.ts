import { enumerateEmployees } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee } from 'armada-ai-client/types/models';
import { useReference } from './lookups';

/** Every employee the caller may see, read page by page; `includeRetired` adds the ones that left. */
export async function loadEmployees(includeRetired = false): Promise<Employee[]> {
  return (await listAll(enumerateEmployees, includeRetired ? {} : { excludeRetired: true })).objects;
}

/** The employees for pickers and name lookups; a failed read leaves the list empty (the screen still works). */
export function useEmployees(): Employee[] {
  return useReference<Employee>(async () => ({ objects: await loadEmployees() }));
}
