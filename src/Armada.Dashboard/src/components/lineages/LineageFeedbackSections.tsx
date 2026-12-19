import { useEffect, useMemo, useState } from 'react';
import { getLineageSummary } from 'armada-ai-client';
import type { LineageDetail, LineageSummary } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { buildHands, PERSON_NODE } from '../../lib/hands';
import { LINEAGE_OUTCOME_TEXT } from '../../lib/lineages';
import { API_EQUIVALENT_LABEL, formatUsd } from '../../lib/usageCost';
import { formatDurationMs } from '../../lib/fleetActionLabels';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { EscalationsTable } from '../feedback/FeedbackTables';
import FindingsCard from '../feedback/FindingsCard';
import KindMark from '../feedback/KindMark';
import LineageCounters from '../guards/LineageCounters';
import ApprovalFacts, { type ApprovalFact } from '../approvals/ApprovalFacts';
import HandsGraph from './HandsGraph';
import { useLineageFeedback } from './useLineageFeedback';

/** The feedback of one piece of work: how close it is to its limits, who handed what to whom, what reviewers found, and what went up. */
export default function LineageFeedbackSections({ detail, people }: { detail: LineageDetail; people: string }) {
  const { t, locale } = useLocale();
  const feedback = useLineageFeedback(detail.lineage.id);
  const [summary, setSummary] = useState<LineageSummary | null>(null);
  const { id, state, lastActivityUtc } = detail.lineage;
  useEffect(() => { let current = true; getLineageSummary(id).then((found) => { if (current) setSummary(found); }).catch(() => { if (current) setSummary(null); }); return () => { current = false; }; }, [id, state, lastActivityUtc]);
  const graph = useMemo(() => buildHands(detail, feedback?.sources), [detail, feedback]);
  const employeeName = useEmployeeNames(graph.nodes.map((node) => (node.id === PERSON_NODE ? null : node.id)));
  const hops = feedback?.inForce?.guards.flatMap((guard) => guard.limits).find((limit) => limit.setting === 'hopLimit');
  const took = feedback?.retrospective;
  const number = (value: number) => value.toLocaleString(locale);

  const facts: ApprovalFact[] = [];
  if (took) {
    facts.push({ key: 'time', label: took.final ? t('Time from start to end') : t('Time so far'), value: formatDurationMs(t, locale, took.elapsedMs) });
    if (took.findings.recorded && took.findings.total > 0) facts.push({ key: 'findings', label: t('Findings'), value: t('{{total}} raised, {{fixed}} fixed, {{rejected}} rejected, {{open}} open', { total: number(took.findings.total), fixed: number(took.findings.fixed), rejected: number(took.findings.rejected), open: number(took.findings.open) }) });
    facts.push({ key: 'rounds', label: t('Extra review rounds'), value: number(took.reworkRounds) });
    facts.push({ key: 'argued', label: t('Disputes and questions that went up'), value: `${number(took.disputes)} / ${number(took.escalations)}` });
    facts.push({ key: 'trips', label: t('Times a limit stopped it'), value: number(took.guardTrips) });
    facts.push({ key: 'people', label: t('Answers people gave'), value: took.attentionActs > 0 ? t('{{count}}, after a wait of {{time}} in all', { count: number(took.attentionActs), time: formatDurationMs(t, locale, took.attentionWaitedMs) }) : '0' });
    if (summary) {
      if (state !== 'Open') facts.unshift({ key: 'outcome', label: t('How it ended'), value: t(LINEAGE_OUTCOME_TEXT[summary.outcome] ?? summary.outcome) });
      facts.push({ key: 'employees', label: t('Employees who worked on it'), value: number(summary.employees) });
      if (summary.landed > 0) facts.push({ key: 'landed', label: t('Changes landed'), value: number(summary.landed) });
      if (summary.costMicros > 0) facts.push({ key: 'cost', label: t(API_EQUIVALENT_LABEL), value: `${formatUsd(summary.costMicros / 1e6)}${summary.unpricedTokens > 0 ? `. ${t('{{count}} tokens have no known price and are left out.', { count: number(summary.unpricedTokens) })}` : ''}` });
    }
    if (took.tokens > 0) facts.push({ key: 'tokens', label: t('Tokens'), value: number(took.tokens) });
  }

  return (
    <>
      {feedback?.inForce && detail.lineage.state !== 'Closed' && <LineageCounters inForce={feedback.inForce} />}
      {graph.edges.length > 0 && (
        <section className="card" style={{ marginBottom: '1rem' }} aria-label={t('Who handed what to whom')}>
          <div className="authority-sections-head"><h3>{t('Who handed what to whom')}</h3></div>
          <HandsGraph graph={graph} people={people || t('A person')} nameOf={(id) => employeeName(id) ?? id} hopLimit={hops?.enabled ? hops.limit : null} />
          {feedback?.partial && <p className="text-dim">{t('This work is large, so the picture leaves some of it out. The lists show all of it.')}</p>}
        </section>
      )}
      <FindingsCard of={{ lineageId: detail.lineage.id }} always />
      {feedback && feedback.escalations.length > 0 && (
        <section className="card" style={{ marginBottom: '1rem' }} aria-label={t('Escalations')}>
          <h3 className="kind-heading"><KindMark kind="escalation" signOnly />{t('Questions that went up')} ({feedback.escalations.length})</h3>
          <EscalationsTable tableKey="page-escalations" lineageId={detail.lineage.id} />
        </section>
      )}
      {facts.length > 0 && <section className="card" style={{ marginBottom: '1rem' }} aria-label={t('What it took')}><h3 style={{ marginTop: 0 }}>{detail.lineage.state === 'Closed' ? t('What it took') : t('What it took so far')}</h3><ApprovalFacts facts={facts} /></section>}
    </>
  );
}
