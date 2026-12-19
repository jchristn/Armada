/*
 * One lineage beside the code it changed: what it took and what happened in it, oldest first. Its whole page, with the acts
 * a person may take, is the dashboard's.
 */

import { enumerateLineageTimeline, getLineage, getLineageSummary } from 'armada-ai-client';
import type { LineageDetail, LineageSummary, LineageTimelineEntry } from 'armada-ai-client/types/models';
import { lineageFacts, timelineWords, TIMELINE_KIND_TEXT } from '@dashboard/lib/lineageSummaryWords';
import { askedText, ROOT_KIND_TEXT } from '@dashboard/lib/lineages';
import { t, tf, TemplateParams } from '../../i18n';
import { statusTone } from '../ops/detailPages';
import type { DetailLink, DetailPage, DetailSection } from '../ops/detailHtml';
import { elapsed } from '../ops/presentation';

/** Entries of the timeline read for the page. */
const TIMELINE_ENTRIES = 200;

const words = (text: string, params?: TemplateParams): string => (params ? tf(text, params) : t(text));

function entryLink(entry: LineageTimelineEntry): DetailLink | undefined {
  if (entry.kind === 'Mission') return { command: 'armada.mission.open', args: [entry.id] };
  if (entry.kind === 'Finding') return { command: 'armada.findings.open', args: [entry.id] };
  return undefined;
}

function timelineSection(entries: readonly LineageTimelineEntry[], total: number): DetailSection {
  return {
    kind: 'list', title: total > entries.length ? tf('What happened, the first {{shown}} of {{total}}', { shown: entries.length, total }) : t('What happened'), empty: 'Nothing is recorded yet.',
    items: entries.map((entry) => {
      const { what, state } = timelineWords(words, entry);
      const took = entry.endUtc && entry.endUtc !== entry.startUtc ? elapsed(entry.startUtc, entry.endUtc, new Date(entry.endUtc)) : '';
      return {
        label: what,
        status: { label: state, tone: entry.kind === 'Mission' ? statusTone(entry.state) : entry.state === 'Failed' ? 'error' : 'muted' },
        detail: [t(TIMELINE_KIND_TEXT[entry.kind] ?? entry.kind), entry.employeeName ?? '', new Date(entry.startUtc).toLocaleString(), took ? tf('took {{time}}', { time: took }) : '', entry.hop ? tf('hop {{number}}', { number: entry.hop }) : ''].filter(Boolean).join(' \u00b7 '),
        link: entryLink(entry),
      };
    }),
  };
}

/** The page of a lineage. Pure, for tests. */
export function lineagePage(detail: LineageDetail, summary: LineageSummary, entries: readonly LineageTimelineEntry[], total: number): DetailPage {
  const { lineage, hold } = detail;
  const root = askedText(detail.missions);
  return {
    title: root || t(ROOT_KIND_TEXT[lineage.rootKind] ?? lineage.rootKind),
    kicker: `${t('Lineage')} \u00b7 ${t(ROOT_KIND_TEXT[lineage.rootKind] ?? lineage.rootKind)}`,
    subtitle: lineage.id,
    status: { label: lineage.state, tone: lineage.state === 'Open' ? 'info' : lineage.state === 'Frozen' ? 'warn' : 'muted' },
    actions: [{ label: 'Open in the dashboard', command: 'armada.page.open', args: [`/lineages/${encodeURIComponent(lineage.id)}`] }],
    sections: [
      ...(hold ? [{ kind: 'text' as const, title: 'This work is frozen.', text: hold.reason ?? t('A person decides whether it goes on.'), tone: 'warn' as const }] : []),
      { kind: 'fields', title: lineage.state === 'Closed' ? 'What it took' : 'What it took so far', rows: lineageFacts(words, summary, lineage.state).map(({ label, value }) => ({ label, value })) },
      timelineSection(entries, total),
    ],
  };
}

export async function loadLineagePage(id: string): Promise<DetailPage> {
  const [detail, summary, timeline] = await Promise.all([getLineage(id), getLineageSummary(id), enumerateLineageTimeline(id, { maxResults: TIMELINE_ENTRIES })]);
  const entries = timeline.objects ?? [];
  return lineagePage(detail, summary, entries, timeline.totalRecords ?? entries.length);
}
