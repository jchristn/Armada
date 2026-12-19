import { useCallback, useEffect, useState } from 'react';
import { enumerateAgentTasks, enumerateConsults, enumerateEscalations, enumerateFindings, enumerateMessages, getEffectiveGuards, getLineageRetrospective } from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import type { EnumerationResult, Escalation, GuardsInForce, LineageRetrospective, PageParams } from 'armada-ai-client/types/models';
import type { HandSources } from '../../lib/hands';
import { useLiveRefresh } from '../../lib/useLiveRefresh';

export interface LineageFeedback {
  sources: HandSources;
  escalations: Escalation[];
  inForce: GuardsInForce | null;
  retrospective: LineageRetrospective | null;
  /** True when a part could not be read or is longer than what was read, so the drawing may miss some. */
  partial: boolean;
}

/** Pages of 100 read for each kind of hand: beyond that the drawing says that it is not complete. */
const MAX_PAGES = 3;

/** What employees handed one another in one piece of work, the limits on it, and what it took. */
export function useLineageFeedback(lineageId: string): LineageFeedback | null {
  const [feedback, setFeedback] = useState<LineageFeedback | null>(null);
  const load = useCallback(async () => {
    let partial = false;
    async function all<T>(read: (query: PageParams & { lineageId: string }) => Promise<EnumerationResult<T>>): Promise<T[]> {
      try {
        const found = await fetchAllPages((page) => read({ ...page, lineageId }), { maxPages: MAX_PAGES });
        if ((found.totalRecords ?? 0) > found.objects.length) partial = true;
        return found.objects;
      } catch {
        partial = true;
        return [];
      }
    }
    const [tasks, consults, messages, findings, escalations, inForce, retrospective] = await Promise.all([
      all(enumerateAgentTasks), all(enumerateConsults), all(enumerateMessages), all(enumerateFindings), all(enumerateEscalations),
      getEffectiveGuards({ lineageId }).catch(() => null), getLineageRetrospective(lineageId).catch(() => null),
    ]);
    setFeedback({ sources: { tasks, consults, messages, findings, escalations }, escalations, inForce, retrospective, partial });
  }, [lineageId]);
  useEffect(() => { setFeedback(null); void load(); }, [load]);
  useLiveRefresh(['finding.', 'dispute.', 'escalation.', 'consult.', 'message.', 'task.', 'lineage.', 'freeze.'], () => { void load(); });
  return feedback;
}
