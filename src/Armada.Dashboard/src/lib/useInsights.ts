import { useCallback, useEffect, useMemo, useState } from 'react';
import { apiErrorMessage, getInsights, getInsightsDefinitions } from 'armada-ai-client';
import type { InsightDefinition, InsightsQuery, InsightsReport, InsightView } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';

/** Reads of Insights, shared by the cards of a page: one request for one view and one set of filters. */

const KEEP_MS = 60000;
const reads = new Map<string, { at: number; report: Promise<InsightsReport> }>();
let definitions: Promise<InsightDefinition[]> | null = null;

/** The next read asks the server again. */
export function clearInsights(): void {
  reads.clear();
  definitions = null;
}

export function readInsights(view: InsightView, query: InsightsQuery): Promise<InsightsReport> {
  const key = JSON.stringify([view, Object.entries(query).filter(([, value]) => value != null).sort(([a], [b]) => a.localeCompare(b))]);
  const held = reads.get(key);
  if (held && Date.now() - held.at < KEEP_MS) return held.report;
  const report = getInsights(view, query);
  reads.set(key, { at: Date.now(), report });
  report.catch(() => { reads.delete(key); });
  return report;
}

export interface InsightsRead { report: InsightsReport | null; error: string; busy: boolean; retry: () => void }

/** A view for the filters given. The last report stays while the next one is read. A null view reads nothing. */
export function useInsights(view: InsightView | null, query: InsightsQuery, turn = 0): InsightsRead {
  const { t } = useLocale();
  const [state, setState] = useState<{ report: InsightsReport | null; error: string; busy: boolean }>({ report: null, error: '', busy: true });
  const [again, setAgain] = useState(0);
  const key = JSON.stringify(query);
  useEffect(() => {
    if (!view) return undefined;
    let current = true;
    setState((held) => ({ ...held, report: held.report?.view === view ? held.report : null, error: '', busy: true }));
    readInsights(view, JSON.parse(key) as InsightsQuery)
      .then((report) => { if (current) setState({ report, error: '', busy: false }); })
      .catch((error: unknown) => { if (current) setState({ report: null, error: apiErrorMessage(error, t('Failed to load insights.')), busy: false }); });
    return () => { current = false; };
  }, [view, key, turn, again, t]);
  const retry = useCallback(() => setAgain((count) => count + 1), []);
  return { ...state, retry };
}

export interface InsightWords {
  /** The name of a measure in the reader's language, or its id while the definitions are not here. */
  name: (id: string) => string;
  text: (id: string) => string;
  of: (id: string) => InsightDefinition | undefined;
}

/** What each measure means, from the API. */
export function useInsightDefinitions(): InsightWords {
  const { t } = useLocale();
  const [held, setHeld] = useState<InsightDefinition[]>([]);
  useEffect(() => {
    let current = true;
    definitions ??= getInsightsDefinitions();
    definitions.then((all) => { if (current) setHeld(all); }).catch(() => { definitions = null; });
    return () => { current = false; };
  }, []);
  return useMemo(() => {
    const byId = new Map(held.map((item) => [item.id, item]));
    return { of: (id) => byId.get(id), name: (id) => t(byId.get(id)?.name ?? id), text: (id) => t(byId.get(id)?.text ?? '') };
  }, [held, t]);
}
