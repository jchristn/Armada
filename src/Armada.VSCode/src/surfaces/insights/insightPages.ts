/*
 * Insights in an editor tab: an overview that answers five questions in sentences, and a page for each view with its
 * numbers and tables. Every number is the Admiral's own text, so it reads the same here as on the dashboard and the phone.
 */

import { getEmployeeRevisionEffect, getInbox, getInsightsA2a, getInsightsAttention, getInsightsCapacity, getInsightsCost, getInsightsDefinitions, getInsightsEscalations, getInsightsFeedback, getInsightsGuards, getInsightsOrganization, getInsightsPeople, getInsightsPublishing, getInsightsStatus, getInsightsWakes } from 'armada-ai-client';
import type { InsightDefinition, InsightRow, InsightsQuery, InsightsReport, InsightsRollupStatus, InsightTable, InsightView } from 'armada-ai-client/types/models';
import { allowanceAnswer, attentionAnswer, INSIGHT_QUESTION_TEXT, INSIGHT_TONE_TEXT, InsightAnswer, retuneAnswer, strugglingAnswer, waitingAnswer } from '@dashboard/lib/insightAnswers';
import { comparisonOf, DEFAULT_INSIGHT_RANGE, INSIGHT_RANGES, INSIGHT_VERDICT_TEXT, INSIGHTS_PATH, insightPart, insightRowHref, insightRowName, insightSentence, insightTable, insightText, retuneOf, WINDOW_LABEL } from '@dashboard/lib/insights';
import { ROOT_KIND_TEXT } from '@dashboard/lib/lineages';
import { formatDate } from '../../util/format';
import { keys, t, tf, TemplateParams } from '../../i18n';
import { describeError } from '../../transport/errors';
import type { DetailLink, DetailListItem, DetailPage, DetailSection, DetailTableCell, Tone } from '../ops/detailHtml';

export const OPEN_INSIGHTS_COMMAND = 'armada.insights.open';
export const INSIGHTS_RANGE_COMMAND = 'armada.insights.range';
export const INSIGHTS_EXPORT_COMMAND = 'armada.insights.export';

export const OVERVIEW = 'Overview';
export type InsightPageName = InsightView | typeof OVERVIEW;

/** Rows asked for of each table. The export has every row. */
const TABLE_ROWS = 200;

const words = (text: string, params?: TemplateParams): string => (params ? tf(text, params) : t(text));

const HELP = keys({
  Attention: 'How much of a person\'s time the work took, and what still waits.',
  Organization: 'What each organization shipped, and how often it was right the first time.',
  People: 'A scorecard for each employee.',
  Cost: 'Tokens and API-equivalent cost by employee, team, organization and piece of work.',
  Feedback: 'What became of findings, and how often each reviewer was right.',
  Escalations: 'Questions that employees sent up, by who settled them.',
  Guards: 'Limits that stopped work, and how often they were wrong.',
  Wakes: 'Standing orders, and how often a wake found something.',
  A2a: 'Tasks to and from other teams, and what employees asked one another.',
  Publishing: 'Releases: how often they succeeded and how long they took.',
  Capacity: 'Where the allowance went, what waited for a seat, and which tier was too low.',
});

/** The views, in the order of the dashboard's tabs: the name of each and what a person learns from it. */
export const INSIGHT_VIEWS: ReadonlyArray<{ view: InsightView; label: string; help: string; tab: string; read: (query: InsightsQuery) => Promise<InsightsReport> }> = [
  { view: 'Attention', label: 'Attention', help: HELP.Attention, tab: 'attention', read: getInsightsAttention },
  { view: 'Organization', label: 'Organization', help: HELP.Organization, tab: 'organization', read: getInsightsOrganization },
  { view: 'People', label: 'People', help: HELP.People, tab: 'people', read: getInsightsPeople },
  { view: 'Cost', label: 'Usage and Cost', help: HELP.Cost, tab: 'capacity', read: getInsightsCost },
  { view: 'Feedback', label: 'Feedback', help: HELP.Feedback, tab: 'feedback', read: getInsightsFeedback },
  { view: 'Escalations', label: 'Escalations', help: HELP.Escalations, tab: 'feedback', read: getInsightsEscalations },
  { view: 'Guards', label: 'Guards', help: HELP.Guards, tab: 'guards', read: getInsightsGuards },
  { view: 'Wakes', label: 'Wakes', help: HELP.Wakes, tab: 'wakes', read: getInsightsWakes },
  { view: 'A2a', label: 'A2A', help: HELP.A2a, tab: 'a2a', read: getInsightsA2a },
  { view: 'Publishing', label: 'Publishing', help: HELP.Publishing, tab: 'publishing', read: getInsightsPublishing },
  { view: 'Capacity', label: 'Capacity', help: HELP.Capacity, tab: 'capacity', read: getInsightsCapacity },
];

/** The page a tab shows, written "People@30d". Anything unknown reads as the overview of the last seven days. */
export function readInsightsId(id: string): { name: InsightPageName; range: string } {
  const [name, range] = id.split('@');
  return {
    name: INSIGHT_VIEWS.find((one) => one.view === name)?.view ?? OVERVIEW,
    range: INSIGHT_RANGES.some((one) => one.key === range) ? range : DEFAULT_INSIGHT_RANGE,
  };
}

export function insightsId(name: InsightPageName, range: string): string {
  return `${name}@${range}`;
}

/** A page of Armada as a command: an employee and a lineage open here, anything else as its dashboard page. */
export function hrefLink(href: string): DetailLink {
  const employee = /^\/employees\/([^/?]+)$/.exec(href);
  if (employee) return { command: 'armada.employee.open', args: [decodeURIComponent(employee[1])] };
  const lineage = /^\/lineages\/([^/?]+)$/.exec(href);
  if (lineage) return { command: 'armada.lineage.open', args: [decodeURIComponent(lineage[1])] };
  const tab = /^\/insights\?tab=([a-z0-9]+)(?:&range=(\w+))?$/.exec(href);
  const view = tab ? INSIGHT_VIEWS.find((one) => one.view.toLowerCase() === tab[1])?.view : undefined;
  if (tab && view) return { command: OPEN_INSIGHTS_COMMAND, args: [view, tab[2] ?? DEFAULT_INSIGHT_RANGE] };
  return { command: 'armada.page.open', args: [href] };
}

const ANSWER_TONE: Record<InsightAnswer['tone'], Tone> = { good: 'ok', bad: 'warn', plain: 'info' };

/** One question of the overview: the answer with a word for good or bad, what it rests on, and where to read more. */
export function answerSection(answer: InsightAnswer): DetailSection {
  const items: DetailListItem[] = [
    { label: answer.answer, detail: answer.evidence.join(' ') || undefined, status: answer.tone === 'plain' ? undefined : { label: INSIGHT_TONE_TEXT[answer.tone], tone: ANSWER_TONE[answer.tone] } },
    ...answer.links.map((link) => ({ label: t(link.label), link: hrefLink(link.to) })),
  ];
  return { kind: 'list', title: INSIGHT_QUESTION_TEXT[answer.question], items };
}

/** The name of a definition in the display language. */
export type MeasureName = (id: string) => string;

export function measureNames(definitions: readonly InsightDefinition[]): MeasureName {
  const names = new Map(definitions.map((definition) => [definition.id, definition.name]));
  return (id) => t(names.get(id) ?? id);
}

/** The heading numbers of a view: each with its counts and interval, and what it came to against the time before. */
export function measuresSection(report: InsightsReport, range: string, name: MeasureName): DetailSection {
  const before = INSIGHT_RANGES.find((one) => one.key === range)?.before ?? '';
  return {
    kind: 'table', title: 'In short',
    head: [t('Measure'), t(INSIGHT_RANGES.find((one) => one.key === range)?.label ?? range), t('Before'), t('Change')],
    note: before ? tf('Compared with {{past}}. A change is only called better or worse when chance does not explain it.', { past: t(before) }) : undefined,
    rows: Object.keys(report.values).map((id) => {
      const comparison = comparisonOf(report, id);
      return [{ text: name(id) }, { text: insightText(words, report.values[id]) }, { text: comparison ? insightText(words, comparison.before) : '' }, { text: comparison ? t(INSIGHT_VERDICT_TEXT[comparison.verdict]) : '' }];
    }),
  };
}

/** What the group of a row stands for, or nothing when it repeats what another column says or is an id. */
function groupText(table: InsightTable, row: InsightRow): string {
  const group = row.group ?? '';
  if (!group || /^[a-z]{3}_/.test(group)) return '';
  if (WINDOW_LABEL[group]) return t(WINDOW_LABEL[group]);
  const root = (ROOT_KIND_TEXT as Record<string, string>)[group];
  if (table.id === 'by_lineage' && root) return t(root);
  return table.id === 'heatmap' ? t(group) : insightPart(words, table.columns[0] ?? '', group);
}

/** A row of a trend is named by its day alone. */
const isDay = (row: InsightRow): boolean => row.bucket !== null && row.key === row.bucket && !row.name;

/** A table of a view as a real table: who or what each row is, then its numbers. Hours in which nobody acted are left out. */
export function insightTableSection(table: InsightTable, name: MeasureName): DetailSection {
  const rows = table.id === 'heatmap' ? table.rows.filter((row) => Object.values(row.values).some((value) => value.unavailable || (value.value ?? 0) > 0)) : table.rows;
  const dated = rows.some((row) => row.bucket);
  const named = rows.some((row) => !isDay(row));
  const grouped = rows.some((row) => groupText(table, row));
  const notes = [
    table.note ? insightSentence(words, table.note) : '',
    table.id === 'heatmap' && rows.length < table.rows.length ? t('Hours in which nobody acted are left out.') : '',
    table.dropped > 0 ? tf('Showing {{shown}} of {{total}}. The export has every row.', { shown: table.rows.length, total: table.totalRows }) : '',
  ].filter(Boolean).join(' ');
  return {
    kind: 'table', title: table.title, note: notes || undefined, empty: 'Nothing was counted in this time.',
    head: [...(dated ? [t('Day')] : []), ...(named ? [t(table.id === 'heatmap' ? 'Hour' : 'Name')] : []), ...(grouped ? [t('Part')] : []), ...table.columns.map(name)],
    rows: rows.map((row): DetailTableCell[] => {
      const retune = table.id === 'retunes' ? retuneOf(row) : null;
      const href = retune ? `/employees/${encodeURIComponent(retune.employeeId)}` : insightRowHref(table.id, row.key);
      const link = href ? hrefLink(href) : undefined;
      const what = isDay(row) ? '' : table.id === 'heatmap' ? `${row.key}:00` : insightRowName(words, table, row);
      return [
        ...(dated ? [{ text: formatDate(row.bucket) }] : []),
        ...(named ? [{ text: what, link }] : []),
        ...(grouped ? [{ text: groupText(table, row) }] : []),
        ...table.columns.map((id) => {
          const value = row.values[id];
          // The reason is the same in every row, so a cell says it when it is pointed at and the numbers above say it in full.
          return value?.unavailable ? { text: t('Unavailable'), hint: insightSentence(words, value.unavailableReason ?? '') } : { text: insightText(words, value) };
        }),
      ];
    }),
  };
}

function viewList(range: string): DetailSection {
  return { kind: 'list', title: 'Every view', items: INSIGHT_VIEWS.map(({ view, label, help }) => ({ label: t(label), detail: t(help), link: { command: OPEN_INSIGHTS_COMMAND, args: [view, range] } })) };
}

/** Says when the numbers are behind, and why. Nothing is said while the job that counts them is well. */
function statusSection(status: InsightsRollupStatus | undefined): DetailSection[] {
  return status && !status.healthy ? [{ kind: 'text', title: 'These numbers may be out of date', text: status.problem || t('The job that counts them has not finished lately.'), tone: 'warn' }] : [];
}

async function overviewSections(range: string): Promise<DetailSection[]> {
  // One question that cannot be answered says so in its own place, and the others still show.
  const ask = async (question: InsightAnswer['question'], answer: () => Promise<InsightAnswer>): Promise<DetailSection> => {
    try {
      return answerSection(await answer());
    } catch (err) {
      return { kind: 'text', title: INSIGHT_QUESTION_TEXT[question], text: describeError(err), tone: 'error' };
    }
  };
  const attention = getInsightsAttention({ range, table: 'trend' });
  return Promise.all([
    ask('attention', async () => attentionAnswer(words, await attention, range)),
    ask('struggling', async () => strugglingAnswer(words, await getInsightsPeople({ range, table: 'by_employee', limit: 500 }), range)),
    ask('retune', async () => {
      const [report, definitions] = await Promise.all([getInsightsOrganization({ range: '30d', table: 'retunes' }), getInsightsDefinitions()]);
      const row = insightTable(report, 'retunes')?.rows[0];
      const retune = row ? retuneOf(row) : null;
      const effect = retune ? await getEmployeeRevisionEffect(retune.employeeId, retune.number).catch(() => null) : null;
      return retuneAnswer(words, report, effect, measureNames(definitions), (day) => formatDate(day));
    }),
    ask('waiting', async () => waitingAnswer(words, await attention, await getInbox())),
    ask('allowance', async () => allowanceAnswer(words, await getInsightsCapacity({ range }), range)),
  ]);
}

/** The page a tab shows. An error is said on the page, so that a tab that moves to another view never keeps the numbers of the last one. */
export async function loadInsightsPage(id: string): Promise<DetailPage> {
  const { name, range } = readInsightsId(id);
  const view = INSIGHT_VIEWS.find((one) => one.view === name);
  const rangeLabel = t(INSIGHT_RANGES.find((one) => one.key === range)?.label ?? range);
  const page: DetailPage = {
    title: view ? t(view.label) : t('Insights'),
    kicker: `${view ? `${t('Insights')} \u00b7 ` : ''}${rangeLabel}`,
    actions: [
      ...(view ? [{ label: 'Overview', command: OPEN_INSIGHTS_COMMAND, args: [OVERVIEW, range] }] : []),
      { label: 'Change Range...', command: INSIGHTS_RANGE_COMMAND, args: [name, range] },
      { label: 'Export...', command: INSIGHTS_EXPORT_COMMAND, args: [name, range] },
      { label: 'Refresh', command: OPEN_INSIGHTS_COMMAND, args: [name, range] },
      { label: 'See Charts', command: 'armada.page.open', args: [`${INSIGHTS_PATH}?tab=${view?.tab ?? 'overview'}&range=${range}`] },
    ],
    sections: [],
  };
  const status = getInsightsStatus().catch(() => undefined);
  if (!view) {
    page.sections = [...statusSection(await status), ...(await overviewSections(range)), viewList(range)];
    return page;
  }
  try {
    const [report, definitions] = await Promise.all([view.read({ range, limit: TABLE_ROWS }), getInsightsDefinitions()]);
    const measure = measureNames(definitions);
    // Who did it comes first in usage and cost, because that is what the page is opened for.
    const tables = view.view === 'Cost' ? [...report.tables].sort((a, b) => Number(b.id === 'by_employee') - Number(a.id === 'by_employee')) : report.tables;
    const notes = report.notes.map((note) => insightSentence(words, note)).join('\n');
    const meaning = definitions.filter((one) => one.id in report.values || report.tables.some((table) => table.columns.includes(one.id)));
    page.sections = [
      ...statusSection(await status),
      { kind: 'markdown', text: t(view.help) },
      ...(notes ? [{ kind: 'text' as const, title: 'What to know', text: notes, tone: 'info' as const }] : []),
      measuresSection(report, range, measure),
      ...tables.map((table) => insightTableSection(table, measure)),
      ...(meaning.length ? [{ kind: 'list' as const, title: 'What the numbers mean', items: meaning.map((one) => ({ label: t(one.name), detail: t(one.text) })) }] : []),
    ];
  } catch (err) {
    page.sections = [{ kind: 'text', title: 'The numbers could not be read.', text: describeError(err), tone: 'error' }];
  }
  return page;
}

