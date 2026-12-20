import { StyleSheet, View } from 'react-native';
import { SETUP_TOOLTIPS } from '@dashboard/lib/setupWizard';
import type { FirstAnswer } from '@dashboard/lib/useFirstAnswer';
import { Markdown } from '../../components/ask/Markdown';
import { Field } from '../../components/resource/DetailParts';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { Button } from '../../components/ui/Button';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';

interface FirstAnswerStepProps {
  executive: string;
  vesselName: string;
  /** The person chose No Repository Yet: the executive is asked without a vessel. */
  withoutRepository?: boolean;
  question: string;
  onQuestionChange: (question: string) => void;
  answer: FirstAnswer;
  /** A vessel and a captain are chosen. */
  ready: boolean;
  onAsk: () => void;
  onChooseCaptain: () => void;
  onOpenConversation: () => void;
  onOpenVessel: () => void;
  onFinish: () => void;
}

/** The last step of the setup wizard (the dashboard's FirstAnswerPanel): ask the executive, wait, and read its answer. */
export function FirstAnswerStep({ executive, vesselName, withoutRepository = false, question, onQuestionChange, answer, ready, onAsk, onChooseCaptain, onOpenConversation, onOpenVessel, onFinish }: FirstAnswerStepProps) {
  const { t } = useLocale();
  const { state } = answer;
  const running = state === 'asking' || state === 'waiting';
  const waitText = answer.needsPermission
    ? t('The agent waits for your permission. Open the conversation to allow or refuse what it wants to do.')
    : answer.waitDetail || (answer.slow
      ? t('This takes longer than usual. You do not have to wait: close the wizard, and the answer will be in the conversation.')
      : withoutRepository
        ? t('{{executive}} is thinking about your question. The first answer can take a minute or two.', { executive })
        : t('{{executive}} is reading the repository. The first answer can take a minute or two.', { executive }));

  return (
    <>
      <AppText variant="heading" accessibilityRole="header">{t('Ask your first question')}</AppText>
      <AppText muted>
        {withoutRepository
          ? t('{{executive}} is your executive: the agent you talk to. It answers your questions, and it asks you before it changes anything.', { executive })
          : t('{{executive}} is your executive: the agent you talk to. It reads the repository and answers. It asks you before it changes anything.', { executive })}
      </AppText>
      <Field label={t('Vessel')} value={vesselName} />
      {running || state === 'answered' ? null : (
        <TextField label={t('Your question')} hint={t(SETUP_TOOLTIPS.question)} value={question} onChangeText={onQuestionChange} multiline testID="setup-question" />
      )}
      {running ? <Banner tone="info" title={waitText} testID="setup-waiting" /> : null}
      {state === 'failed' ? (
        <Banner
          tone="danger"
          title={t('No answer this time.')}
          message={`${answer.error ? `${answer.error} ` : ''}${t('Try again, or choose another captain. If the agent is not signed in, sign in to it first on the computer that runs it.')}`}
          testID="setup-failed"
        />
      ) : null}
      {answer.text ? (
        <View testID="setup-answer" style={styles.answer} accessibilityLiveRegion="polite">
          <AppText variant="label" accessibilityRole="header">{executive}</AppText>
          <Markdown>{answer.text}</Markdown>
        </View>
      ) : null}
      {state === 'answered' ? (
        <AppText muted>
          {withoutRepository
            ? t('Setup is done. You can keep talking, and add a repository under Vessels when you have one.')
            : t('Setup is done. You can keep talking, or look at your repository.')}
        </AppText>
      ) : null}
      <View style={styles.actions}>
        {state === 'answered' ? null : (
          <Button label={running ? t('Waiting for the answer...') : state === 'failed' ? t('Try Again') : t('Ask')} busy={running} disabled={!ready || running} onPress={onAsk} style={styles.inline} testID="setup-ask" />
        )}
        {answer.conversationId ? (
          <Button label={state === 'answered' ? t('Keep Talking') : t('Open Conversation')} variant={state === 'answered' ? 'primary' : 'secondary'} onPress={onOpenConversation} style={styles.inline} testID="setup-open-conversation" />
        ) : null}
        {state === 'failed' ? <Button label={t('Choose Another Captain')} variant="secondary" onPress={onChooseCaptain} style={styles.inline} testID="setup-other-captain" /> : null}
        {state === 'answered' ? (
          <>
            {withoutRepository ? null : <Button label={t('Prepare Repository')} variant="secondary" onPress={onOpenVessel} style={styles.inline} />}
            <Button label={t('Finish')} variant="secondary" onPress={onFinish} style={styles.inline} testID="setup-finish" />
          </>
        ) : null}
      </View>
    </>
  );
}

const styles = StyleSheet.create({
  answer: { gap: spacing.sm },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  inline: { marginBottom: 0 },
});
