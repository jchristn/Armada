import { StyleSheet, View } from 'react-native';
import { answerText } from '@dashboard/lib/workspaceKinds';
import { Markdown } from '../../../components/ask/Markdown';
import { AppText, Section } from '../../../components/ui';
import { useLocale } from '../../../i18n/LocaleContext';
import { spacing } from '../../../theme/typography';

/** Characters drawn at once; the Log tab has the rest. */
const MAX_ANSWER_CHARACTERS = 100_000;

/** What a mission without a repository answered. Nothing until it wrote something. */
export function MissionAnswer({ output }: { output: string | null | undefined }) {
  const { t } = useLocale();
  const answer = answerText(output);
  if (!answer) return null;
  return (
    <Section title={t('Answer')}>
      <View style={styles.pad} testID="mission-answer">
        <Markdown>{answer.slice(0, MAX_ANSWER_CHARACTERS)}</Markdown>
        {answer.length > MAX_ANSWER_CHARACTERS ? <AppText variant="caption" muted>{t('This is the start of a long answer. The Log tab has all of it.')}</AppText> : null}
      </View>
    </Section>
  );
}

const styles = StyleSheet.create({
  pad: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm, gap: spacing.sm },
});
