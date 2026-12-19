import { useCallback, useEffect, useState } from 'react';
import { listMayDoAlone } from '../../lib/exposure';
import { useLiveRefresh } from '../../lib/useLiveRefresh';

/** What an employee may do without asking a person: undefined while it loads, null when it could not be read. */
export function useMayDoAlone(employeeId: string): string[] | null | undefined {
  const [acts, setActs] = useState<string[] | null | undefined>(undefined);
  const load = useCallback(() => { listMayDoAlone(employeeId).then(setActs).catch(() => setActs(null)); }, [employeeId]);
  useEffect(() => { load(); }, [load]);
  useLiveRefresh(['authority.'], load);
  return acts;
}
