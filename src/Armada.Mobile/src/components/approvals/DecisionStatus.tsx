import { StyleSheet, View } from 'react-native';
import type { Decision, DecisionPhase } from '../../approvals/decisions';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { StatusBadge, type StatusTone } from '../ui/StatusBadge';

const PHASES: Record<DecisionPhase, { label: string; tone: StatusTone }> = {
  sending: { label: 'Sending', tone: 'info' },
  checking: { label: 'Not confirmed yet', tone: 'warning' },
  sent: { label: 'Sent', tone: 'success' },
  failed: { label: 'Not sent', tone: 'error' },
  elsewhere: { label: 'Answered elsewhere', tone: 'info' },
};

/** What became of an answer: on its way, confirmed, not known yet, failed (with Try again), or answered by somebody else first. */
export function DecisionStatus({ decision }: { decision: Decision | null }) {
  const { t } = useLocale();
  const { retryDecision } = useApprovals();
  if (!decision) return null;
  const phase = PHASES[decision.phase];
  return (
    <View style={styles.wrap} testID={`decision-${decision.phase}-${decision.itemId}`} accessibilityLiveRegion="polite">
      <StatusBadge label={t(phase.label)} tone={phase.tone} />
      <AppText variant="caption" color={decision.phase === 'failed' ? 'danger' : undefined} accessibilityRole={decision.phase === 'failed' ? 'alert' : undefined} style={styles.text}>{decision.message}</AppText>
      {decision.phase === 'failed' ? (
        <Button label={t('Try again')} variant="secondary" onPress={() => retryDecision(decision.key)} testID={`decision-retry-${decision.itemId}`} style={styles.button} />
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  text: { flexShrink: 1 },
  button: { marginBottom: 0 },
});
