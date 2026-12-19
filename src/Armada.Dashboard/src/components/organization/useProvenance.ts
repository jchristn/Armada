import { useCallback, useState } from 'react';
import { getEmployeeRevision } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { provenanceText } from '../../lib/organization';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useUserNames } from '../../lib/useUserNames';

/**
 * Where each employee came from, in one sentence. Who hired it is on the employee; who directed the hire is on its first
 * revision, which is read once the person points at or moves to the employee (`ask`).
 */
export function useProvenance(employees: readonly Employee[]): { text: (employee: Employee) => string; ask: (employee: Employee) => void } {
  const { t, formatDate } = useLocale();
  const userName = useUserNames();
  const known = new Map(employees.map((employee) => [employee.id, employee.name]));
  const employeeName = useEmployeeNames(employees.map((employee) => (employee.createdByEmployeeId && !known.has(employee.createdByEmployeeId) ? employee.createdByEmployeeId : null)));
  const [directed, setDirected] = useState<Record<string, string | null>>({});

  const ask = useCallback((employee: Employee) => {
    if (!employee.createdByEmployeeId || employee.id in directed) return;
    setDirected((current) => ({ ...current, [employee.id]: null }));
    getEmployeeRevision(employee.id, 1)
      .then((revision) => setDirected((current) => ({ ...current, [employee.id]: revision.directedByUserId })))
      .catch(() => undefined);
  }, [directed]);

  const text = (employee: Employee) => provenanceText(t, {
    date: formatDate(employee.createdUtc),
    hiredBy: employee.createdByEmployeeId ? known.get(employee.createdByEmployeeId) ?? employeeName(employee.createdByEmployeeId) ?? employee.createdByEmployeeId : null,
    createdBy: employee.createdByUserId ? userName(employee.createdByUserId) : null,
    directedBy: userName(directed[employee.id]),
  });
  return { text, ask };
}
