import type { InboxItem, InsightComparison, InsightRow, InsightsReport, InsightVerdict, RevisionEffect } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { comparisonOf, INSIGHT_RANGES, insightRowName, insightsHref, insightTable, insightText, retuneOf, WINDOW_LABEL } from './insights';
import { serverWords } from './serverWords';

/*
 * The five questions of an owner, answered in plain sentences from what the API says. Pure, so every client answers alike.
 * A client picks a row or a sentence here. It never computes a rate, and it says that something is better, worse or low only when
 * two intervals do not overlap.
 */

export type InsightQuestion = 'attention' | 'struggling' | 'retune' | 'waiting' | 'allowance';

export interface InsightAnswer {
  question: InsightQuestion;
  /** Good and bad are shown with a word and a sign, never by color alone. */
  tone: 'good' | 'bad' | 'plain';
  /** The answer, in one sentence. */
  answer: string;
  /** What it rests on: the numbers, and what to read them with. */
  evidence: string[];
  links: { label: string; to: string }[];
}

export const INSIGHT_QUESTION_TEXT: Record<InsightQuestion, string> = {
  attention: 'How much of my attention did it take?',
  struggling: 'Which employee is struggling?',
  retune: 'Did the latest retune help?',
  waiting: 'What has waited for me the longest?',
  allowance: 'Where did the allowance go?',
};
export const INSIGHT_QUESTIONS: readonly InsightQuestion[] = ['attention', 'struggling', 'retune', 'waiting', 'allowance'];

const ATTENTION_ANSWER: Record<InsightVerdict, string> = {
  Better: 'Each shipped change took less attention than before.',
  Worse: 'Each shipped change took more attention than before.',
  NoMeasurableChange: 'Each shipped change took about as much attention as before.',
  NotEnoughData: 'Too little shipped to say whether each change took more or less.',
  NotCompared: 'There is nothing from before to compare with.',
  Unavailable: 'There is nothing from before to compare with.',
};

// A reason is a sentence of its own. Inside another sentence it must not bring a second full stop.
const withoutStop = (text: string): string => text.replace(/[.。]$/u, '');

/** This range against the one before. Read it beside the backlog, because items nobody answers would make it look better. */
export function attentionAnswer(t: Translate, report: InsightsReport, range: string): InsightAnswer {
  const acts = report.values.attentionActs;
  const ratio = comparisonOf(report, 'attentionPerChange');
  const before = comparisonOf(report, 'attentionActs')?.before;
  const links = [{ label: 'See attention', to: insightsHref('attention', { range }) }];
  if (!acts || acts.unavailable) return { question: 'attention', tone: 'plain', answer: t('There is no number yet.'), evidence: [insightText(t, acts)], links };
  const past = INSIGHT_RANGES.find((item) => item.key === range)?.before ?? 'the 7 days before';
  const count = acts.numerator ?? 0;
  const answer = before && !before.unavailable
    ? t('{count, plural, =0 {Nobody had to act} one {People acted once} other {People acted # times}}, against {{before}} in {{past}}.', { count, before: before.text, past: t(past) })
    : t('{count, plural, =0 {Nobody had to act.} one {People acted once.} other {People acted # times.}}', { count });
  const evidence = [t(ATTENTION_ANSWER[ratio?.verdict ?? 'Unavailable'])];
  if (ratio) evidence.push(t('Acts for each change: {{after}}. Before: {{before}}.', { after: withoutStop(insightText(t, ratio.after)), before: withoutStop(insightText(t, ratio.before)) }));
  const open = report.values.attentionBacklog;
  if (open && !open.unavailable) evidence.push(t('{count, plural, =0 {Nothing waits for you now.} one {One item waits for you now.} other {# items wait for you now.}}', { count: open.numerator ?? 0 }));
  return { question: 'attention', tone: ratio?.verdict === 'Better' ? 'good' : ratio?.verdict === 'Worse' ? 'bad' : 'plain', answer, evidence, links };
}

/** The employee whose whole interval lies on the wrong side of that of everybody together, the furthest one first. Null when nobody does. */
export function strugglingEmployee(report: InsightsReport): { row: InsightRow; measure: 'firstPassRate' | 'failureRate' } | null {
  const rows = insightTable(report, 'by_employee')?.rows ?? [];
  for (const measure of ['firstPassRate', 'failureRate'] as const) {
    const all = report.values[measure];
    if (all?.lower == null || all.upper == null) continue;
    const low = measure === 'firstPassRate';
    const behind = rows.filter((row) => { const own = row.values[measure]; return own?.value != null && (low ? own.upper! < all.lower! : own.lower! > all.upper!); })
      .sort((a, b) => (low ? 1 : -1) * (a.values[measure].value! - b.values[measure].value!));
    if (behind.length > 0) return { row: behind[0], measure };
  }
  return null;
}

/** Needs the People view with its by_employee table. */
export function strugglingAnswer(t: Translate, report: InsightsReport, range: string): InsightAnswer {
  const question = 'struggling';
  const table = insightTable(report, 'by_employee');
  const links = [{ label: 'See people', to: insightsHref('people', { range }) }];
  const found = strugglingEmployee(report);
  if (found && table) {
    const name = insightRowName(t, table, found.row);
    const first = found.measure === 'firstPassRate';
    return {
      question, tone: 'bad', answer: t(first ? '{{name}}: its work passes the first review less often than that of the others.' : '{{name}}: its missions fail more often than those of the others.', { name }),
      evidence: [t(first ? 'Passed the first review: {{own}}. Everybody together: {{all}}.' : 'Failed: {{own}}. Everybody together: {{all}}.', { own: insightText(t, found.row.values[found.measure]), all: insightText(t, report.values[found.measure]) })],
      links: [{ label: 'Open the employee', to: `/employees/${encodeURIComponent(found.row.key)}` }, ...links],
    };
  }
  const rated = (table?.rows ?? []).filter((row) => row.values.firstPassRate?.value != null).sort((a, b) => a.values.firstPassRate.value! - b.values.firstPassRate.value!);
  if (!table || rated.length === 0) return { question, tone: 'plain', answer: t('There is too little reviewed work to say.'), evidence: [t('A rate needs at least five reviewed missions of one employee. A longer range may have them.')], links };
  return {
    question, tone: 'plain', answer: t('Nobody stands out.'),
    evidence: [t('The lowest first-pass rate is that of {{name}}: {{rate}}. It is not measurably lower than that of everybody together: {{all}}.', { name: insightRowName(t, table, rated[0]), rate: insightText(t, rated[0].values.firstPassRate), all: insightText(t, report.values.firstPassRate) })],
    links,
  };
}

function moved(effect: RevisionEffect, verdict: InsightVerdict): InsightComparison[] {
  return effect.measures.filter((item) => item.verdict === verdict);
}

/** What a revision changed, in one sentence. `measureName` gives the name of a definition in the reader's language. */
export function effectSentence(t: Translate, effect: RevisionEffect, measureName: (id: string) => string): { tone: InsightAnswer['tone']; text: string } {
  const better = moved(effect, 'Better').map((item) => measureName(item.definitionId)).join(', ');
  const worse = moved(effect, 'Worse').map((item) => measureName(item.definitionId)).join(', ');
  if (better && worse) return { tone: 'plain', text: t('In part. Better: {{better}}. Worse: {{worse}}.', { better, worse }) };
  if (better) return { tone: 'good', text: t('Yes. Better: {{better}}.', { better }) };
  if (worse) return { tone: 'bad', text: t('No. Worse: {{worse}}.', { worse }) };
  return { tone: 'plain', text: t('It is too early to say. There is no measurable change yet.') };
}

/** Before and after of one measure. */
export function beforeAfterText(t: Translate, comparison: InsightComparison, measureName: (id: string) => string): string {
  const before = comparison.before;
  // "0 of 0 before" reads as a measurement; say that there was nothing to compare with.
  if (!before || before.unavailable || before.denominator === 0 || (before.value == null && before.numerator == null)) {
    return t('{{measure}}: {{after}} after, nothing to compare with before.', { measure: measureName(comparison.definitionId), after: insightText(t, comparison.after) });
  }
  return t('{{measure}}: {{before}} before, {{after}} after.', { measure: measureName(comparison.definitionId), before: insightText(t, comparison.before), after: insightText(t, comparison.after) });
}

/** Needs the retunes table of the Organization view, newest first, and the effect of its first row. */
export function retuneAnswer(t: Translate, report: InsightsReport, effect: RevisionEffect | null, measureName: (id: string) => string, formatDate: (day: string) => string): InsightAnswer {
  const question = 'retune';
  const row = insightTable(report, 'retunes')?.rows[0];
  const retune = row ? retuneOf(row) : null;
  if (!row || !retune) return { question, tone: 'plain', answer: t('Nobody was retuned in the last 30 days.'), evidence: [], links: [{ label: 'See the organization', to: insightsHref('organization', { range: '30d' }) }] };
  const history = { label: 'See its revisions', to: `/employees/${encodeURIComponent(retune.employeeId)}?tab=history` };
  const when = t('{{name}} was changed on {{day}} (revision {{number}}).', { name: retune.name, day: formatDate(row.bucket ?? ''), number: retune.number });
  if (!effect) return { question, tone: 'plain', answer: t('The comparison could not be read.'), evidence: [when], links: [history] };
  const { tone, text } = effectSentence(t, effect, measureName);
  const shown = [...moved(effect, 'Better'), ...moved(effect, 'Worse')];
  return { question, tone, answer: text, evidence: [when, ...(shown.length ? shown : effect.measures.slice(0, 1)).slice(0, 2).map((item) => beforeAfterText(t, item, measureName))], links: [history] };
}

/** The item that has waited the longest, among those that say since when. */
export function oldestItem(items: readonly InboxItem[]): InboxItem | null {
  return [...items].filter((item) => item.waitingSinceUtc).sort((a, b) => Date.parse(a.waitingSinceUtc!) - Date.parse(b.waitingSinceUtc!))[0] ?? null;
}

/** Needs the Attention view and the Needs You list. */
export function waitingAnswer(t: Translate, report: InsightsReport, items: readonly InboxItem[]): InsightAnswer {
  const question = 'waiting';
  const oldest = oldestItem(items);
  const links = [{ label: 'Open Needs You', to: '/inbox' }];
  const open = report.values.attentionBacklog;
  if (open && !open.unavailable && open.numerator === 0) return { question, tone: 'good', answer: t('Nothing waits for you.'), evidence: [], links };
  const count = t('{count, plural, =0 {Nothing waits for you now.} one {One item waits for you now.} other {# items wait for you now.}}', { count: open?.numerator ?? items.length });
  if (!oldest) return { question, tone: 'plain', answer: insightText(t, report.values.attentionOldest), evidence: [count], links };
  const item = serverWords(t, { key: oldest.titleKey, params: oldest.messageParams }, oldest.title);
  return { question, tone: 'plain', answer: t('"{{item}}" has waited {{time}}.', { item, time: insightText(t, report.values.attentionOldest) }), evidence: [...(oldest.askedBy ? [t('{{name}} asks.', { name: oldest.askedBy })] : []), count], links };
}

/** Needs the Capacity view with its allowance, allowance_share and by_executive tables. */
export function allowanceAnswer(t: Translate, report: InsightsReport, range: string): InsightAnswer {
  const question = 'allowance';
  const links = [{ label: 'See capacity', to: insightsHref('capacity', { range }) }];
  const windows = insightTable(report, 'allowance');
  const shares = insightTable(report, 'allowance_share');
  const organizations = insightTable(report, 'by_executive');
  const loginName = (id: string | null) => windows?.rows.find((row) => row.key === id)?.name ?? id ?? '';
  const evidence: string[] = [];
  // The fullest window is the one that stops work first.
  const fullest = [...(windows?.rows ?? [])].filter((row) => row.values.allowanceUsed?.value != null).sort((a, b) => b.values.allowanceUsed.value! - a.values.allowanceUsed.value!)[0];
  if (fullest) {
    const runsOut = fullest.values.windowRunsOutIn;
    const words = { login: fullest.name ?? fullest.key, window: t(WINDOW_LABEL[fullest.group ?? ''] ?? fullest.group ?? ''), used: insightText(t, fullest.values.allowanceUsed) };
    evidence.push(runsOut && !runsOut.unavailable
      ? t('Fullest now: {{login}}, {{window}}, {{used}} used. At this rate it runs out in {{time}}.', { ...words, time: runsOut.text })
      : t('Fullest now: {{login}}, {{window}}, {{used}} used. It starts again before it runs out.', words));
  }
  // The server lists the login with the most tokens first.
  const login = shares?.rows[0]?.group ?? null;
  const top = [...(shares?.rows ?? [])].filter((row) => row.group === login && row.values.allowanceShare?.value != null).sort((a, b) => b.values.allowanceShare.value! - a.values.allowanceShare.value!)[0];
  if (top && shares) return { question, tone: 'plain', answer: t('The largest part of {{login}} went to {{name}}: {{share}}.', { login: loginName(login), name: insightRowName(t, shares, top), share: insightText(t, top.values.allowanceShare) }), evidence, links };
  const most = [...(organizations?.rows ?? [])].filter((row) => (row.values.tokens?.value ?? 0) > 0).sort((a, b) => b.values.tokens.value! - a.values.tokens.value!)[0];
  if (most && organizations) return { question, tone: 'plain', answer: t('{{name}} used the most: {{tokens}} tokens.', { name: insightRowName(t, organizations, most), tokens: insightText(t, most.values.tokens) }), evidence, links };
  return { question, tone: 'plain', answer: t('No tokens were recorded in this time.'), evidence, links };
}

/** The word that goes with the sign of an answer's tone. */
export const INSIGHT_TONE_TEXT: Record<InsightAnswer['tone'], string> = { good: 'Good news', bad: 'Look at this', plain: 'For your information' };

