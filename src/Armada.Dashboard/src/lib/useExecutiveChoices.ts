import { useEffect, useState } from 'react';
import type { Employee } from 'armada-ai-client/types/models';
import { listWorkingEmployees } from './employees';
import { isRemote } from './remoteAgents';

/** The executives that people can talk to; those that the organization hired come first. Null until they are read. */
export function useExecutiveChoices(): Employee[] | null {
  const [executives, setExecutives] = useState<Employee[] | null>(null);
  useEffect(() => {
    listWorkingEmployees().then((rows) => setExecutives(rows.filter((row) => row.hasOffice && !isRemote(row)).sort((a, b) => Number(a.isBuiltIn) - Number(b.isBuiltIn) || a.name.localeCompare(b.name)))).catch(() => setExecutives([]));
  }, []);
  return executives;
}
