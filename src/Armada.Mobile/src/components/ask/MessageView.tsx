import { memo, useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import type { Proposal, ConversationMessage, CliPermissionRequest, ConversationQuestionSet } from 'armada-ai-client/types/models';
import { chatSourceLine } from '@dashboard/lib/chatAccount';
import { formatTurnDuration, toolCallsToEvents } from '@dashboard/lib/askFormat';
import { askTurnStatistics } from '@dashboard/lib/chatMetrics';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing, touchSlop } from '../../theme/typography';
import { CliPermissionCard } from '../cliPermissions/CliPermissionCard';
import { AppText } from '../ui/AppText';
import { Icon } from '../ui/Icon';
import { ProposalCard } from '../approvals/ProposalCard';
import { Markdown } from './Markdown';
import { QuestionCard, type QuestionCardProps } from './QuestionCard';
import { ToolChips } from './ToolChips';
import { TurnStatsPanel, TurnStatsToggle } from './TurnStats';

export interface MessageViewProps {
  message: ConversationMessage;
  proposal: Proposal | null;
  captainName?: string | null;
  /** The executive the conversation is with: it speaks, and the captain that ran the turn shows beside it. */
  speakerName?: string | null;
  onProposalDecided: (proposal: Proposal) => void;
  /** The live work card when this message hosts one. */
  workCard?: ReactNode;
  /** Milestones whose card lives on another message: jump to it. */
  onShowWork?: () => void;
  /** CliPermission cards: the latest copy of the linked request. */
  cliRequest?: CliPermissionRequest | null;
  onCliDecided?: (request: CliPermissionRequest) => void;
  /** Question messages: the latest copy of their questions. */
  questionSet?: ConversationQuestionSet | null;
  /** A link points at these questions. */
  questionsHighlighted?: boolean;
  onQuestionsChanged?: QuestionCardProps['onChanged'];
  onQuestionsEdit?: QuestionCardProps['onEdit'];
  /** The signed-in person. */
  me?: string | null;
  /** Explanation under tool calls the CLI refused for lack of permission (already localized). */
  permissionDeniedNote?: string;
  /** Who wrote a message of a person, when several people write here. */
  writer?: string | null;
  /** A message of a person that waits for the next answer. */
  queued?: boolean;
}

/** Collapsible reasoning shown above a reply (the dashboard's `<details class="chat-thinking">`). */
export function ThinkingBlock({ text, live }: { text: string; live?: boolean }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const [open, setOpen] = useState(!!live);
  const label = live ? t('Thinking\u2026') : t('Thinking');
  return (
    <View style={[styles.thinking, { borderLeftColor: colors.border }]}>
      <Pressable accessibilityRole="button" accessibilityLabel={label} accessibilityState={{ expanded: open }} onPress={() => setOpen((v) => !v)} hitSlop={touchSlop(32)} style={styles.thinkingHead}>
        <Icon name={open ? 'chevron-down' : 'chevron-forward'} size={14} color="textMuted" />
        <AppText variant="caption" muted>{label}</AppText>
      </Pressable>
      {open ? <AppText variant="caption" muted selectable>{text}</AppText> : null}
    </View>
  );
}

/**
 * One persisted message, rendered by kind (the dashboard's AskMessageView): text (Markdown for the captain, plain
 * for the user), tool chips, proposal cards, CLI permission cards, question cards, action results, milestone updates, work reports
 * (a captain reply with a Report tag), summaries, and errors. A captain reply also has its turn statistics behind an (i) in its header (total time, tool calls, tool
 * time: what the Admiral records for an Ask turn, which the dashboard shows as the turn duration and on the chips).
 */
export const MessageView = memo(function MessageView({ message, proposal, captainName, speakerName, onProposalDecided, workCard, onShowWork, cliRequest, onCliDecided, permissionDeniedNote, queued, writer, questionSet, questionsHighlighted, onQuestionsChanged, onQuestionsEdit, me }: MessageViewProps) {
  const { t, formatRelativeTime } = useLocale();
  const { colors } = useTheme();
  const [statsOpen, setStatsOpen] = useState(false);
  const kind = String(message.kind || 'Text');
  const role = String(message.role || 'Assistant');
  const text = message.contentText ?? '';
  const when = message.createdUtc ? formatRelativeTime(message.createdUtc) : '';
  const testID = `ask-msg-${message.sequence}`;

  // The captain's reply is reserved (empty) when a turn starts so later cards sort after it; the live streaming
  // bubble shows the text until the turn completes and fills it in.
  if (kind === 'Text' && role === 'Assistant' && !text.trim() && !(message.toolCalls && message.toolCalls.length > 0)) return null;

  if (kind === 'ActionProposal') {
    return (
      <View style={styles.block} testID={testID}>
        {text && !proposal?.summaryText ? <AppText muted>{text}</AppText> : null}
        {proposal
          ? <ProposalCard proposal={proposal} onDecided={onProposalDecided} />
          : <View style={[styles.unknownCard, { borderColor: colors.border }]}><Markdown>{text || t('A proposed action is loading...')}</Markdown></View>}
        {workCard}
        <AppText variant="caption" muted>{when}</AppText>
      </View>
    );
  }

  if (kind === 'CliPermission') {
    return (
      <View style={styles.block} testID={testID}>
        {cliRequest
          ? <CliPermissionCard request={cliRequest} onDecided={onCliDecided} collapsible />
          : <View style={[styles.unknownCard, { borderColor: colors.border }]}><AppText>{text || t('A CLI permission request is loading...')}</AppText></View>}
        <AppText variant="caption" muted>{when}</AppText>
      </View>
    );
  }

  // Without its questions it is an ordinary message: the text holds them with numbered options.
  if (kind === 'Question' && questionSet) {
    return (
      <View style={styles.block} testID={testID}>
        <QuestionCard message={message} set={questionSet} askedBy={speakerName} me={me} highlighted={questionsHighlighted} onChanged={onQuestionsChanged} onEdit={onQuestionsEdit} />
        <AppText variant="caption" muted>{when}</AppText>
      </View>
    );
  }

  if (kind === 'ActionResult') {
    return (
      <View style={styles.block} testID={testID}>
        <View style={styles.headRow}>
          <Icon name="flash" size={16} color="warning" />
          <AppText variant="label">{t('Action result')}</AppText>
          <AppText variant="caption" muted>{when}</AppText>
        </View>
        {text ? <Markdown>{text}</Markdown> : null}
        {proposal ? <ProposalCard proposal={proposal} onDecided={onProposalDecided} compact /> : null}
        {workCard}
      </View>
    );
  }

  if (kind === 'WorkUpdate') {
    return (
      <View style={[styles.block, styles.milestone, { borderLeftColor: colors.info }]} testID={testID}>
        <View style={styles.headRow}>
          <AppText variant="label">{t('Progress update')}</AppText>
          <AppText variant="caption" muted>{when}</AppText>
          {onShowWork ? <AppText variant="caption" color="primary" accessibilityRole="button" onPress={onShowWork}>{t('Show live card')}</AppText> : null}
        </View>
        <Markdown>{text}</Markdown>
        {workCard}
      </View>
    );
  }

  if (kind === 'Summary') {
    return (
      <View style={[styles.block, styles.summary, { backgroundColor: colors.surfaceRaised, borderColor: colors.border }]} testID={testID}>
        <View style={styles.headRow}>
          <AppText variant="label">{t('Conversation summary')}</AppText>
          <AppText variant="caption" muted>{when}</AppText>
        </View>
        <Markdown>{text}</Markdown>
      </View>
    );
  }

  if (kind === 'Error') {
    return (
      <View style={[styles.block, styles.error, { borderColor: colors.danger }]} accessibilityRole="alert" testID={testID}>
        <ToolChips tools={toolCallsToEvents(message.toolCalls)} permissionDeniedNote={permissionDeniedNote} />
        <View style={styles.headRow}>
          <AppText variant="label" color="danger">{t('Error')}</AppText>
          {message.durationMs != null ? <AppText variant="caption" muted accessibilityLabel={`${t('Turn duration')} ${formatTurnDuration(message.durationMs)}`}>{formatTurnDuration(message.durationMs)}</AppText> : null}
          <AppText variant="caption" muted>{when}</AppText>
        </View>
        <AppText selectable>{text || t('Something went wrong.')}</AppText>
      </View>
    );
  }

  if (role === 'User') {
    return (
      <View style={[styles.block, styles.userWrap]} testID={testID}>
        <View style={[styles.bubble, styles.userBubble, { backgroundColor: colors.primary }]}>
          <AppText color="primaryText" selectable>{text}</AppText>
        </View>
        {message.chatSource ? <AppText variant="caption" muted testID={`${testID}-source`}>{chatSourceLine(message.chatSource, t)}</AppText> : null}
        <AppText variant="caption" muted>{[writer, queued ? `${when} ${t('Queued')}` : when].filter(Boolean).join(' · ')}</AppText>
        {workCard}
      </View>
    );
  }

  if (role === 'System') {
    return (
      <View style={styles.block} testID={testID}>
        <Markdown>{text}</Markdown>
        {workCard}
      </View>
    );
  }

  // Assistant text, the captain's automatic WorkReport (same bubble plus a Report tag), and any unknown kind: tool
  // chips, optional thinking, Markdown body.
  const isReport = kind === 'WorkReport';
  const tools = toolCallsToEvents(message.toolCalls);
  const stats = askTurnStatistics(t, message);
  return (
    <View style={styles.block} testID={testID}>
      <ToolChips tools={tools} permissionDeniedNote={permissionDeniedNote} />
      <View style={[styles.bubble, { backgroundColor: colors.surface, borderColor: colors.border }, styles.assistantBubble]}>
        <View style={styles.headRow}>
          <AppText variant="caption" muted style={styles.bold}>{speakerName || captainName || t('Captain')}</AppText>
          {speakerName && captainName ? <AppText variant="caption" muted accessibilityLabel={t('Written by the captain {{name}}.', { name: captainName })}>({captainName})</AppText> : null}
          {isReport ? (
            <View style={[styles.reportTag, { borderColor: colors.border }]} accessibilityHint={t('Posted automatically when the work finished')} testID={`${testID}-report`}>
              <AppText variant="caption" muted style={styles.bold}>{t('Report')}</AppText>
            </View>
          ) : null}
          {message.durationMs != null ? <AppText variant="caption" muted accessibilityLabel={`${t('Turn duration')} ${formatTurnDuration(message.durationMs)}`}>{formatTurnDuration(message.durationMs)}</AppText> : null}
          <AppText variant="caption" muted>{when}</AppText>
          {stats.length > 0 ? <TurnStatsToggle open={statsOpen} onToggle={() => setStatsOpen((v) => !v)} testID={`${testID}-stats-toggle`} /> : null}
        </View>
        {statsOpen && stats.length > 0 ? <TurnStatsPanel rows={stats} testID={`${testID}-stats`} /> : null}
        {message.thinkingText && message.thinkingText.trim() ? <ThinkingBlock text={message.thinkingText} /> : null}
        {proposal ? <ProposalCard proposal={proposal} onDecided={onProposalDecided} /> : null}
        <Markdown>{text}</Markdown>
      </View>
      {workCard}
    </View>
  );
});

const styles = StyleSheet.create({
  block: { gap: spacing.xs, marginBottom: spacing.md },
  headRow: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  bold: { fontWeight: '600' },
  bubble: { borderRadius: radius.lg, padding: spacing.md, gap: spacing.xs },
  userWrap: { alignItems: 'flex-end' },
  userBubble: { maxWidth: '88%' },
  assistantBubble: { borderWidth: StyleSheet.hairlineWidth },
  unknownCard: { borderWidth: 1, borderRadius: radius.md, padding: spacing.md },
  milestone: { borderLeftWidth: 3, paddingLeft: spacing.md },
  summary: { borderWidth: 1, borderRadius: radius.md, padding: spacing.md },
  error: { borderWidth: 1, borderRadius: radius.md, padding: spacing.md },
  reportTag: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.sm, paddingHorizontal: spacing.xs },
  thinking: { borderLeftWidth: 2, paddingLeft: spacing.sm, gap: spacing.xs },
  thinkingHead: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minHeight: 32 },
});
