import { Pressable, StyleSheet, View } from 'react-native';
import type { MissionFlow } from 'armada-ai-client/types/models';
import type { FlowEdgeKind, FlowOutcome, FlowTone } from '@dashboard/lib/missionFlow';
import type { FlowWords } from '@dashboard/lib/missionFlowWords';
import { AppText, Icon, type IconName } from '../../../../components/ui';
import { useTheme } from '../../../../theme/ThemeContext';
import type { Palette } from '../../../../theme/palette';
import { MIN_TOUCH, radius, spacing } from '../../../../theme/typography';
import { handoverText, isLoop, opensSheet, type FlowItem } from './flowItems';

/** A color and an icon per tone, so that a status is never told by color alone: the words are always shown too. */
export const TONE_LOOK: Record<FlowTone, { color: keyof Palette; icon: IconName }> = {
  done: { color: 'success', icon: 'checkmark-circle' },
  running: { color: 'info', icon: 'play-circle' },
  waiting: { color: 'warning', icon: 'time-outline' },
  pending: { color: 'textMuted', icon: 'ellipsis-horizontal-circle-outline' },
  returned: { color: 'warning', icon: 'return-up-back' },
  failed: { color: 'danger', icon: 'close-circle' },
  cancelled: { color: 'textMuted', icon: 'remove-circle-outline' },
  neutral: { color: 'textMuted', icon: 'ellipse-outline' },
};

/** The icon of a handover, by why it exists. */
export const EDGE_ICON: Record<FlowEdgeKind, IconName> = {
  forward: 'arrow-down',
  rework: 'return-down-back',
  retry: 'refresh',
  tierUp: 'trending-up',
  rescue: 'medkit-outline',
  link: 'link-outline',
};

/** One pixel per lane is no indent: each lane moves a card in this far on a phone. */
export const INDENT_STEP = 16;

/** The line above a card: what was handed into it, marked when the work came back or ran again. */
export function FlowHandover({ item, flow, words, indent }: { item: FlowItem; flow: MissionFlow; words: FlowWords; indent: boolean }) {
  const text = handoverText(item, flow, words);
  if (!item.incoming || !text) return null;
  const loop = isLoop(item.incoming.kind);
  const color = loop ? 'warning' : 'textMuted';
  return (
    <View style={[styles.handover, { marginLeft: (indent ? item.indent * INDENT_STEP : 0) + spacing.md }]} testID={`flow-handover-${item.node.id}`}>
      <Icon name={EDGE_ICON[item.incoming.kind]} size={16} color={color} />
      <AppText variant="caption" color={color} style={[styles.flex, loop ? styles.strong : null]}>{text}</AppText>
    </View>
  );
}

export interface FlowStepCardProps {
  item: FlowItem;
  flow: MissionFlow;
  outcome: FlowOutcome;
  words: FlowWords;
  /** The stage whose mission screen this is. */
  viewed: boolean;
  /** Moved in by its lane (the phone list); the tablet grid keeps every card in its cell. */
  indent: boolean;
  onPress: (item: FlowItem) => void;
}

/** One step of the flow: who did it, its status in words and with an icon, and what it took. */
export function FlowStepCard({ item, flow, outcome, words, viewed, indent, onPress }: FlowStepCardProps) {
  const { colors } = useTheme();
  const { t } = words;
  const { node } = item;
  const look = TONE_LOOK[node.tone];
  const tone = colors[look.color];
  const sheet = opensSheet(node);
  const kicker = node.kind === 'request' ? t('Request') : node.kind === 'result' ? t('Result')
    : node.kind === 'parent' ? t('Parent mission') : node.kind === 'link' || node.kind === 'more' ? t((node.link?.kind ?? node.moreKind) === 'Slice' ? 'Other slice' : 'Child mission')
      : t('Step {{number}}', { number: item.step });

  const stage = node.stage;
  const run = node.run;
  const duty = stage ? words.dutyOf(stage) : null;
  const name = words.title(node, flow);
  const attempt = words.attempts(node);
  const captain = run ? [run.captainName ?? run.captainId, run.model].filter(Boolean).join(', ') : '';
  const started = !!run && (!!run.startedUtc || node.tone === 'done' || node.tone === 'failed' || node.tone === 'returned');
  const price = run ? words.cost(run.usage) : null;
  // Each line as it is shown; the card is read as these lines, so a screen reader hears what is seen.
  const head = `${kicker}${duty && duty !== name ? ` \u00b7 ${duty}` : ''}`;
  const here = viewed ? t('This stage') : null;
  const title = node.kind === 'request' ? words.asker(flow.request) : node.kind === 'result' ? t(node.status) : name;
  const brief = node.kind === 'request' ? flow.request.brief : null;
  const status = node.kind === 'request' || node.kind === 'result' ? null : t(node.status);
  const round = status && node.round ? t('Rework {{round}}', { round: node.round }) : null;
  const result = node.kind === 'result' ? outcomeLine(outcome, words) : null;
  const who = captain || attempt ? [captain, attempt].filter(Boolean).join(' \u00b7 ') : null;
  const took = started && stage && run ? `${t('Time')}: ${words.duration(words.runTime(stage, run))} \u00b7 ${t('Tokens')}: ${words.tokens(run.usage)}${price ? `, ${price}` : ''}` : null;
  const label = [head, here, title, brief, status, round, result, who, took].filter(Boolean).join('. ');

  return (
    <Pressable
      testID={`flow-card-${node.id}`}
      accessibilityRole={sheet ? 'button' : 'link'}
      accessibilityLabel={label}
      accessibilityHint={sheet ? t('Opens the inputs, output, telemetry and result of this step.') : t('Opens the flow of that mission.')}
      accessibilityState={viewed ? { selected: true } : undefined}
      onPress={() => onPress(item)}
      style={({ pressed }) => [
        styles.card,
        {
          backgroundColor: colors.surface,
          borderColor: viewed ? colors.primary : colors.border,
          borderWidth: viewed ? 2 : StyleSheet.hairlineWidth,
          borderStyle: node.tone === 'pending' ? 'dashed' : 'solid',
          borderLeftWidth: 4,
          borderLeftColor: tone,
          marginLeft: indent ? item.indent * INDENT_STEP : 0,
          opacity: pressed ? 0.75 : 1,
        },
      ]}
    >
      <View style={styles.row}>
        <AppText variant="caption" muted style={styles.flex} numberOfLines={1}>{head}</AppText>
        {here ? <AppText variant="caption" color="primary" style={styles.strong}>{here}</AppText> : null}
        <Icon name={sheet ? 'chevron-forward' : 'open-outline'} size={16} color="textMuted" />
      </View>
      {node.kind === 'result' ? (
        <View style={styles.row}>
          <Icon name={look.icon} size={18} color={look.color} />
          <AppText variant="label" style={[styles.strong, { color: tone }]} numberOfLines={2}>{title}</AppText>
        </View>
      ) : <AppText variant="label" numberOfLines={2}>{title}</AppText>}
      {brief ? <AppText variant="caption" muted numberOfLines={2}>{brief}</AppText> : null}
      {status ? (
        <View style={styles.row}>
          <Icon name={look.icon} size={16} color={look.color} />
          <AppText variant="caption" style={[styles.strong, { color: tone }]}>{status}</AppText>
          {round ? <AppText variant="caption" color="warning" style={styles.chip}>{round}</AppText> : null}
        </View>
      ) : null}
      {result ? <AppText variant="caption" muted numberOfLines={2}>{result}</AppText> : null}
      {who ? <AppText variant="caption" muted numberOfLines={1}>{who}</AppText> : null}
      {took ? <AppText variant="caption" muted>{took}</AppText> : null}
    </Pressable>
  );
}

/** What the result card says under its status: the reason, the commit or the pull request. */
function outcomeLine(outcome: FlowOutcome, words: FlowWords): string | null {
  const parts: string[] = [];
  if (outcome.reason) parts.push(outcome.reason === outcome.stage?.failureReason ? outcome.reason.split('\n', 1)[0] : words.t(outcome.reason));
  if (outcome.commit) parts.push(`${words.t('Commit')} ${outcome.commit.slice(0, 7)}`);
  if (outcome.prUrl) parts.push(`${words.t('Pull request')} ${outcome.prUrl.split('/').pop()}`);
  return parts.length > 0 ? parts.join(' \u00b7 ') : null;
}

const styles = StyleSheet.create({
  card: { minHeight: MIN_TOUCH, borderRadius: radius.md, paddingHorizontal: spacing.md, paddingVertical: spacing.sm, gap: 2 },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  flex: { flex: 1 },
  strong: { fontWeight: '600' },
  chip: { fontWeight: '600', marginLeft: spacing.xs },
  handover: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, paddingVertical: spacing.xs },
});
