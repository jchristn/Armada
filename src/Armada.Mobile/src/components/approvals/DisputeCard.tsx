import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { answerInboxItem } from 'armada-ai-client';
import type { Dispute, DisputePosition, InboxItem } from 'armada-ai-client/types/models';
import { DISPUTE_CHOICES, disputeSides, FEEDBACK_KINDS, type DisputeChoice } from '@dashboard/lib/feedbackWords';
import { useNames } from '../../approvals/names';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import type { Palette } from '../../theme/palette';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { Disclosure } from '../ui/Disclosure';
import { StatusBadge } from '../ui/StatusBadge';
import { TextField } from '../ui/TextField';
import { ItemSnooze, useItemDecision } from './ApprovalCard';
import { DecisionStatus } from './DecisionStatus';
import { FeedbackFrame, feedbackStyles } from './FeedbackFrame';

/** What one side says, with its evidence folded. */
function Position({ heading, position, color, testID }: { heading: string; position: DisputePosition; color: keyof Palette; testID: string }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  return (
    <View style={[styles.position, { borderColor: colors.border, borderLeftColor: colors[color] }]} testID={testID}>
      <AppText variant="label">{heading}</AppText>
      <AppText selectable>{position.text}</AppText>
      {position.evidence ? <Disclosure title={t('Evidence')}><AppText variant="mono" selectable>{position.evidence}</AppText></Disclosure> : null}
    </View>
  );
}

/** A finding two employees argue about: both positions, then the decision with a reason, which binds both. */
export function DisputeCard({ item, dispute, onChanged }: { item: InboxItem; dispute: Dispute; onChanged: () => void }) {
  const { t } = useLocale();
  const { decision, busy, decide } = useItemDecision(item, dispute.id);
  const names = useNames(disputeSides(dispute));
  const [choice, setChoice] = useState<DisputeChoice | null>(null);
  const [reason, setReason] = useState('');
  const author = names[dispute.author.employeeId ?? ''] ?? item.messageParams?.author ?? t('The reviewer');
  const addressee = names[dispute.addressee.employeeId ?? ''] ?? item.messageParams?.addressee ?? t('The other side');
  const path = item.lineageId ? `/lineages/${encodeURIComponent(item.lineageId)}` : dispute.missionId ? `/missions/${encodeURIComponent(dispute.missionId)}` : null;

  async function submit() {
    if (!choice) return;
    const answer = { option: choice.option, reason: reason.trim() };
    const done = `${t('Decided.')} ${t(choice.label)}.`;
    setChoice(null);
    setReason('');
    if (await decide(done, async () => { await answerInboxItem(dispute.id, answer); return true; })) onChanged();
  }

  return (
    <FeedbackFrame item={item} kind={FEEDBACK_KINDS.dispute} path={path} pathLabel={t('See the work it is about')}>
      <AppText variant="subheading" selectable>{dispute.subject}</AppText>
      {dispute.blocking ? <StatusBadge label={t('Blocks the work')} tone="warning" /> : null}
      <Position heading={t('{{name}} found this', { name: author })} position={dispute.author} color="warning" testID={`dispute-author-${dispute.id}`} />
      <Position heading={t('{{name}} rejects it', { name: addressee })} position={dispute.addressee} color="info" testID={`dispute-addressee-${dispute.id}`} />
      <DecisionStatus decision={decision} />
      <AppText variant="caption" muted>{t('Who is right? Your decision binds both.')}</AppText>
      {DISPUTE_CHOICES.map((one, index) => (
        <Button key={one.option} label={t(one.label)} variant={index < 2 ? 'secondary' : 'ghost'} onPress={() => setChoice(one)} disabled={busy} busy={busy && index === 0} accessibilityHint={t(one.explanation)} testID={`dispute-${one.option}-${dispute.id}`} style={feedbackStyles.noMargin} />
      ))}
      <View style={feedbackStyles.actions}><ItemSnooze item={item} disabled={busy} /></View>
      <BottomSheet open={choice !== null} title={choice ? t(choice.label) : ''} onClose={() => setChoice(null)} closeLabel={t('Cancel')} testID="dispute-sheet">
        {choice ? <AppText muted>{t(choice.explanation)}</AppText> : null}
        <TextField label={t('Why')} hint={t('Both employees read this.')} value={reason} onChangeText={setReason} multiline maxLength={4000} testID="dispute-reason" />
        <Button label={t('Decide')} onPress={() => void submit()} disabled={!reason.trim()} testID="dispute-confirm" />
        <Button label={t('Cancel')} variant="ghost" onPress={() => setChoice(null)} />
      </BottomSheet>
    </FeedbackFrame>
  );
}

const styles = StyleSheet.create({
  position: { borderWidth: StyleSheet.hairlineWidth, borderLeftWidth: 3, borderRadius: radius.md, padding: spacing.sm, gap: spacing.xs },
});
