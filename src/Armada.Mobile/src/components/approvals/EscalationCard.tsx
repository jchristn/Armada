import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { answerInboxItem } from 'armada-ai-client';
import type { Escalation, InboxItem } from 'armada-ai-client/types/models';
import { inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { FEEDBACK_KINDS } from '@dashboard/lib/feedbackWords';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { Disclosure } from '../ui/Disclosure';
import { StatusBadge } from '../ui/StatusBadge';
import { TextField } from '../ui/TextField';
import { ItemSnooze, useItemDecision } from './ApprovalCard';
import { DecisionStatus } from './DecisionStatus';
import { FeedbackFrame, feedbackStyles } from './FeedbackFrame';

/** Context longer than this starts folded, so the options stay on the first screen. */
const LONG_CONTEXT = 280;

/**
 * A question an employee could not settle. Its options are the buttons, the recommended one is marked, and a tap answers.
 * The person can also answer in words, which is the only way when the question came without options.
 */
export function EscalationCard({ item, escalation, onChanged }: { item: InboxItem; escalation: Escalation; onChanged: () => void }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const { decision, busy, decide } = useItemDecision(item, escalation.id);
  const [writing, setWriting] = useState(false);
  const [text, setText] = useState('');
  const asker = item.askedBy ?? null;
  const title = inboxItemTitle(t, item);
  const path = item.lineageId ? `/lineages/${encodeURIComponent(item.lineageId)}` : escalation.missionId ? `/missions/${encodeURIComponent(escalation.missionId)}` : null;

  async function answer(send: () => Promise<unknown>) {
    if (await decide(asker ? t('Your answer went to {{name}}.', { name: asker }) : t('Your answer arrived.'), async () => { await send(); return true; })) onChanged();
  }

  function sendText() {
    const reason = text.trim();
    setWriting(false);
    setText('');
    void answer(() => answerInboxItem(escalation.id, { option: 'answer', reason }));
  }

  return (
    <FeedbackFrame item={item} kind={FEEDBACK_KINDS.escalation} path={path} pathLabel={t('See the work it is about')}>
      <View style={styles.who}>
        {asker ? <AppText variant="caption" muted>{t('{{name}} asks', { name: asker })}</AppText> : null}
        {escalation.severity !== 'Normal' ? <StatusBadge label={t(escalation.severity === 'Critical' ? 'Critical' : 'High')} tone={escalation.severity === 'Critical' ? 'error' : 'warning'} /> : null}
      </View>
      <AppText variant="subheading" selectable>{escalation.question}</AppText>
      {escalation.context ? (
        escalation.context.length > LONG_CONTEXT
          ? <Disclosure title={t('Background')} testID={`escalation-context-${escalation.id}`}><AppText selectable>{escalation.context}</AppText></Disclosure>
          : <AppText muted selectable>{escalation.context}</AppText>
      ) : null}
      <DecisionStatus decision={decision} />
      {escalation.options.map((option, index) => {
        const number = index + 1;
        const recommended = escalation.recommendation === number;
        return (
          <Pressable
            key={number}
            accessibilityRole="button"
            accessibilityLabel={[option.label, recommended ? t('Recommended') : null, option.detail].filter(Boolean).join(', ')}
            accessibilityState={{ disabled: busy, busy }}
            disabled={busy}
            onPress={() => void answer(() => answerInboxItem(escalation.id, { option: 'choose', choice: String(number) }))}
            style={({ pressed }) => [styles.option, { borderColor: recommended ? colors.primary : colors.control, borderWidth: recommended ? 2 : 1, opacity: busy ? 0.55 : pressed ? 0.75 : 1 }]}
            testID={`escalation-option-${escalation.id}-${number}`}
          >
            <View style={styles.optionHead}>
              <AppText variant="label" color="primary" style={styles.flex}>{option.label}</AppText>
              {recommended ? <StatusBadge label={t('Recommended')} tone="success" /> : null}
            </View>
            {option.detail ? <AppText variant="caption" muted>{option.detail}</AppText> : null}
          </Pressable>
        );
      })}
      <View style={feedbackStyles.actions}>
        <ItemSnooze item={item} disabled={busy} />
        <Button label={escalation.options.length > 0 ? t('Answer in words') : t('Write an answer')} variant={escalation.options.length > 0 ? 'secondary' : 'primary'} onPress={() => setWriting(true)} disabled={busy} busy={busy && escalation.options.length === 0} testID={`escalation-write-${escalation.id}`} style={feedbackStyles.noMargin} />
      </View>
      <BottomSheet open={writing} title={t('Answer in words')} onClose={() => setWriting(false)} closeLabel={t('Cancel')} testID="escalation-sheet">
        <AppText muted>{title}</AppText>
        <TextField label={t('Your answer')} value={text} onChangeText={setText} multiline maxLength={4000} testID="escalation-text" />
        <Button label={t('Send')} onPress={sendText} disabled={!text.trim()} testID="escalation-send" />
        <Button label={t('Cancel')} variant="ghost" onPress={() => setWriting(false)} />
      </BottomSheet>
    </FeedbackFrame>
  );
}

const styles = StyleSheet.create({
  who: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  flex: { flex: 1 },
  option: { minHeight: MIN_TOUCH, justifyContent: 'center', borderRadius: radius.md, paddingHorizontal: spacing.md, paddingVertical: spacing.sm, gap: 2 },
  optionHead: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
});
