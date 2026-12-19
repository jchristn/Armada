import { useState } from 'react';
import { View } from 'react-native';
import { answerInboxItem } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { FREEZE_ACTION_TEXT, freezeSentence, limitToPass } from '@dashboard/lib/feedbackWords';
import { GUARD_HELP_TEXT, inboxTrip } from '@dashboard/lib/guards';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { useLocale } from '../../i18n/LocaleContext';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { ConfirmDialog } from '../ui/ConfirmDialog';
import { TextField } from '../ui/TextField';
import { ItemSnooze, useItemDecision } from './ApprovalCard';
import { DecisionStatus } from './DecisionStatus';
import { FeedbackFrame, feedbackStyles } from './FeedbackFrame';

/**
 * Work that a limit stopped, or that has run for so long that it asks to go on. One sentence says what happened; the
 * person lets it go on, gives this work a higher limit, or closes it. The server offers only the answers that apply.
 */
export function FreezeCard({ item, freezeId, onChanged }: { item: InboxItem; freezeId: string; onChanged: () => void }) {
  const { t, locale } = useLocale();
  const format = (value: number) => value.toLocaleString(locale);
  const sentence = freezeSentence(t, item, format);
  const trip = inboxTrip(item);
  const passes = limitToPass(item);
  const { decision, busy, decide } = useItemDecision(item, freezeId);
  const [closing, setClosing] = useState(false);
  const [raising, setRaising] = useState(false);
  const [limit, setLimit] = useState('');
  const renewal = item.kind === INBOX_KINDS.lineageRenewal;
  const takes = (option: string) => (item.options ?? ['release']).includes(option);
  const validLimit = /^[1-9]\d{0,8}$/.test(limit.trim()) && Number(limit) > passes;
  const path = item.lineageId ? `/lineages/${encodeURIComponent(item.lineageId)}` : item.employeeId ? `/employees/${encodeURIComponent(item.employeeId)}` : null;

  async function answer(done: string, request: { option: string; choice?: string }) {
    if (await decide(done, async () => { await answerInboxItem(freezeId, request); return true; })) onChanged();
  }

  return (
    <FeedbackFrame item={item} kind={renewal ? INBOX_KINDS.lineageRenewal : INBOX_KINDS.guardFreeze} path={path} pathLabel={item.lineageId ? t('Everything this piece of work caused') : t('Open Employee')}>
      <AppText variant="subheading">{renewal && item.entityName ? item.entityName : inboxItemTitle(t, item)}</AppText>
      <AppText testID={`freeze-sentence-${freezeId}`}>{sentence}</AppText>
      {trip ? <AppText variant="caption" muted>{t(GUARD_HELP_TEXT[trip.guard])}</AppText> : null}
      <DecisionStatus decision={decision} />
      <Button label={t('Let it go on')} onPress={() => void answer(t('It goes on.'), { option: 'release' })} disabled={busy} busy={busy} accessibilityHint={t(FREEZE_ACTION_TEXT.release)} testID={`freeze-release-${freezeId}`} style={feedbackStyles.noMargin} />
      <AppText variant="caption" muted>{t(FREEZE_ACTION_TEXT.release)}</AppText>
      <View style={feedbackStyles.actions}>
        <ItemSnooze item={item} disabled={busy} />
        {takes('raise_limit') ? <Button label={t('Go on with a higher limit')} variant="secondary" onPress={() => setRaising(true)} disabled={busy} testID={`freeze-raise-${freezeId}`} style={feedbackStyles.noMargin} /> : null}
        {takes('close_lineage') ? <Button label={t('End this work')} variant="secondary" onPress={() => setClosing(true)} disabled={busy} testID={`freeze-close-${freezeId}`} style={feedbackStyles.noMargin} /> : null}
      </View>
      <BottomSheet open={raising} title={t('Go on with a higher limit')} onClose={() => setRaising(false)} closeLabel={t('Cancel')} testID="freeze-raise-sheet">
        <AppText muted>{sentence}</AppText>
        <TextField label={t('New limit (more than {{limit}})', { limit: format(passes) })} hint={t(FREEZE_ACTION_TEXT.raise_limit)} value={limit} onChangeText={setLimit} keyboardType="number-pad" testID="freeze-limit" />
        <Button label={t('Go on')} disabled={!validLimit} onPress={() => { setRaising(false); void answer(t('It goes on.'), { option: 'raise_limit', choice: limit.trim() }); }} testID="freeze-raise-confirm" />
        <Button label={t('Cancel')} variant="ghost" onPress={() => setRaising(false)} />
      </BottomSheet>
      <ConfirmDialog
        open={closing}
        title={t('End this work?')}
        message={t(FREEZE_ACTION_TEXT.close_lineage)}
        confirmLabel={t('End this work')}
        cancelLabel={t('Keep it')}
        danger
        onConfirm={() => { setClosing(false); void answer(t('The work has ended.'), { option: 'close_lineage' }); }}
        onCancel={() => setClosing(false)}
        testID="freeze-close-confirm"
      />
    </FeedbackFrame>
  );
}
