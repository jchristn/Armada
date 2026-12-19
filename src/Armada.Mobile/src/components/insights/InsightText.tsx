import type { ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import type { InsightsReport } from 'armada-ai-client/types/models';
import type { InsightAnswer } from '@dashboard/lib/insightAnswers';
import { comparisonOf, INSIGHT_VERDICT_TEXT, insightText } from '@dashboard/lib/insights';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';
import { Field, FieldCard } from '../resource/DetailParts';
import { AppText } from '../ui/AppText';

/**
 * A card that answers one question. It is drawn at its place from the start, with a line that says it loads or why it could
 * not, so that what is under it does not move under a finger.
 */
export function InsightCard({ title, loading, error, children, testID }: { title: string; loading: boolean; error: string; children?: ReactNode; testID: string }) {
  const { t } = useLocale();
  const settled = children !== null && children !== undefined && children !== false;
  return (
    <FieldCard title={title} testID={testID}>
      {settled ? children : (
        <View style={[styles.text, styles.waiting]}>
          <AppText variant="caption" muted accessibilityLiveRegion="polite">{loading ? t('Loading...') : error || t('There is no number yet.')}</AppText>
        </View>
      )}
    </FieldCard>
  );
}

/** An answer in plain sentences: the answer itself, then what it rests on. Good and bad are in the words, never in a color alone. */
export function AnswerText({ answer, testID }: { answer: Pick<InsightAnswer, 'answer' | 'evidence'>; testID?: string }) {
  return (
    <View style={styles.text} testID={testID}>
      <AppText variant="label">{answer.answer}</AppText>
      {answer.evidence.map((line) => <AppText key={line} variant="caption" muted>{line}</AppText>)}
    </View>
  );
}

/** A headline number with its counts and interval in words. A measurable change against the time before is said after it. */
export function MeasureField({ report, id, label }: { report: InsightsReport; id: string; label: string }) {
  const { t } = useLocale();
  const verdict = comparisonOf(report, id)?.verdict;
  const changed = verdict === 'Better' || verdict === 'Worse' ? t('{{verdict}} than the time before', { verdict: t(INSIGHT_VERDICT_TEXT[verdict]) }) : '';
  return <Field label={label} value={[insightText(t, report.values[id]), changed].filter(Boolean).join('. ')} testID={`measure-${id}`} />;
}

const styles = StyleSheet.create({
  text: { paddingHorizontal: spacing.lg, paddingVertical: spacing.md, gap: spacing.xs },
  waiting: { minHeight: 76, justifyContent: 'center' },
});
