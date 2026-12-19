import { useState } from 'react';
import { View } from 'react-native';
import { answerInboxItem } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { FEEDBACK_KINDS, FREEZE_ACTION_TEXT, freezeSentence } from '@dashboard/lib/feedbackWords';
import { useLocale } from '../../i18n/LocaleContext';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { ConfirmDialog } from '../ui/ConfirmDialog';
import { TextField } from '../ui/TextField';
import { ItemSnooze, useItemDecision } from './ApprovalCard';
import { DecisionStatus } from './DecisionStatus';
import { FeedbackFrame, feedbackStyles } from './FeedbackFrame';

/** Pure: a higher limit to start from: twice the old one, and never below what is used. */
export function suggestedLimit(item: Pick<InboxItem, 'messageParams'>): string {
  const limit = Number(item.messageParams?.limit);
  const used = Number(item.messageParams?.used);
  return Number.isFinite(limit) && limit > 0 ? String(Math.max(limit * 2, (Number.isFinite(used) ? used : 0) + 1)) : '';
}

/**
 * Work that a limit stopped, or that has run for so long that it asks to go on. One sentence says what happened; the
 * person lets it go on, gives this work a higher limit, or closes it. The server offers only the answers that apply.
 */
export function FreezeCard({ item, freezeId, onChanged }: { item: InboxItem; freezeId: string; onChanged: () => void }) {
  const { t } = useLocale();
  const { decision, busy, decide } = useItemDecision(item, freezeId);
  const [closing, setClosing] = useState(false);
  const [raising, setRaising] = useState(false);
  const [limit, setLimit] = useState(() => suggestedLimit(item));
  const renewal = item.kind === FEEDBACK_KINDS.lineageRenewal;
  const takes = (option: string) => (item.options ?? ['release']).includes(option);
  const validLimit = /^[1-9]\d{0,8}$/.test(limit.trim());
  const path = item.lineageId ? `/lineages/${encodeURIComponent(item.lineageId)}` : item.employeeId ? `/employees/${encodeURIComponent(item.employeeId)}` : null;

  async function answer(done: string, request: { option: string; choice?: string }) {
    if (await decide(done, async () => { await answerInboxItem(freezeId, request); return true; })) onChanged();
  }

  return (
    <FeedbackFrame item={item} kind={renewal ? FEEDBACK_KINDS.lineageRenewal : FEEDBACK_KINDS.guardFreeze} path={path} pathLabel={item.lineageId ? t('See what it did so far') : t('See the organization')}>
      <AppText variant="subheading">{renewal && item.entityName ? item.entityName : inboxItemTitle(t, item)}</AppText>
      <AppText testID={`freeze-sentence-${freezeId}`}>{freezeSentence(t, item)}</AppText>
      <DecisionStatus decision={decision} />
      <Button label={renewal ? t('Let it go on') : t('Release')} onPress={() => void answer(t('Released. The work goes on.'), { option: 'release' })} disabled={busy} busy={busy} accessibilityHint={t(FREEZE_ACTION_TEXT.release)} testID={`freeze-release-${freezeId}`} style={feedbackStyles.noMargin} />
      <AppText variant="caption" muted>{t(FREEZE_ACTION_TEXT.release)}</AppText>
      <View style={feedbackStyles.actions}>
        <ItemSnooze item={item} disabled={busy} />
        {takes('raise_limit') ? <Button label={t('Raise the limit')} variant="secondary" onPress={() => setRaising(true)} disabled={busy} testID={`freeze-raise-${freezeId}`} style={feedbackStyles.noMargin} /> : null}
        {takes('close_lineage') ? <Button label={t('Close the work')} variant="secondary" onPress={() => setClosing(true)} disabled={busy} testID={`freeze-close-${freezeId}`} style={feedbackStyles.noMargin} /> : null}
      </View>
      <BottomSheet open={raising} title={t('Raise the limit')} onClose={() => setRaising(false)} closeLabel={t('Cancel')} testID="freeze-raise-sheet">
        <AppText muted>{freezeSentence(t, item)}</AppText>
        <TextField label={t('New limit')} hint={t(FREEZE_ACTION_TEXT.raise_limit)} value={limit} onChangeText={setLimit} keyboardType="number-pad" testID="freeze-limit" />
        <Button label={t('Raise and go on')} disabled={!validLimit} onPress={() => { setRaising(false); void answer(t('The limit is raised. The work goes on.'), { option: 'raise_limit', choice: limit.trim() }); }} testID="freeze-raise-confirm" />
        <Button label={t('Cancel')} variant="ghost" onPress={() => setRaising(false)} />
      </BottomSheet>
      <ConfirmDialog
        open={closing}
        title={t('Close this work?')}
        message={t(FREEZE_ACTION_TEXT.close_lineage)}
        confirmLabel={t('Close the work')}
        cancelLabel={t('Cancel')}
        danger
        onConfirm={() => { setClosing(false); void answer(t('The work is closed.'), { option: 'close_lineage' }); }}
        onCancel={() => setClosing(false)}
        testID="freeze-close-confirm"
      />
    </FeedbackFrame>
  );
}
