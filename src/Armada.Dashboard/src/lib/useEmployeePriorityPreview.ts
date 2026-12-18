import { useEffect, useMemo, useState } from 'react';
import { previewEmployeePriorities } from 'armada-ai-client';
import type { EmployeeCaptainPriority, EmployeePriorityAvailability, EmployeePriorityExhaustion, EmployeePriorityPreview } from 'armada-ai-client/types/models';

/** How long the editor waits after the last change before it asks the router again. */
export const EMPLOYEE_PREVIEW_DEBOUNCE_MS = 400;

/** The preview state: the router's counts, or null while loading or when this server has no preview route. */
export interface EmployeePriorityPreviewState {
  preview: EmployeePriorityPreview | null;
  unavailable: boolean;
}

/**
 * Exact "matches now" counts for an employee's priority list as it is being edited: the unsaved list is sent in place of
 * the saved one, so each row shows what the router itself would match, how many can take work and how many are free.
 * Shared by the dashboard and mobile employee editors.
 */
export function useEmployeePriorityPreview(
  employee: string | undefined,
  priorities: EmployeeCaptainPriority[],
  availability: EmployeePriorityAvailability,
  exhaustion: EmployeePriorityExhaustion,
): EmployeePriorityPreviewState {
  const [state, setState] = useState<EmployeePriorityPreviewState>({ preview: null, unavailable: false });
  const key = useMemo(() => JSON.stringify({ employee, priorities, availability, exhaustion }), [employee, priorities, availability, exhaustion]);

  // The request is rebuilt from the serialized key, so an equal list with a new identity does not ask again.
  useEffect(() => {
    const request = JSON.parse(key) as { employee?: string; priorities: EmployeeCaptainPriority[]; availability: EmployeePriorityAvailability; exhaustion: EmployeePriorityExhaustion };
    if (request.priorities.length === 0) return;
    const controller = new AbortController();
    const timer = setTimeout(() => {
      previewEmployeePriorities({
        employee: request.employee || null, captainPriorities: request.priorities, priorityAvailability: request.availability, priorityExhaustion: request.exhaustion,
      }, controller.signal)
        .then((preview) => { if (!controller.signal.aborted) setState({ preview, unavailable: false }); })
        .catch(() => { if (!controller.signal.aborted) setState({ preview: null, unavailable: true }); });
    }, EMPLOYEE_PREVIEW_DEBOUNCE_MS);
    return () => { clearTimeout(timer); controller.abort(); };
  }, [key]);

  return state;
}
