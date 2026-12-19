/*
 * A brief or report, a standing order and a wake as native pages in an editor tab (detailHtml.ts). A brief reads from
 * the top: who wrote it and for which time, what it says, and its figures, each of which opens the list it was counted
 * from. Pure, for tests.
 */

import type { Report, ReportMetric, StandingOrderDetail, Wake } from 'armada-ai-client/types/models';
import { foldQuiet, metricValue, orderWord, REPORT_AUDIENCE_TEXT, healthWord, wakeWord, type RecordWord } from '@dashboard/lib/executiveRecords';
import { metricLabel, REPORT_KIND_TEXT } from '@dashboard/lib/reports';
import { isListeningWake, oneTimeWakeAsker, oneTimeWakeNote, orderlessWakeTitle, scheduleText, WAKE_SOURCE_TEXT } from '@dashboard/lib/standingOrders';
import type { BadgeTone } from '@dashboard/lib/badgeTypes';
import { activeLocale, t, tf } from '../../i18n';
import { isDashboardRoute } from '../dashboard/routes';
import type { DetailAction, DetailLink, DetailListItem, DetailPage, DetailSection, Tone } from '../ops/detailHtml';
import { relative } from './recordTree';

const TONES: Record<BadgeTone, Tone> = { success: 'ok', info: 'info', running: 'info', warning: 'warn', failed: 'error', pending: 'info', cancelled: 'muted', skipped: 'muted' };

/** A state as the pill of a page. The pill translates its label. */
const pill = (word: RecordWord): { label: string; tone: Tone } => ({ label: word.text, tone: TONES[word.tone] });

/** A moment in the display language, with how long ago it was or how soon it comes. */
export function moment(utc: string | null | undefined): string {
  if (!utc) return '';
  const date = new Date(utc);
  return Number.isNaN(date.getTime()) ? utc : `${date.toLocaleString(activeLocale(), { dateStyle: 'medium', timeStyle: 'short' })} (${relative(utc)})`;
}

/** Translate, as the shared words take it. */
export const say = (text: string, params?: Record<string, string | number | null | undefined>): string => (params ? tf(text, params) : t(text));

/** Where a figure comes from: a dashboard page in a tab, or a web address in the browser; undefined when it names neither. */
export function metricLink(metric: Pick<ReportMetric, 'source'>): DetailLink | undefined {
  const source = metric.source?.trim();
  if (!source) return undefined;
  if (/^https?:\/\//i.test(source)) return { command: 'armada.openUrl', args: [source] };
  return isDashboardRoute(source) ? { command: 'armada.page.open', args: [source] } : undefined;
}

/** A brief or report as a page. */
export function reportPage(report: Report): DetailPage {
  const author = report.employeeName ?? report.employeeId;
  const list = (title: string, lines: string[] | null | undefined): DetailSection[] => (lines?.length ? [{ kind: 'list', title, items: lines.map((label): DetailListItem => ({ label })) }] : []);
  const sections: DetailSection[] = [
    ...(report.body ? [{ kind: 'markdown', text: report.body } as DetailSection] : []),
    ...list('Open problems', report.issues),
    ...list('Decisions', report.decisions),
  ];
  if (report.metrics?.length) {
    sections.push({
      kind: 'list', title: 'In numbers',
      items: report.metrics.map((metric) => ({
        label: `${metricValue(metric, (value) => value.toLocaleString(activeLocale()))}  ${metricLabel(say, metric)}`,
        description: metric.counted ? t('Counted by Armada') : tf('Reported by {{name}}', { name: author }),
        link: metricLink(metric),
      })),
    });
  }
  sections.push({
    kind: 'fields',
    rows: [
      { label: 'Written by', value: author, link: { command: 'armada.employee.open', args: [report.employeeId] } },
      { label: 'Written', value: moment(report.createdUtc) },
      { label: 'Covers the time since', value: moment(report.periodStartUtc) },
      { label: 'Readers', value: t(REPORT_AUDIENCE_TEXT[report.audience] ?? report.audience) },
      { label: 'Why now', value: report.wakeId ? t('A standing order woke it for this') : '', link: report.wakeId ? { command: 'armada.wake.open', args: [report.wakeId] } : undefined },
    ],
  });
  return { title: report.title, status: pill(healthWord(report.health)), kicker: t(REPORT_KIND_TEXT[report.kind] ?? report.kind), actions: [{ label: 'Copy', command: 'armada.copyText', args: [reportMarkdown(report)] }], sections };
}

/** A report as Markdown, to pass on. */
export function reportMarkdown(report: Report): string {
  const lines = (title: string, items: string[]): string => (items.length ? `## ${t(title)}\n\n${items.map((item) => `- ${item}`).join('\n')}` : '');
  return [
    `# ${report.title}`,
    report.body ?? '',
    lines('Open problems', report.issues ?? []),
    lines('Decisions', report.decisions ?? []),
    lines('In numbers', (report.metrics ?? []).map((metric) => `${metricLabel(say, metric)}: ${metricValue(metric)}`)),
  ].filter(Boolean).join('\n\n');
}

/** One wake as a line of a list. */
function wakeLine(wake: Wake): DetailListItem {
  const word = wakeWord(wake);
  const reason = t(WAKE_SOURCE_TEXT[wake.source] ?? wake.source);
  const said = wake.condition || wake.summary;
  return {
    label: said || reason,
    description: [said ? reason : '', relative(wake.startedUtc ?? wake.dueUtc)].filter(Boolean).join(' \u00b7 '),
    status: pill(word),
    link: { command: 'armada.wake.open', args: [wake.id] },
  };
}

/** A run of quiet wakes in one sentence. */
export function quietLine(quiet: readonly Wake[]): string {
  const first = quiet[quiet.length - 1];
  return tf('{{count}} quiet wakes, nothing to do. The first was {{when}}.', { count: quiet.length, when: relative(first.startedUtc ?? first.dueUtc) });
}

/** What a person may do with an order now. */
export function orderActions(order: StandingOrderDetail['order']): DetailAction[] {
  const held = order.state === 'Active' && order.isHeld;
  const actions: DetailAction[] = [];
  if (order.state === 'Paused' || order.state === 'Draft' || held) actions.push({ label: order.state === 'Draft' ? 'Start the order' : 'Resume the order', command: 'armada.order.resume', args: [order.id], primary: true });
  if (order.state === 'Active' || order.state === 'Frozen') actions.push({ label: 'Pause the order', command: 'armada.order.pause', args: [order.id] });
  if (order.state === 'Active' && !held) actions.push({ label: 'Wake now', command: 'armada.order.wake', args: [order.id] });
  return actions;
}

/** A standing order as a page: what it waits for, when it wakes, its latest wakes, and what it is asked to do. */
export function orderPage(detail: StandingOrderDetail): DetailPage {
  const { order, openWake } = detail;
  const { definition } = order;
  const waiting = order.state === 'Active' && !order.isHeld;
  return {
    title: definition.title,
    status: pill(orderWord(order)),
    subtitle: order.id,
    kicker: t('Standing order'),
    actions: orderActions(order),
    sections: [
      ...(order.isHeld ? [{ kind: 'text', title: 'A wake needs a person.', text: order.heldCondition ?? '', tone: 'warn' } as DetailSection] : []),
      ...(order.state === 'Paused' && order.pausedReason ? [{ kind: 'text', title: 'Paused', text: order.pausedReason } as DetailSection] : []),
      {
        kind: 'fields',
        rows: [
          { label: 'Employee', value: detail.employeeName ?? order.employeeId, link: { command: 'armada.employee.open', args: [order.employeeId] } },
          { label: 'When it wakes', value: scheduleText(say, order.definition) },
          { label: 'Now', value: openWake ? tf('It is awake. This wake started {{when}}.', { when: relative(openWake.startedUtc ?? openWake.createdUtc) }) : '', link: openWake ? { command: 'armada.wake.open', args: [openWake.id] } : undefined },
          { label: 'Next wake', value: waiting ? moment(order.nextDueUtc) : '' },
          { label: 'Last wake', value: moment(order.lastWakeUtc) },
        ],
      },
      { kind: 'list', title: 'Latest wakes', empty: 'No wake yet', items: foldQuiet(detail.recentWakes ?? []).map((run) => (run.wake ? wakeLine(run.wake) : { label: quietLine(run.quiet!), status: pill({ text: 'Quiet', tone: 'skipped' }) })) },
      {
        kind: 'fields', title: 'What it is asked to do',
        rows: [
          { label: 'Objective', value: definition.objective },
          { label: 'All is well when', value: definition.healthy ?? '' },
          { label: 'What it may do by itself', value: definition.mayDo ?? '' },
          { label: 'Who it turns to', value: definition.escalateTo ?? '' },
        ],
      },
    ],
  };
}

/** A wake as a page: why it started and what came of it. */
export function wakePage(wake: Wake, orderTitle?: string): DetailPage {
  const once = wake.source === 'Once';
  const waits = wake.state === 'Waiting';
  const why = once ? [oneTimeWakeAsker(say, wake), oneTimeWakeNote(say, wake)] : [t(WAKE_SOURCE_TEXT[wake.source] ?? wake.source), wake.note];
  return {
    title: orderTitle ?? t(orderlessWakeTitle(wake) ?? 'Wake'),
    status: pill(wakeWord(wake)),
    subtitle: wake.id,
    kicker: t('Wake'),
    actions: [
      ...(waits && !isListeningWake(wake) ? [{ label: 'Cancel the wake', command: 'armada.wake.cancel', args: [wake.id] }] : []),
      ...(orderlessWakeTitle(wake) ? [] : [{ label: 'See the standing order', command: 'armada.order.open', args: [wake.standingOrderId] }]),
    ],
    sections: [
      ...(wake.condition ? [{ kind: 'text', title: 'What it found', text: wake.condition, tone: wake.outcome === 'Attention' ? 'warn' : undefined } as DetailSection] : []),
      ...(wake.summary ? [{ kind: 'text', title: 'What came of it', text: wake.summary } as DetailSection] : []),
      {
        kind: 'fields',
        rows: [
          { label: once && !wake.startedUtc ? 'Why it wakes' : 'Why it woke', value: why.filter(Boolean).join(': ') },
          { label: waits ? 'Wakes at' : 'Due', value: moment(wake.dueUtc) },
          { label: 'Started', value: moment(wake.startedUtc) },
          { label: 'Ended', value: moment(wake.endedUtc) },
          { label: 'It answers in', value: once && wake.conversationId ? t('The conversation') : '', link: wake.conversationId ? { command: 'armada.page.open', args: [`/conversations/${encodeURIComponent(wake.conversationId)}`] } : undefined },
          { label: 'Voyage', value: wake.voyageId ?? '', code: true, link: wake.voyageId ? { command: 'armada.voyage.open', args: [wake.voyageId] } : undefined },
          { label: 'Everything it caused', value: wake.lineageId ?? '', code: true, link: wake.lineageId ? { command: 'armada.page.open', args: [`/lineages/${encodeURIComponent(wake.lineageId)}`] } : undefined },
        ],
      },
    ],
  };
}
