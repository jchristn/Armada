import type { InsightComparison, InsightRow, InsightsQuery, InsightsReport, InsightTable, InsightValue, InsightVerdict, InsightView } from 'armada-ai-client/types/models';
import { AGENT_TASK_STATE_TEXT } from './agentTasks';
import type { Translate } from './deploymentApprovalLabel';
import { dutyName, isDuty } from './duties';
import { FINDING_DISPOSITION_TEXT } from './feedback';
import { GUARD_TEXT } from './freezes';
import { fixed, localizeNumbers } from './numbers';

/*
 * Insights as every client shows it: tabs, ranges, chart ids, the names of parts, and the API's English words in the reader's
 * language. No React and no DOM. Nothing here computes a number: rates, intervals and verdicts come from the API.
 */

export const INSIGHTS_PATH = '/insights';

export type InsightsTab = 'overview' | 'attention' | 'organization' | 'people' | 'feedback' | 'guards' | 'wakes' | 'a2a' | 'publishing' | 'capacity';

export const INSIGHTS_TABS: readonly { key: InsightsTab; label: string; tooltip: string }[] = [
  { key: 'overview', label: 'Overview', tooltip: 'Five questions about your organization, answered in sentences.' },
  { key: 'attention', label: 'Attention', tooltip: 'How much of a person\'s time the work took, and what still waits.' },
  { key: 'organization', label: 'Organization', tooltip: 'What each organization shipped, and how often it was right the first time.' },
  { key: 'people', label: 'People', tooltip: 'A scorecard for each employee.' },
  { key: 'feedback', label: 'Feedback', tooltip: 'What became of findings, and how often each reviewer was right.' },
  { key: 'guards', label: 'Guards', tooltip: 'Limits that stopped work, and how often they were wrong.' },
  { key: 'wakes', label: 'Wakes', tooltip: 'Standing orders, and how often a wake found something.' },
  { key: 'a2a', label: 'A2A', tooltip: 'Tasks to and from other teams, and what employees asked one another.' },
  { key: 'publishing', label: 'Publishing', tooltip: 'Releases, how long they took, and keys that expire.' },
  { key: 'capacity', label: 'Capacity', tooltip: 'Usage windows of logins, seat time and waiting.' },
];

/** The measures that say whether a tab has anything to show. A tab without an entry is always shown. */
export const TAB_NEEDS: Partial<Record<InsightsTab, { view: InsightView; measures: readonly string[] }>> = {
  feedback: { view: 'Feedback', measures: ['findingsRaised', 'reviewerCatchRate'] },
  guards: { view: 'Guards', measures: ['guardTrips', 'lineagesFrozen'] },
  wakes: { view: 'Wakes', measures: ['wakes'] },
  a2a: { view: 'A2a', measures: ['remoteTasks', 'consults', 'messages'] },
  publishing: { view: 'Publishing', measures: ['releaseSuccess'] },
};

/** Whether anything was counted: a rate over nothing and an unavailable value are no data. */
export function hasData(value: InsightValue | undefined): boolean {
  if (!value || value.unavailable) return false;
  return (value.denominator ?? value.numerator ?? 0) > 0;
}

export const INSIGHT_RANGES: readonly { key: string; label: string; before: string; days: number }[] = [
  { key: '7d', label: 'Last 7 days', before: 'the 7 days before', days: 7 },
  { key: '30d', label: 'Last 30 days', before: 'the 30 days before', days: 30 },
  { key: '12w', label: 'Last 12 weeks', before: 'the 12 weeks before', days: 84 },
  { key: '26w', label: 'Last 26 weeks', before: 'the 26 weeks before', days: 182 },
  { key: '52w', label: 'Last 52 weeks', before: 'the 52 weeks before', days: 364 },
];
export const DEFAULT_INSIGHT_RANGE = '7d';

/** The filters of the hub, which are also its query string. */
export const INSIGHT_FILTERS = ['executiveId', 'subtreeId', 'employeeId', 'vesselId', 'duty', 'captainId', 'loginId'] as const;
export type InsightFilter = typeof INSIGHT_FILTERS[number];

/** The API's query for the hub's address. An unknown range reads as the last seven days. */
export function readInsightsQuery(params: URLSearchParams): InsightsQuery & { range: string } {
  const range = params.get('range');
  const query: Record<string, string> = { range: INSIGHT_RANGES.some((item) => item.key === range) ? range! : DEFAULT_INSIGHT_RANGE };
  for (const name of INSIGHT_FILTERS) { const value = params.get(name); if (value) query[name] = value; }
  return { ...query, range: query.range } as InsightsQuery & { range: string };
}

export function insightsHref(tab: InsightsTab, query: Partial<Record<InsightFilter | 'range', string | null | undefined>> = {}): string {
  const params = new URLSearchParams({ tab });
  for (const [name, value] of Object.entries(query)) if (value && !(name === 'range' && value === DEFAULT_INSIGHT_RANGE)) params.set(name, value);
  return `${INSIGHTS_PATH}?${params.toString()}`;
}

/** A chart: the table it draws, its number in the reporting matrix, and the Grafana dashboard of the same subject. */
export interface InsightChart {
  view: InsightView;
  table: string;
  title: string;
  /** What a person learns from it, in one sentence. */
  help: string;
  matrix?: string;
  grafana?: string;
}

/** Every chart of the hub. The numbers follow the order of "Chart ids" in the plan, from R37. */
export const INSIGHT_CHARTS = {
  attentionPerChange: { view: 'Attention', table: 'trend', matrix: 'R37', grafana: 'armada-attention', title: 'Human attention per shipped change', help: 'Lower is better. The bars show the changes shipped in the same time: with few of them the interval is wide.' },
  attentionByKind: { view: 'Attention', table: 'by_kind_trend', matrix: 'R38', grafana: 'armada-attention', title: 'Attention by kind', help: 'What people were asked for, and below it how long an item waited for its answer.' },
  attentionHeatmap: { view: 'Attention', table: 'heatmap', matrix: 'R39', title: 'When people act', help: 'Acts of people by the hour of your day.' },
  organizationHealth: { view: 'Organization', table: 'by_employee', matrix: 'R40', grafana: 'armada-organization', title: 'Organization health', help: 'A larger circle did more work. A darker one was right the first time more often. A dashed one has too little reviewed work to say.' },
  organizationWork: { view: 'Organization', table: 'trend', grafana: 'armada-organization', title: 'Work over time', help: 'Changes that landed, and how often work passed its first review.' },
  firstPassByEmployee: { view: 'People', table: 'by_employee', matrix: 'R41', title: 'First-pass rate by employee', help: 'The dot is the rate, the line is where the true rate most likely lies. Lines that overlap do not show a difference.' },
  firstPassTrend: { view: 'People', table: 'trend', title: 'First-pass rate over time', help: 'How often work passed its first review, and how much of it there was.' },
  dispositions: { view: 'Feedback', table: 'by_disposition_trend', matrix: 'R42', grafana: 'armada-agent-traffic', title: 'What became of findings', help: 'Findings by the answer they got.' },
  reviewers: { view: 'Feedback', table: 'by_reviewer', title: 'How often each reviewer was right', help: 'Findings that turned out right, out of all findings the reviewer raised.' },
  escalationFunnel: { view: 'Escalations', table: 'by_level', matrix: 'R43', grafana: 'armada-attention', title: 'Where escalations ended', help: 'Questions that employees sent up, by who settled them.' },
  guardTrips: { view: 'Guards', table: 'by_guard', matrix: 'R44', grafana: 'armada-guards', title: 'Guard trips', help: 'Which limits stopped or slowed work.' },
  guardTrend: { view: 'Guards', table: 'trend', grafana: 'armada-guards', title: 'Trips and frozen lineages', help: 'How often a limit stopped work, and how much work it froze.' },
  wakeOutcomes: { view: 'Wakes', table: 'by_outcome_trend', matrix: 'R45', grafana: 'armada-wakes', title: 'Wake outcomes', help: 'How wakes ended, and below it how late they started.' },
  remoteTasks: { view: 'A2a', table: 'by_state', matrix: 'R47', grafana: 'armada-a2a', title: 'A2A tasks', help: 'Tasks from other teams and to them, by how they stand.' },
  releaseLeadTime: { view: 'Publishing', table: 'releases', matrix: 'R48', grafana: 'armada-publishing', title: 'Release lead time', help: 'From the start of a release to the registry confirming it.' },
  organizationTokens: { view: 'Capacity', table: 'by_executive_trend', matrix: 'R49', grafana: 'armada-usage', title: 'Tokens by organization', help: 'What each organization took out of the allowance.' },
  capacityGates: { view: 'Capacity', table: 'by_gate', title: 'What missions waited for', help: 'Time that missions stood still, by what held them.' },
  capacityTrend: { view: 'Capacity', table: 'trend', grafana: 'armada-usage', title: 'Seats and waiting over time', help: 'How long captains worked, and how long missions waited for one.' },
  usageWindows: { view: 'Capacity', table: 'allowance', grafana: 'armada-usage', title: 'Usage windows', help: 'How full the windows of each login are now, and when they run out at this rate.' },
  tierRegret: { view: 'Capacity', table: 'tier_regret', matrix: 'R51', grafana: 'armada-captain-selection', title: 'Tier regret', help: 'Slices first sent to a cheaper tier, by how they ended. Many that moved up say that the tier was too low.' },
  tokensByEmployee: { view: 'Cost', table: 'by_employee', grafana: 'armada-usage', title: 'Tokens by employee', help: 'What each employee used itself.' },
  tokensByTeam: { view: 'Cost', table: 'by_subtree', grafana: 'armada-usage', title: 'Tokens by team', help: 'A manager with everybody below. A team inside another one counts in both.' },
} as const satisfies Record<string, InsightChart>;

export type InsightChartKey = keyof typeof INSIGHT_CHARTS;
export const LINEAGE_TIMELINE_CHART = 'R46';
export const RETUNE_EFFECT_CHART = 'R50';

export function insightTable(report: InsightsReport | null | undefined, id: string): InsightTable | undefined {
  return report?.tables.find((table) => table.id === id);
}

// The server's English in the reader's language

/** The reason of a time that nothing in its range has. Such a day is no gap in the data. */
export const NOTHING_TIMED = 'Nothing to measure in this range.';

/** Notes that the API words for its own readers, in the words of a screen. */
export const INSIGHT_SCREEN_SENTENCES: Record<string, string> = {
  'The first-pass rate is that of the revision itself within the range. GET /api/v1/employees/{id}/revisions/{n}/effect compares it with the revision before.': 'The first-pass rate is that of the revision itself. The history of the employee compares it with the revision before.',
  'A reading of this moment. The range and the filters other than loginId do not change it.': 'A reading of this moment. Of the filters, only the login changes it.',
  'A reading of this moment. The range and the filters other than loginId do not change it. It lists the logins that your organization used in the range.': 'A reading of this moment, for the logins that your organization used in this time. Of the filters, only the login changes it.',
};

/** Reasons and notes that come as they are. Every one is a catalog key. */
export const INSIGHT_SENTENCES: readonly string[] = [
  'No day of this range was rolled up.', 'No day of this range was rolled up. The rollup job counts days from the upgrade on.', 'It has no history.', 'It is not measured per row of this table.',
  'It is not recorded by executive.', 'It is not recorded by employee.', 'It is not recorded by duty.', 'It is not recorded by captain.', 'It is not recorded by login.', 'It is not recorded by vessel.', 'It is not recorded by revision.',
  'None of these tokens has a known price. Turn on Weathertop pricing in the settings.', 'Nothing to measure in this range.', 'There is no earlier revision.', 'Armada keeps no row of a refused request. See the A2A dashboard in Grafana.',
  'The Needs You list is a person\'s.', 'Nothing waits for you.', 'The items that wait do not say since when.', 'You follow no executive\'s office, so there is nothing to show. Ask its owner to add you.',
  'Armada has no reading of this window. Turn on usage capture for a captain of the login.', 'The window started again and the login has not been read since.', 'The provider does not say when the window starts again.', 'At this rate the window starts again before it runs out.',
  'An estimate: the tokens Armada recorded under the login, shared out by organization.', 'Only a tenant administrator sees how a whole login was shared, because it tells what other organizations used.',
  'A lineage is not recorded by duty, captain, login or vessel.', 'An employee filter keeps the lineages that were opened for it.',
];

const SENTENCE_PATTERNS: readonly [RegExp, string][] = [
  [/^It is measured on rows that are kept for (?<days>\d+) days, and the range begins before (?<day>[\d-]+)\.$/, 'It is measured on rows that are kept for {{days}} days, and the range begins before {{day}}.'],
  [/^Days before (?<day>[\d-]+) were not rolled up\. They are left out, not counted as zero\.$/, 'Days before {{day}} were not rolled up. They are left out, not counted as zero.'],
  [/^Only (?<counted>\d+) of the (?<days>\d+) days before were counted, so there is nothing to compare with\.$/, 'Only {{counted}} of the {{days}} days before were counted, so there is nothing to compare with.'],
  [/^Hours are those of (?<zone>.+)\.$/, 'Hours are those of {{zone}}.'],
];

function translated(t: Translate, text: string, patterns: readonly [RegExp, string][]): string | null {
  for (const [pattern, template] of patterns) {
    const match = pattern.exec(text);
    if (match) return t(template, { ...match.groups });
  }
  return null;
}

/** A reason or a note of the API in the reader's language. */
export function insightSentence(t: Translate, text: string): string {
  return translated(t, text, SENTENCE_PATTERNS) ?? t(INSIGHT_SCREEN_SENTENCES[text] ?? text);
}

const N = '[\\d,]+(?:\\.\\d+)?';
const VALUE_PATTERNS: readonly [RegExp, string][] = [
  [new RegExp(`^(?<part>${N}) of (?<whole>${N}) \\((?<rate>${N})%, (?<low>${N}) to (?<high>${N})\\)$`), '{{part}} of {{whole}} ({{rate}}%, {{low}} to {{high}})'],
  [new RegExp(`^(?<part>${N}) for (?<whole>${N}) \\((?<rate>${N}), (?<low>${N}) to (?<high>${N})\\)$`), '{{part}} for {{whole}} ({{rate}}, {{low}} to {{high}})'],
  [new RegExp(`^(?<part>${N}) for (?<whole>${N}) \\((?<rate>${N})\\)$`), '{{part}} for {{whole}} ({{rate}})'],
  [new RegExp(`^(?<part>${N}) of (?<whole>${N}) \\(too few for a rate\\)$`), '{{part}} of {{whole}} (too few for a rate)'],
  [new RegExp(`^(?<part>${N}) for (?<whole>${N}) \\(too few for a rate\\)$`), '{{part}} for {{whole}} (too few for a rate)'],
  [new RegExp(`^(?<part>${N}) of (?<whole>${N})$`), '{{part}} of {{whole}}'],
  [new RegExp(`^(?<part>${N}) for (?<whole>${N})$`), '{{part}} for {{whole}}'],
  [new RegExp(`^(?<median>.+) \\(90th percentile (?<high>.+), (?<count>${N}) measured\\)$`), '{{median}} (90th percentile {{high}}, {{count}} measured)'],
];

/** A value in words, with its counts and interval: the API's own text, in the reader's language. An estimate says so. */
export function insightText(t: Translate, value: InsightValue | null | undefined): string {
  if (!value) return t('Unavailable');
  if (value.unavailable) return t('Unavailable: {{reason}}', { reason: insightSentence(t, value.unavailableReason ?? '') });
  const text = localizeNumbers(translated(t, value.text, VALUE_PATTERNS) ?? value.text);
  return value.estimated ? t('{{value}} (estimate)', { value: text }) : text;
}

/** The short form for a tile or a label beside a mark: "82%", "2.40", "3 of 4", "12 min 3 s", or null when there is no number. */
export function insightShort(t: Translate, value: InsightValue | null | undefined): string | null {
  if (!value || value.unavailable) return null;
  if (value.withheld) return t(value.unit === 'Rate' ? '{{part}} of {{whole}}' : '{{part}} for {{whole}}', { part: fixed(value.numerator ?? 0, 0), whole: fixed(value.denominator ?? 0, 0) });
  // The number in the API's own text: its rounding, not another one.
  const inside = /\(([\d.,]+%?)[,)]/.exec(value.text)?.[1];
  return localizeNumbers(inside ?? value.text.replace(/ \(.*$/, ''));
}

/** What a comparison came to. Only better and worse say that something changed. */
export const INSIGHT_VERDICT_TEXT: Record<InsightVerdict, string> = {
  Better: 'Better', Worse: 'Worse', NoMeasurableChange: 'No measurable change yet', NotEnoughData: 'Too little to compare', NotCompared: 'For comparison only', Unavailable: 'Nothing to compare with',
};
export const INSIGHT_VERDICT_HELP_TEXT: Record<InsightVerdict, string> = {
  Better: 'The two intervals do not overlap, so this is a real difference.',
  Worse: 'The two intervals do not overlap, so this is a real difference.',
  NoMeasurableChange: 'The two intervals overlap. The difference may be chance.',
  NotEnoughData: 'One side has too few cases for a rate.',
  NotCompared: 'This number is neither better nor worse when it goes up or down, or it has no interval.',
  Unavailable: 'One side has no number.',
};

// Names of rows and parts

/** What an act of a person answered (AttentionItemKindEnum). */
export const ATTENTION_KIND_TEXT: Record<string, string> = {
  Proposal: 'Proposals', CliPermission: 'Command permissions', MissionReview: 'Mission reviews', Deployment: 'Deployments', ModelAlert: 'Model alerts', Mission: 'Missions', Voyage: 'Voyages',
  Conversation: 'Conversations', MergeEntry: 'Merges', Employee: 'Employees', Freeze: 'Freezes', Lineage: 'Lineages', ReleaseApproval: 'Release approvals', Propagation: 'Dependent updates',
  StandingOrder: 'Standing Orders', Escalation: 'Escalations', Dispute: 'Disputes', Finding: 'Findings', OrgAlert: 'Organization alerts',
};
export const WAKE_OUTCOME_LABEL: Record<string, string> = {
  Quiet: 'Nothing found', Acted: 'Acted', Attention: 'Needs a person', Escalated: 'Passed up', Failed: 'Failed', Skipped: 'Skipped', Unreported: 'Not reported',
};
export const TIER_END_LABEL: Record<string, string> = { FirstPass: 'Passed the first time', Reworked: 'Passed after rework', TieredUp: 'Moved up a tier', Failed: 'Failed' };
export const WAIT_GATE_LABEL: Record<string, string> = {
  CaptainSlot: 'A free captain', EndpointSlot: 'A free endpoint', RuntimeSlot: 'A free seat of the runtime', GlobalSlot: 'A free seat on the server', VesselVoyageSlot: 'A free voyage on the vessel', VoyageMissionSlot: 'A free mission in the voyage',
  Placement: 'A computer to run on', BranchLock: 'The branch', Dependency: 'Earlier work', Parent: 'Its parent', IntegrationBarrier: 'Slices to be joined', BroadScope: 'A wide change', LaunchBackoff: 'A pause after a failed start', Other: 'Other',
};
export const RELEASE_END_LABEL: Record<string, string> = { Completed: 'Live', Failed: 'Failed', Cancelled: 'Cancelled' };
export const WINDOW_LABEL: Record<string, string> = { FiveHours: '5-hour window', Week: 'Weekly window' };
const DISPOSITION_LABEL: Record<string, string> = { ...FINDING_DISPOSITION_TEXT, Open: 'No answer yet' };
const LEVEL_LABEL: Record<string, string> = { Manager: 'A manager', Executive: 'The root executive', Person: 'A person' };
const DIRECTION_LABEL: Record<string, string> = { Inbound: 'From other teams', Outbound: 'To other teams' };
const REVIEWER_LABEL: Record<string, string> = { FirstPass: 'Passed the first time', Rework: 'Needed rework' };

const PART_NAMES: Record<string, Record<string, string>> = {
  attentionActs: ATTENTION_KIND_TEXT, findingsReceived: DISPOSITION_LABEL, escalations: LEVEL_LABEL, guardTrips: GUARD_TEXT, wakes: WAKE_OUTCOME_LABEL, remoteTasks: AGENT_TASK_STATE_TEXT,
  lowerTierSlices: TIER_END_LABEL, capacityWait: WAIT_GATE_LABEL, firstPassRate: REVIEWER_LABEL, remoteLatency: DIRECTION_LABEL,
};

/** The name of one part of a measure, such as a kind of item or an outcome. */
export function insightPart(t: Translate, measure: string, part: string): string {
  const [direction, state] = part.split(':');
  if (state && DIRECTION_LABEL[direction]) return t('{{direction}}: {{state}}', { direction: t(DIRECTION_LABEL[direction]), state: t(AGENT_TASK_STATE_TEXT[state as keyof typeof AGENT_TASK_STATE_TEXT] ?? state) });
  return t(PART_NAMES[measure]?.[part] ?? part);
}

/** Parts in the order they are stacked and listed, whatever the size of each, so a part keeps its color. */
export const PART_ORDER: Record<string, readonly string[]> = {
  findingsReceived: ['Fixed', 'Rejected', 'Deferred', 'Duplicate', 'Open'],
  wakes: ['Acted', 'Attention', 'Escalated', 'Quiet', 'Failed', 'Skipped', 'Unreported'],
  escalations: ['Manager', 'Executive', 'Person'],
  lowerTierSlices: ['FirstPass', 'Reworked', 'TieredUp', 'Failed'],
  remoteTasks: ['Completed', 'Working', 'Submitted', 'InputRequired', 'AuthRequired', 'Failed', 'Rejected', 'Canceled'],
};

/** Work with no executive is a line of its own: the server names it, and these are its names as catalog keys. */
const ROW_NAME_KEYS = new Set(['Direct', 'Before attribution']);
export const DIRECT_HELP = 'Work that a person sent with no executive involved.';

/** The name of a row: an employee, a captain, a part of a measure, or a day. */
export function insightRowName(t: Translate, table: Pick<InsightTable, 'id' | 'columns'>, row: InsightRow): string {
  if (row.name) return ROW_NAME_KEYS.has(row.name) ? t(row.name) : row.name;
  if (table.id === 'by_duty' && isDuty(row.key)) return dutyName(row.key, t);
  return insightPart(t, table.columns[0] ?? '', row.key);
}

/** The page of what a row is about, or null when it has none. */
export function insightRowHref(tableId: string, key: string): string | null {
  const id = encodeURIComponent(key);
  if (tableId === 'by_peer') return `/peers/${id}`;
  if (key.startsWith('emp_')) return `/employees/${id}`;
  if (key.startsWith('cpt_')) return `/captains/${id}`;
  if (key.startsWith('rlg_')) return `/captains/logins/${id}`;
  if (key.startsWith('vsl_')) return `/vessels/${id}`;
  if (key.startsWith('lin_')) return `/lineages/${id}`;
  return tableId === 'releases' ? `/releases/${id}` : null;
}

/** The employee and the revision number of a row of the retunes table, whose name ends in "r4". */
export function retuneOf(row: InsightRow): { employeeId: string; number: number; name: string } | null {
  const match = /^(.*) r(\d+)$/.exec(row.name ?? '');
  return match && row.group ? { employeeId: row.group, number: Number(match[2]), name: match[1] } : null;
}

export function comparisonOf(report: InsightsReport | null | undefined, id: string): InsightComparison | undefined {
  return report?.comparisons.find((item) => item.key === id);
}
