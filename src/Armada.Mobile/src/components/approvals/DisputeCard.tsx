import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { answerInboxItem } from 'armada-ai-client';
import type { Dispute, DisputePosition, InboxItem } from 'armada-ai-client/types/models';
import { DISPUTE_CHOICES, FINDING_SEVERITY_TEXT } from '@dashboard/lib/feedback';
import { disputeSides } from '@dashboard/lib/feedbackWords';
import { inboxItemDetail } from '@dashboard/lib/deploymentApprovalLabel';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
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
function Position({ role, name, position, color, testID }: { role: string; name: string; position: DisputePosition; color: keyof Palette; testID: string }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  return (
    <View style={[styles.position, { borderColor: colors.border, borderLeftColor: colors[color] }]} testID={testID}>
      <AppText variant="caption" muted>{role}</AppText>
      <AppText variant="label">{name}</AppText>
      <AppText selectable>{position.text || t('Gave no reason.')}</AppText>
      {position.evidence ? <Disclosure title={t('What it points to')}><AppText variant="mono" selectable>{position.evidence}</AppText></Disclosure> : null}
    </View>
  );
}

/** A finding two employees argue about: both positions, then the decision with a reason, which binds both. */
export function DisputeCard({ item, dispute, onChanged }: { item: InboxItem; dispute: Dispute; onChanged: () => void }) {
  const { t } = useLocale();
  const { decision, busy, decide } = useItemDecision(item, dispute.id);
  const names = useNames(disputeSides(dispute));
  const [choice, setChoice] = useState<(typeof DISPUTE_CHOICES)[number] | null>(null);
  const [reason, setReason] = useState('');
  const author = names[dispute.author.employeeId ?? ''] ?? item.messageParams?.author ?? t('A person');
  const addressee = names[dispute.addressee.employeeId ?? ''] ?? item.messageParams?.addressee ?? t('A person');
  const path = item.lineageId ? `/lineages/${encodeURIComponent(item.lineageId)}` : null;

  async function submit() {
    if (!choice) return;
    const answer = { option: choice.option, reason: reason.trim() };
    const done = t('Decision: {{decision}}', { decision: t(choice.label) });
    setChoice(null);
    setReason('');
    if (await decide(done, async () => { await answerInboxItem(dispute.id, answer); return true; })) onChanged();
  }

  return (
    <FeedbackFrame item={item} kind={INBOX_KINDS.dispute} path={path} pathLabel={t('Everything this piece of work caused')}>
      <AppText variant="subheading" selectable>{dispute.subject}</AppText>
      {dispute.blocking ? <StatusBadge label={t(FINDING_SEVERITY_TEXT.Blocking)} tone="warning" /> : null}
      <Position role={t('Raised the finding')} name={author} position={dispute.author} color="warning" testID={`dispute-author-${dispute.id}`} />
      <Position role={t('Does not agree')} name={addressee} position={dispute.addressee} color="info" testID={`dispute-addressee-${dispute.id}`} />
      <DecisionStatus decision={decision} />
      {dispute.holderEmployeeId ? <AppText testID={`dispute-holder-${dispute.id}`}>{inboxItemDetail(t, item)}</AppText> : null}
      <AppText variant="caption" muted>{t('Your decision counts for both, and it is final')}</AppText>
      {DISPUTE_CHOICES.map((one, index) => (
        <Button key={one.option} label={t(one.label)} variant={index < 2 ? 'secondary' : 'ghost'} onPress={() => setChoice(one)} disabled={busy} busy={busy && index === 0} accessibilityHint={t(one.help)} testID={`dispute-${one.option}-${dispute.id}`} style={feedbackStyles.noMargin} />
      ))}
      <View style={feedbackStyles.actions}><ItemSnooze item={item} disabled={busy} /></View>
      <BottomSheet open={choice !== null} title={choice ? t(choice.label) : ''} onClose={() => setChoice(null)} closeLabel={t('Cancel')} testID="dispute-sheet">
        {choice ? <AppText muted>{t(choice.help)}</AppText> : null}
        <TextField label={t('Why? Both read this.')} value={reason} onChangeText={setReason} multiline maxLength={4000} testID="dispute-reason" />
        <Button label={t('Decide')} onPress={() => void submit()} disabled={!reason.trim()} testID="dispute-confirm" />
        <Button label={t('Cancel')} variant="ghost" onPress={() => setChoice(null)} />
      </BottomSheet>
    </FeedbackFrame>
  );
}

const styles = StyleSheet.create({
  position: { borderWidth: StyleSheet.hairlineWidth, borderLeftWidth: 3, borderRadius: radius.md, padding: spacing.sm, gap: spacing.xs },
});
