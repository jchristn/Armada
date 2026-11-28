import { useEffect, useMemo, useState } from 'react';
import { previewPersonaPriorities } from '../api/client';
import type { PersonaCaptainPriority, PersonaPriorityAvailability, PersonaPriorityExhaustion, PersonaPriorityPreview } from '../types/models';

/** How long the editor waits after the last change before it asks the router again. */
export const PERSONA_PREVIEW_DEBOUNCE_MS = 400;

/** The preview state: the router's counts, or null while loading or when this server has no preview route. */
export interface PersonaPriorityPreviewState {
  preview: PersonaPriorityPreview | null;
  unavailable: boolean;
}

/**
 * Exact "matches now" counts for a persona's priority list as it is being edited: the unsaved list is sent in place of
 * the saved one, so each row shows what the router itself would match, how many can take work and how many are free.
 * Shared by the dashboard and mobile persona editors.
 */
export function usePersonaPriorityPreview(
  persona: string | undefined,
  priorities: PersonaCaptainPriority[],
  availability: PersonaPriorityAvailability,
  exhaustion: PersonaPriorityExhaustion,
): PersonaPriorityPreviewState {
  const [state, setState] = useState<PersonaPriorityPreviewState>({ preview: null, unavailable: false });
  const key = useMemo(() => JSON.stringify({ persona, priorities, availability, exhaustion }), [persona, priorities, availability, exhaustion]);

  // The request is rebuilt from the serialized key, so an equal list with a new identity does not ask again.
  useEffect(() => {
    const request = JSON.parse(key) as { persona?: string; priorities: PersonaCaptainPriority[]; availability: PersonaPriorityAvailability; exhaustion: PersonaPriorityExhaustion };
    if (request.priorities.length === 0) return;
    const controller = new AbortController();
    const timer = setTimeout(() => {
      previewPersonaPriorities({
        persona: request.persona || null, captainPriorities: request.priorities, priorityAvailability: request.availability, priorityExhaustion: request.exhaustion,
      }, controller.signal)
        .then((preview) => { if (!controller.signal.aborted) setState({ preview, unavailable: false }); })
        .catch(() => { if (!controller.signal.aborted) setState({ preview: null, unavailable: true }); });
    }, PERSONA_PREVIEW_DEBOUNCE_MS);
    return () => { clearTimeout(timer); controller.abort(); };
  }, [key]);

  return state;
}
