import { useEffect, useRef, useState } from 'react';
import { getEmployee } from 'armada-ai-client';

/** One request serves every card and row that asks for the same employee at the same time. */
const inFlight = new Map<string, Promise<string | null>>();

function readName(id: string): Promise<string | null> {
  const running = inFlight.get(id);
  if (running) return running;
  const request = getEmployee(id).then((employee) => employee.name, () => null).finally(() => inFlight.delete(id));
  inFlight.set(id, request);
  return request;
}

/** The names of the employees on screen, by id. An id whose name is not known yet, or may not be seen, gives null. */
export function useEmployeeNames(ids: readonly (string | null | undefined)[]): (id: string | null | undefined) => string | null {
  const [names, setNames] = useState<Record<string, string | null>>({});
  const asked = useRef(new Set<string>());
  const key = [...new Set(ids.filter((id): id is string => !!id))].sort().join('|');
  useEffect(() => {
    for (const id of key.split('|').filter(Boolean)) {
      if (asked.current.has(id)) continue;
      asked.current.add(id);
      void readName(id).then((name) => setNames((current) => ({ ...current, [id]: name })));
    }
  }, [key]);
  return (id) => (id ? names[id] ?? null : null);
}

/** The name of one employee, or null while it is not known or may not be seen. */
export function useEmployeeName(id: string | null | undefined): string | null {
  return useEmployeeNames([id])(id);
}
