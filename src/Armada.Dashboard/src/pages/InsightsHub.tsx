import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import type { Employee } from 'armada-ai-client/types/models';
import InsightsFilters from '../components/insights/InsightsFilters';
import InsightsOverview from '../components/insights/InsightsOverview';
import { INSIGHT_PANELS } from '../components/insights/InsightsPanels';
import { useBucketLabel } from '../components/insights/chartParts';
import PageHeader from '../components/shared/PageHeader';
import RefreshButton from '../components/shared/RefreshButton';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { listWorkingEmployees } from '../lib/employees';
import { hasData, INSIGHT_RANGES, insightSentence, INSIGHTS_TABS, readInsightsQuery, TAB_NEEDS, type InsightFilter, type InsightsTab } from '../lib/insights';
import { clearInsights, readInsights, useInsightDefinitions, useInsights } from '../lib/useInsights';

/** Insights: how the organization does, what it took from people, and where that comes from. */
export default function InsightsHub() {
  const { t, formatRelativeTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const [params, setParams] = useSearchParams();
  const day = useBucketLabel();
  const words = useInsightDefinitions();
  const query = useMemo(() => readInsightsQuery(params), [params]);
  const key = JSON.stringify(query);
  const [turn, setTurn] = useState(0);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [empty, setEmpty] = useState<ReadonlySet<InsightsTab>>(new Set(Object.keys(TAB_NEEDS) as InsightsTab[]));
  // The tabs whose check has answered once. Until then a tab keeps its room in the strip, so the strip does not move.
  const [known, setKnown] = useState<ReadonlySet<InsightsTab>>(new Set());
  const asked = params.get('tab');
  // Every view has the same period, time zone and notes. This one is read by the first tab too.
  const { report } = useInsights('Organization', query, turn);

  useEffect(() => { listWorkingEmployees().then(setEmployees).catch(() => undefined); }, []);

  // A tab with nothing to show in this range, nor in the last thirty days, is left out. One that cannot be read is shown and says why.
  useEffect(() => {
    let current = true;
    const base = readInsightsQuery(new URLSearchParams(key && Object.entries(JSON.parse(key) as Record<string, string>)));
    const days = INSIGHT_RANGES.find((item) => item.key === base.range)?.days ?? 7;
    const wide = { ...base, range: days < 30 ? '30d' : base.range };
    for (const [tab, need] of Object.entries(TAB_NEEDS) as [InsightsTab, NonNullable<(typeof TAB_NEEDS)[InsightsTab]>][]) {
      readInsights(need.view, wide).then((found) => need.measures.some((id) => hasData(found.values[id]))).catch(() => true)
        .then((has) => { if (current) setKnown((held) => (held.has(tab) ? held : new Set(held).add(tab))); if (current) setEmpty((held) => { if (held.has(tab) === !has) return held; const next = new Set(held); if (has) next.delete(tab); else next.add(tab); return next; }); });
    }
    return () => { current = false; };
  }, [key, turn]);

  const change = useCallback((changes: Partial<Record<InsightFilter | 'range', string | null>>) => {
    setParams((held) => {
      const next = new URLSearchParams(held);
      for (const [name, value] of Object.entries(changes)) if (value) next.set(name, value); else next.delete(name);
      return next;
    });
  }, [setParams]);
  const refresh = async () => { clearInsights(); setTurn((count) => count + 1); };
  const names = useMemo(() => new Map(employees.map((employee) => [employee.id, employee.name])), [employees]);
  const nameOf = useCallback((id: string) => names.get(id) ?? (id === 'direct' ? t('Direct') : null), [names, t]);

  const tabs: TabDef[] = INSIGHTS_TABS.map((tab) => ({
    ...tab, hidden: empty.has(tab.key) && known.has(tab.key) && asked !== tab.key,
    pending: tab.key in TAB_NEEDS && !known.has(tab.key) && asked !== tab.key,
    render: () => {
      if (tab.key === 'overview') return <InsightsOverview query={query} words={words} turn={turn} />;
      const Panel = INSIGHT_PANELS[tab.key];
      return <Panel query={query} words={words} turn={turn} nameOf={nameOf} />;
    },
  }));

  return (
    <div className="insights">
      <PageHeader title={t('Insights')} subtitle={t('How your organization does, and what it takes from you.')} actions={<RefreshButton onRefresh={refresh} title="Count again from the server" />} />
      <InsightsFilters values={query} onChange={change} employees={employees} direct={isAdmin || isTenantAdmin} />
      {/* The line keeps its place while the report loads, so the tabs below it do not move down when it arrives. */}
      <p className="text-dim insight-period" aria-busy={!report}>
        {report && <>
          {t('{{from}} to {{to}}, against {{before}} to {{until}}. Days are those of {{zone}}.', { from: day(report.period.from), to: day(report.period.to), before: day(report.previous.from), until: day(report.previous.to), zone: report.timeZone })}
          {report.rolledUtc && <> {t('Counted {{time}}.', { time: formatRelativeTime(report.rolledUtc) })}</>}
          {report.notes.map((note) => <span key={note} className="insight-period-note">{insightSentence(t, note)}</span>)}
        </>}
      </p>
      <Tabs tabs={tabs} defaultTabKey="overview" ariaLabel="Insights sections" />
    </div>
  );
}
