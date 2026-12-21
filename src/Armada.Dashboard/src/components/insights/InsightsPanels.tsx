import type { InsightsQuery, InsightTable, InsightValue } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import type { Translate } from '../../lib/deploymentApprovalLabel';
import { insightPart, insightRowHref, insightRowName, insightSentence, insightTable, insightText, NOTHING_TIMED, RELEASE_END_LABEL, WINDOW_LABEL, type InsightsTab } from '../../lib/insights';
import { useInsights, type InsightWords } from '../../lib/useInsights';
import AttentionHeatmap from './AttentionHeatmap';
import BarRows from './BarRows';
import ChartCard, { Definitions } from './ChartCard';
import DotWhiskers from './DotWhiskers';
import InsightTiles from './InsightTiles';
import KeyExpiry from './KeyExpiry';
import OrganizationHealth from './OrganizationHealth';
import StackedColumns from './StackedColumns';
import TableCard from './TableCard';
import TrendPanels, { type TrendPanel } from './TrendPanels';

export interface InsightsPanelProps {
  query: InsightsQuery & { range: string };
  words: InsightWords;
  turn: number;
  /** The name of an employee, a login or a manager by id. */
  nameOf: (id: string) => string | null;
}

/** Rows that a chart draws. The table view has the rest. */
const DRAWN = 20;
const counted = (measure: string) => (table: InsightTable) => table.rows.some((row) => (row.values[measure]?.numerator ?? 0) > 0 || row.values[measure]?.unavailable);

function Tiles({ read, ids, words }: { read: ReturnType<typeof useInsights>; ids: readonly string[]; words: InsightWords }) {
  if (!read.report) return null;
  return <><InsightTiles report={read.report} ids={ids} words={words} /><Definitions words={words} ids={ids} /></>;
}

function usePanels(words: InsightWords) {
  return (...measures: [string, TrendPanel['form']][]): TrendPanel[] => measures.map(([measure, form]) => ({ measure, form, label: words.name(measure) }));
}

function AttentionPanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const panels = usePanels(words);
  const zoned = { ...query, viewerTimeZone: Intl.DateTimeFormat().resolvedOptions().timeZone };
  const read = useInsights('Attention', zoned, turn);
  const escalations = useInsights('Escalations', query, turn);
  const trend = insightTable(read.report, 'trend');
  return (
    <>
      <Tiles read={read} ids={['attentionActs', 'attentionPerChange', 'attentionBacklog', 'attentionWait', 'attentionHandling', 'autonomyRate', 'harnessApprovals']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="attentionPerChange" read={read} query={zoned} words={words} rowLabel={t('Date')} hidden={['attentionWait']}>{(table, label) => <TrendPanels table={table} label={label} panels={panels(['attentionPerChange', 'line'], ['changesShipped', 'columns'])} />}</ChartCard>
        <ChartCard chart="attentionByKind" read={read} query={zoned} words={words} rowLabel={t('Kind')} also={['attentionWait']} drawable={counted('attentionActs')}>
          {(table, label) => <><StackedColumns table={table} measure="attentionActs" label={label} />{trend && <TrendPanels table={trend} label={words.name('attentionWait')} panels={panels(['attentionWait', 'line'])} panelHeight={60} />}</>}
        </ChartCard>
        <ChartCard chart="attentionHeatmap" read={read} query={zoned} words={words} rowLabel={t('Hour')} drawable={counted('attentionActs')}>{(table, label) => <AttentionHeatmap table={table} label={label} />}</ChartCard>
        <ChartCard chart="escalationFunnel" read={escalations} query={query} words={words} rowLabel={t('Settled by')}>
          {(table, label) => <BarRows label={label} rows={table.rows.map((row) => ({ key: row.key, label: insightRowName(t, table, row), value: row.values.escalations, detail: timed(t, words.name('escalationAnswerTime'), row.values.escalationAnswerTime) }))} />}
        </ChartCard>
        <TableCard read={read} query={zoned} table="by_kind" words={words} title={t('Attention by kind')} rowLabel={t('Kind')} />
        <TableCard read={read} query={zoned} table="by_executive" words={words} title={t('Attention by organization')} rowLabel={t('Organization')} />
        <TableCard read={read} query={zoned} table="by_employee" words={words} title={t('Who needed people')} rowLabel={t('Employee')} nameOf={nameOf} />
        <TableCard read={escalations} query={query} table="by_employee" words={words} title={t('Who escalated')} rowLabel={t('Employee')} nameOf={nameOf} />
      </div>
    </>
  );
}

function OrganizationPanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const panels = usePanels(words);
  const read = useInsights('Organization', query, turn);
  return (
    <>
      <Tiles read={read} ids={['changesLanded', 'missionsFinished', 'firstPassRate', 'failureRate', 'autonomyRate', 'objectiveLeadTime', 'coordinationShare', 'employees']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="organizationHealth" read={read} query={query} words={words} rowLabel={t('Employee')} nameOf={nameOf}>{(table, label) => <OrganizationHealth table={table} label={label} />}</ChartCard>
        <ChartCard chart="organizationWork" read={read} query={query} words={words} rowLabel={t('Date')}>{(table, label) => <TrendPanels table={table} label={label} panels={panels(['changesLanded', 'columns'], ['firstPassRate', 'line'], ['failureRate', 'line'])} />}</ChartCard>
        <TableCard read={read} query={query} table="by_executive" words={words} title={t('Organizations')} rowLabel={t('Organization')} hidden={['tokens', 'coordinationShare']} />
        <TableCard read={read} query={query} table="by_subtree" words={words} title={t('Teams')} rowLabel={t('Manager')} nameOf={nameOf} />
        <TableCard read={read} query={query} table="retunes" words={words} title={t('Retunes')} rowLabel={t('Revision')} nameOf={nameOf} />
      </div>
    </>
  );
}

function PeoplePanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const panels = usePanels(words);
  const read = useInsights('People', query, turn);
  return (
    <>
      <Tiles read={read} ids={['employees', 'missionsFinished', 'firstPassRate', 'reworkRounds', 'reworkLimitRate']} words={words} />
      <div className="insight-grid">
        <ChartCard
          chart="firstPassByEmployee" read={read} query={query} words={words} rowLabel={t('Employee')} nameOf={nameOf} drawable={counted('firstPassRate')}
          hidden={['failureRate', 'findingsReceived', 'findingsRaised', 'reviewerPrecision', 'wakes', 'wakeYield', 'escalations', 'attentionActs', 'guardTrips', 'seatTime', 'tokens', 'cost']}
        >
          {(table, label) => {
            const reviewed = table.rows.filter((row) => (row.values.firstPassRate?.denominator ?? 0) > 0);
            return (
              <>
                <DotWhiskers label={label} overall={read.report?.values.firstPassRate} rows={reviewed.slice(0, DRAWN).map((row) => ({ key: row.key, label: insightRowName(t, table, row), to: insightRowHref(table.id, row.key), value: row.values.firstPassRate }))} />
                {reviewed.length > DRAWN && <p className="text-dim insight-note">{t('The first {{count}} are drawn. The table has everybody.', { count: DRAWN })}</p>}
              </>
            );
          }}
        </ChartCard>
        <ChartCard chart="firstPassTrend" read={read} query={query} words={words} rowLabel={t('Date')}>{(table, label) => <TrendPanels table={table} label={label} panels={panels(['firstPassRate', 'line'], ['reworkRounds', 'line'], ['missionsFinished', 'columns'])} />}</ChartCard>
        <TableCard read={read} query={query} table="by_employee" words={words} title={t('Scorecards')} rowLabel={t('Employee')} nameOf={nameOf} hidden={['findingsReceived', 'findingsRaised', 'reviewerPrecision', 'wakes', 'wakeYield', 'guardTrips', 'seatTime', 'tokens', 'cost']} />
        <TableCard read={read} query={query} table="by_revision" words={words} title={t('By revision')} rowLabel={t('Revision')} />
        <TableCard read={read} query={query} table="by_duty" words={words} title={t('By duty')} rowLabel={t('Duty')} />
        <TableCard read={read} query={query} table="by_captain" words={words} title={t('By captain')} rowLabel={t('Captain')} />
      </div>
    </>
  );
}

function FeedbackPanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const read = useInsights('Feedback', query, turn);
  return (
    <>
      <Tiles read={read} ids={['findingsRaised', 'reviewerPrecision', 'reviewerCatchRate', 'disputeRate', 'dispositionTime', 'reworkRounds']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="dispositions" read={read} query={query} words={words} rowLabel={t('Answer')} drawable={counted('findingsReceived')}>{(table, label) => <StackedColumns table={table} measure="findingsReceived" label={label} />}</ChartCard>
        <ChartCard chart="reviewers" read={read} query={query} words={words} rowLabel={t('Reviewer')} nameOf={nameOf} drawable={counted('findingsRaised')}>
          {(table, label) => <DotWhiskers label={label} overall={read.report?.values.reviewerPrecision} rows={table.rows.filter((row) => (row.values.findingsRaised?.value ?? 0) > 0).slice(0, DRAWN).map((row) => ({ key: row.key, label: insightRowName(t, table, row), to: insightRowHref(table.id, row.key), value: row.values.reviewerPrecision }))} />}
        </ChartCard>
        <TableCard read={read} query={query} table="by_author" words={words} title={t('Whose work the findings are about')} rowLabel={t('Employee')} nameOf={nameOf} />
      </div>
    </>
  );
}

function GuardsPanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const panels = usePanels(words);
  const read = useInsights('Guards', query, turn);
  return (
    <>
      <Tiles read={read} ids={['guardTrips', 'lineagesFrozen', 'falseTripRate']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="guardTrips" read={read} query={query} words={words} rowLabel={t('Guard')}>{(table, label) => <BarRows label={label} rows={table.rows.map((row) => ({ key: row.key, label: insightPart(t, 'guardTrips', row.key), to: '/server?tab=security&part=guards&view=limits', value: row.values.guardTrips }))} />}</ChartCard>
        <ChartCard chart="guardTrend" read={read} query={query} words={words} rowLabel={t('Date')}>{(table, label) => <TrendPanels table={table} label={label} panels={panels(['guardTrips', 'columns'], ['lineagesFrozen', 'columns'])} />}</ChartCard>
        <TableCard read={read} query={query} table="by_employee" words={words} title={t('Who tripped them')} rowLabel={t('Employee')} nameOf={nameOf} />
      </div>
    </>
  );
}

function WakesPanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const panels = usePanels(words);
  const read = useInsights('Wakes', query, turn);
  const trend = insightTable(read.report, 'trend');
  return (
    <>
      <Tiles read={read} ids={['wakes', 'wakeYield', 'wakeLag']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="wakeOutcomes" read={read} query={query} words={words} rowLabel={t('Outcome')} also={['wakeLag', 'wakeYield']} wide drawable={counted('wakes')}>
          {(table, label) => <><StackedColumns table={table} measure="wakes" label={label} />{trend && <TrendPanels table={trend} label={words.name('wakeLag')} panels={panels(['wakeLag', 'line'], ['wakeYield', 'line'])} panelHeight={60} />}</>}
        </ChartCard>
        <TableCard read={read} query={query} table="by_employee" words={words} title={t('Wakes by employee')} rowLabel={t('Employee')} nameOf={nameOf} />
      </div>
    </>
  );
}

function A2aPanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const read = useInsights('A2a', query, turn);
  return (
    <>
      <Tiles read={read} ids={['remoteTasks', 'remoteLatency', 'consults', 'messages', 'remoteAuthFailures']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="remoteTasks" read={read} query={query} words={words} rowLabel={t('State')}>{(table, label) => <BarRows label={label} rows={table.rows.map((row) => ({ key: row.key, label: insightPart(t, 'remoteTasks', row.key), value: row.values.remoteTasks }))} />}</ChartCard>
        <TableCard read={read} query={query} table="by_direction" words={words} title={t('Time to an answer')} rowLabel={t('Direction')} />
        <TableCard read={read} query={query} table="by_peer" words={words} title={t('Tasks by peer')} rowLabel={t('Peer')} />
        <TableCard read={read} query={query} table="by_employee" words={words} title={t('By employee')} rowLabel={t('Employee')} nameOf={nameOf} />
      </div>
    </>
  );
}

function PublishingPanel({ query, words, turn }: InsightsPanelProps) {
  const { t } = useLocale();
  const read = useInsights('Publishing', query, turn);
  return (
    <>
      <Tiles read={read} ids={['releaseSuccess', 'releaseDuration', 'releaseDelay', 'dependentsUpdated']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="releaseLeadTime" read={read} query={query} words={words} rowLabel={t('Release')}>
          {(table, label) => (
            <BarRows
              label={label}
              rows={table.rows.slice(0, DRAWN).map((row) => ({ key: row.key, label: `${row.name ?? row.key} (${t(RELEASE_END_LABEL[row.group ?? ''] ?? row.group ?? '')})`, to: insightRowHref(table.id, row.key), value: row.values.releaseDuration, detail: timed(t, words.name('releaseDelay'), row.values.releaseDelay) }))}
            />
          )}
        </ChartCard>
        <KeyExpiry turn={turn} />
        <TableCard read={read} query={query} table="by_vessel" words={words} title={t('By vessel')} rowLabel={t('Vessel')} />
      </div>
    </>
  );
}

/** A time under a bar. A bar with nothing to time has no line. */
function timed(t: Translate, name: string, value: InsightValue | undefined): string | undefined {
  return value?.unavailable && value.unavailableReason === NOTHING_TIMED ? undefined : `${name}: ${insightText(t, value)}`;
}

/** The logins with no reading, once for each reason. */
function unread(table: InsightTable, t: Translate): string[] {
  const names = new Map<string, Set<string>>();
  for (const row of table.rows) {
    const value = row.values.allowanceUsed;
    if (value?.unavailable) names.set(value.unavailableReason ?? '', (names.get(value.unavailableReason ?? '') ?? new Set()).add(row.name ?? row.key));
  }
  return [...names].map(([reason, logins]) => `${[...logins].join(', ')}: ${insightSentence(t, reason)}`);
}

function CapacityPanel({ query, words, turn, nameOf }: InsightsPanelProps) {
  const { t } = useLocale();
  const panels = usePanels(words);
  const read = useInsights('Capacity', query, turn);
  const windows = insightTable(read.report, 'allowance');
  return (
    <>
      <Tiles read={read} ids={['tokens', 'seatTime', 'capacityWait', 'fitRate', 'tierRegret']} words={words} />
      <div className="insight-grid">
        <ChartCard chart="usageWindows" read={read} query={query} words={words} rowLabel={t('Login')}>
          {(table, label) => (
            <BarRows
              label={label} full={1}
              rows={table.rows.filter((row) => !row.values.allowanceUsed?.unavailable).map((row) => ({
                key: `${row.key}-${row.group}`, label: `${insightRowName(t, table, row)}, ${t(WINDOW_LABEL[row.group ?? ''] ?? row.group ?? '')}`, to: insightRowHref(table.id, row.key), value: row.values.allowanceUsed,
                detail: <>{words.name('windowResetsIn')}: {insightText(t, row.values.windowResetsIn)}. {row.values.windowRunsOutIn?.unavailable ? insightSentence(t, row.values.windowRunsOutIn.unavailableReason ?? '') : <>{words.name('windowRunsOutIn')}: {insightText(t, row.values.windowRunsOutIn)}</>}</>,
              }))}
              missing={unread(table, t)}
            />
          )}
        </ChartCard>
        <ChartCard chart="capacityGates" read={read} query={query} words={words} rowLabel={t('Held by')} drawable={counted('capacityWait')}>{(table, label) => <BarRows label={label} rows={table.rows.map((row) => ({ key: row.key, label: insightPart(t, 'capacityWait', row.key), value: row.values.capacityWait }))} />}</ChartCard>
        <ChartCard chart="organizationTokens" read={read} query={query} words={words} rowLabel={t('Organization')} drawable={counted('tokens')}>{(table, label) => <StackedColumns table={table} measure="tokens" label={label} />}</ChartCard>
        <ChartCard chart="capacityTrend" read={read} query={query} words={words} rowLabel={t('Date')}>{(table, label) => <TrendPanels table={table} label={label} panels={panels(['seatTime', 'columns'], ['capacityWait', 'columns'])} />}</ChartCard>
        <ChartCard chart="tierRegret" read={read} query={query} words={words} rowLabel={t('How they ended')} also={['tierRegret']}>
          {(table, label) => <StackedColumns table={table} measure="lowerTierSlices" label={label} columnName={(tier) => t(tier)} />}
        </ChartCard>
        <TableCard read={read} query={query} table="allowance_share" words={words} title={t('Who used each login')} rowLabel={t('Organization')} nameOf={(id) => windows?.rows.find((row) => row.key === id)?.name ?? null} narrow />
        <TableCard read={read} query={query} table="by_subtree" words={words} title={t('By team')} rowLabel={t('Manager')} nameOf={nameOf} />
        <TableCard read={read} query={query} table="by_captain" words={words} title={t('By captain')} rowLabel={t('Captain')} />
      </div>
    </>
  );
}

export const INSIGHT_PANELS: Record<Exclude<InsightsTab, 'overview'>, (props: InsightsPanelProps) => React.ReactNode> = {
  attention: AttentionPanel, organization: OrganizationPanel, people: PeoplePanel, feedback: FeedbackPanel, guards: GuardsPanel, wakes: WakesPanel, a2a: A2aPanel, publishing: PublishingPanel, capacity: CapacityPanel,
};
