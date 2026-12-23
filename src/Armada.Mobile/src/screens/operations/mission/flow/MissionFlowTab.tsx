import { useMemo, useState } from 'react';
import { RefreshControl, ScrollView, StyleSheet, View } from 'react-native';
import { getMissionFlow } from 'armada-ai-client';
import type { Mission, MissionFlow } from 'armada-ai-client/types/models';
import { buildFlowGraph, flowOfMission, flowStats, flowTimeline, viewedNodeId, type FlowStats } from '@dashboard/lib/missionFlow';
import { flowWords, type FlowWords } from '@dashboard/lib/missionFlowWords';
import { formatTokens } from '@dashboard/lib/tokenUsage';
import { formatUsd } from '@dashboard/lib/usageCost';
import { AppText, Banner, Button, LoadingState, usePaneWidth } from '../../../../components/ui';
import { useInterval } from '../../../../data/useInterval';
import { useLiveRefresh } from '../../../../data/useLiveRefresh';
import { useQuery } from '../../../../data/useQuery';
import { useLocale } from '../../../../i18n/LocaleContext';
import { useLayout } from '../../../../navigation/useLayout';
import { useTheme } from '../../../../theme/ThemeContext';
import { radius, spacing } from '../../../../theme/typography';
import { FlowHandover, FlowStepCard } from './FlowStepCard';
import { FlowStepSheet } from './FlowStepSheet';
import { flowItems, flowSideColumn, opensSheet, splitFlowItems, type FlowItem } from './flowItems';

/** How often the times of a journey that goes on move forward. */
export const FLOW_TICK_MS = 5000;

/** The numbers of the whole journey in one compact strip. */
function FlowNumbers({ stats, words }: { stats: FlowStats; words: FlowWords }) {
  const { colors } = useTheme();
  const { t, unknown } = words;
  const tokens = (value: number | null) => (value === null ? unknown : `${stats.tokensEstimated ? '~' : ''}${formatTokens(value)}`);
  const items = [
    { key: 'elapsed', label: t('Elapsed'), value: words.duration(stats.elapsedMs) },
    { key: 'working', label: t('Working'), value: words.duration(stats.workingMs) },
    { key: 'tokensIn', label: t('Tokens in'), value: tokens(stats.inputTokens) },
    { key: 'tokensOut', label: t('Tokens out'), value: tokens(stats.outputTokens) },
    { key: 'cost', label: t('Cost'), value: formatUsd(stats.cost) ?? unknown },
    { key: 'rework', label: t('Rework rounds'), value: String(stats.reworkRounds) },
  ];
  return (
    <View style={styles.numbers} testID="flow-numbers">
      {items.map((item) => (
        <View key={item.key} accessible accessibilityLabel={`${item.label}: ${item.value}`} style={[styles.number, { backgroundColor: colors.surface, borderColor: colors.border }]} testID={`flow-number-${item.key}`}>
          <AppText variant="caption" muted numberOfLines={1}>{item.label}</AppText>
          <AppText variant="label">{item.value}</AppText>
        </View>
      ))}
    </View>
  );
}

export interface MissionFlowTabProps {
  mission: Mission;
  /** Opens a mission screen at a tab ('/missions/{id}?tab=flow'), or a voyage. */
  onOpen: (path: string) => void;
}

/**
 * The Flow tab of a mission: every employee the work passed through, in order, what each handed over and how it ended.
 * A phone lists the steps as cards, one under the other; a branch or a rework is moved in and its handover says so. A
 * tablet (also the mission beside its list) keeps the main chain (request, steps, result) in one column, top to bottom,
 * and puts the linked missions in a column beside it, each saying which step it hangs off. Tapping a step opens its sheet
 * (FlowStepSheet). Built on the dashboard's flow logic (lib/missionFlow, missionFlowLayout, missionFlowWords).
 */
export function MissionFlowTab({ mission, onOpen }: MissionFlowTabProps) {
  const { t, locale } = useLocale();
  const { colors } = useTheme();
  const paneWidth = usePaneWidth();
  const { isTablet } = useLayout();
  // The server's clock may differ from the phone's: times that go on are counted from the server's.
  const query = useQuery<{ flow: MissionFlow; offset: number }>(async () => {
    const read = await getMissionFlow(mission.id);
    const offset = Date.parse(read.generatedUtc) - Date.now();
    return { flow: read, offset: Number.isNaN(offset) ? 0 : offset };
  }, [mission.id, mission.status], t('The journey could not be read.'));
  useLiveRefresh(['mission.', 'voyage.'], () => { void query.reload(); });
  const read = query.data?.flow ?? null;
  const whole = read && (read.missionId === mission.id || read.stages.some((stage) => stage.missionId === mission.id)) ? read : null;
  const failed = query.error;
  // Without the journey the screen still knows this one stage.
  const flow = useMemo(() => whole ?? (failed ? flowOfMission(mission) : null), [whole, failed, mission]);
  const [clock, setClock] = useState(() => Date.now());
  const now = clock + (whole ? query.data?.offset ?? 0 : 0);
  const words = useMemo(() => flowWords(t, locale, now), [t, locale, now]);
  const graph = useMemo(() => (flow ? buildFlowGraph(flow) : null), [flow]);
  const timeline = useMemo(() => (flow ? flowTimeline(flow, now) : null), [flow, now]);
  const stats = useMemo(() => (flow && timeline ? flowStats(flow, timeline) : null), [flow, timeline]);
  useInterval(() => setClock(Date.now()), timeline?.open ? FLOW_TICK_MS : null);
  const items = useMemo(() => (graph ? flowItems(graph) : []), [graph]);
  const [selected, setSelected] = useState<string | null>(null);

  if (!flow || !graph || !stats) return <LoadingState label={t('Loading...')} />;
  const side = flowSideColumn(paneWidth, isTablet);
  const viewedId = viewedNodeId(graph, mission.id);
  const node = graph.nodes.find((candidate) => candidate.id === selected) ?? null;
  const press = (item: FlowItem) => {
    if (opensSheet(item.node)) { setSelected(item.node.id); return; }
    if (item.node.link) onOpen(`/missions/${encodeURIComponent(item.node.link.missionId)}?tab=flow`);
    else if (flow.voyageId) onOpen(`/voyages/${encodeURIComponent(flow.voyageId)}`);
  };
  const card = (item: FlowItem, indent: boolean) => (
    <View key={item.node.id}>
      <FlowHandover item={item} flow={flow} words={words} indent={indent} />
      <FlowStepCard item={item} flow={flow} outcome={graph.outcome} words={words} viewed={item.node.id === viewedId} indent={indent} onPress={press} />
    </View>
  );
  const { main, linked } = splitFlowItems(items);

  return (
    <View style={styles.fill} testID="mission-flow">
      <ScrollView
        contentContainerStyle={styles.scroll}
        refreshControl={<RefreshControl refreshing={query.refreshing} onRefresh={() => void query.refresh()} tintColor={colors.primary} />}
        testID="mission-flow-scroll"
      >
        <AppText muted>{t('Every employee this mission passed through, what each handed over, and how it ended.')}</AppText>
        {failed ? (
          <View style={styles.notice}>
            <Banner
              tone="warning"
              testID="mission-flow-notice"
              title={whole
                ? t('The journey could not be read again, so this may be out of date: {{message}}', { message: failed })
                : t('Only this stage is shown, because the whole journey could not be read: {{message}}', { message: failed })}
            />
            <Button label={t('Retry')} variant="secondary" onPress={() => void query.refresh()} testID="mission-flow-retry" />
          </View>
        ) : null}
        <FlowNumbers stats={stats} words={words} />
        {flow.truncated ? <AppText variant="caption" muted>{t('This journey is very long. The oldest stages are not shown.')}</AppText> : null}
        {!side || linked.length === 0 ? (
          <View style={[styles.list, side ? styles.readable : null]} testID="mission-flow-list">{items.map((item) => card(item, true))}</View>
        ) : (
          <View style={styles.columns} testID="mission-flow-columns">
            <View style={styles.mainColumn} testID="mission-flow-main">{main.map((item) => card(item, true))}</View>
            <View style={styles.sideColumn} testID="mission-flow-linked">
              <AppText variant="subheading" muted accessibilityRole="header" style={styles.sideTitle}>{t('Linked missions')}</AppText>
              {linked.map((item) => card(item, false))}
            </View>
          </View>
        )}
      </ScrollView>
      <FlowStepSheet
        flow={flow}
        graph={graph}
        stats={stats}
        node={node}
        words={words}
        now={now}
        onClose={() => setSelected(null)}
        onOpenMission={(missionId) => onOpen(`/missions/${encodeURIComponent(missionId)}`)}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  scroll: { padding: spacing.md, paddingBottom: spacing.xxl, gap: spacing.md },
  notice: { gap: spacing.sm },
  numbers: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  number: { flexGrow: 1, flexBasis: 100, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
  list: { gap: 0 },
  // Without linked missions the chain keeps a readable width on a wide pane.
  readable: { width: '100%', maxWidth: 720 },
  columns: { flexDirection: 'row', gap: spacing.lg, alignItems: 'flex-start' },
  mainColumn: { flex: 3, minWidth: 0 },
  sideColumn: { flex: 2, minWidth: 0 },
  sideTitle: { textTransform: 'uppercase', marginTop: spacing.xs },
});
