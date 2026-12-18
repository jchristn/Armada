import { useEffect, useState } from 'react';
import { getEmployee, getFleet, getVessel } from 'armada-ai-client';

/** Names read by id for the approval cards, shared so a list of cards asks once. */
const names = new Map<string, Promise<string | null>>();

function read(id: string): Promise<string | null> {
  const named = (load: Promise<{ name: string } | null | undefined>) => load.then((found) => found?.name ?? null).catch(() => { names.delete(id); return null; });
  if (id.startsWith('emp_')) return named(getEmployee(id));
  if (id.startsWith('vsl_')) return named(getVessel(id));
  if (id.startsWith('flt_')) return named(getFleet(id));
  return Promise.resolve(null);
}

/** The names of employees, vessels and fleets by id; an id that has none yet is absent. */
export function useNames(ids: (string | null | undefined)[]): Record<string, string> {
  const [found, setFound] = useState<Record<string, string>>({});
  const key = [...new Set(ids.filter(Boolean))].join(',');
  useEffect(() => {
    let mounted = true;
    for (const id of key.split(',').filter(Boolean)) {
      if (!names.has(id)) names.set(id, read(id));
      void names.get(id)?.then((name) => { if (mounted && name) setFound((current) => ({ ...current, [id]: name })); });
    }
    return () => { mounted = false; };
  }, [key]);
  return found;
}

/** Forget the names, for another server or another test. */
export function clearNames(): void {
  names.clear();
}
