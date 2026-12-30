import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { Keyboard, Pressable, StyleSheet, View, type Text, type TextInput } from 'react-native';
import { answerConversationQuestions, apiErrorMessage, dismissConversationQuestions } from 'armada-ai-client';
import type { ConversationMessage, ConversationQuestion, ConversationQuestionAnswerResult, ConversationQuestionSet } from 'armada-ai-client/types/models';
import {
  ANSWER_TEXT_LIMIT, answersOf, draftsFor, isAnswered, isMultiple, isOpenSet, isQuestionClosedError, pickChoice, questionChoices, questionOutcome, QUESTION_STATE_TEXT, readQuestionSet,
  type QuestionDraft,
} from '@dashboard/lib/conversationQuestions';
import { useLocale } from '../../i18n/LocaleContext';
import { announce, focusElement } from '../../lib/accessibility';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { Icon } from '../ui/Icon';
import { StatusBadge, type StatusTone } from '../ui/StatusBadge';
import { TextField } from '../ui/TextField';

/** The text field a person types an answer in, which the transcript keeps in view. */
export type QuestionTextField = Pick<TextInput, 'measureInWindow'>;

export interface QuestionCardProps {
  message: ConversationMessage;
  set: ConversationQuestionSet;
  /** Who asks. */
  askedBy?: string | null;
  /** The signed-in person. */
  me?: string | null;
  highlighted?: boolean;
  /** The set changed here. `result` says what the answer started. */
  onChanged?: (set: ConversationQuestionSet, result?: ConversationQuestionAnswerResult) => void;
  /** The person fills in the card of this set: in this text field, or with a tap (null). */
  onEdit?: (field: QuestionTextField | null, setId: string) => void;
}

// What is filled in is kept until the questions close, because the list drops cards that are far off the screen.
const keptDrafts = new Map<string, QuestionDraft[]>();

const STATE_TONES: Record<string, StatusTone> = { Open: 'warning', Answered: 'success' };

/**
 * The questions an executive asks in a conversation (the dashboard's AskQuestionCard): a form while they wait, then what
 * was answered. The recommended option is marked and never chosen for the person.
 */
export function QuestionCard({ message, set, askedBy, me, highlighted, onChanged, onEdit }: QuestionCardProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const open = isOpenSet(set);
  const [notice, setNotice] = useState('');
  const titleRef = useRef<Text>(null);
  const outcomeRef = useRef<Text>(null);
  const wasOpenRef = useRef(open);
  const filledInRef = useRef(false);

  // A link points here: the screen reader starts at the card.
  useEffect(() => { if (highlighted) focusElement(titleRef); }, [highlighted]);

  // The form goes away under whoever sent it or was filling it in: the screen reader goes on at what became of it.
  useLayoutEffect(() => {
    if (open || !wasOpenRef.current) return;
    wasOpenRef.current = false;
    if (filledInRef.current) focusElement(outcomeRef);
  }, [open]);

  useEffect(() => { if (!open) keptDrafts.delete(set.id); }, [open, set.id]);

  function edit(field: QuestionTextField | null) {
    filledInRef.current = true;
    onEdit?.(field, set.id);
  }

  return (
    <View testID={`questions-${set.id}`} style={[styles.card, { backgroundColor: colors.surface, borderColor: highlighted ? colors.primary : open ? colors.warning : colors.border }]}>
      <View style={styles.header}>
        <Icon name="help-circle-outline" size={20} color={open ? 'warning' : 'textMuted'} />
        <AppText ref={titleRef} variant="label" accessibilityRole="header" style={styles.shrink}>{askedBy ? t('Questions from {{name}}', { name: askedBy }) : t('Question')}</AppText>
        <StatusBadge label={t(QUESTION_STATE_TEXT[set.state] ?? set.state)} tone={STATE_TONES[set.state] ?? 'cancelled'} />
      </View>
      {open ? (
        <QuestionForm message={message} set={set} me={me} onChanged={onChanged} onEdit={edit} onNotice={setNotice} />
      ) : (
        <>
          <AppText ref={outcomeRef} variant="caption" muted testID={`questions-outcome-${set.id}`}>{[notice, questionOutcome(t, set, me)].filter(Boolean).join(' ')}</AppText>
          <QuestionAnswers set={set} />
        </>
      )}
    </View>
  );
}

interface QuestionFormProps extends Pick<QuestionCardProps, 'message' | 'set' | 'me' | 'onChanged'> {
  onEdit: (field: QuestionTextField | null) => void;
  /** Shown above the outcome when the questions were closed by somebody else first. */
  onNotice: (notice: string) => void;
}

function QuestionForm({ message, set, me, onChanged, onEdit, onNotice }: QuestionFormProps) {
  const { t } = useLocale();
  const [drafts, setDrafts] = useState(() => draftsFor(set, keptDrafts.get(set.id)));
  const [busy, setBusy] = useState<'answer' | 'dismiss' | null>(null);
  const [error, setError] = useState('');
  const total = set.questions.length;
  const done = drafts.filter(isAnswered).length;
  const ready = done === total;

  function change(index: number, draft: QuestionDraft) {
    const next = drafts.map((other, i) => (i === index ? draft : other));
    setDrafts(next);
    keptDrafts.set(set.id, next);
  }

  async function run(action: 'answer' | 'dismiss') {
    if (busy || (action === 'answer' && !ready)) return;
    Keyboard.dismiss();
    onEdit(null);
    setBusy(action);
    setError('');
    try {
      if (action === 'dismiss') onChanged?.(await dismissConversationQuestions(set.conversationId, set.id));
      else {
        const result = await answerConversationQuestions(set.conversationId, set.id, answersOf(drafts));
        onChanged?.(result.questionSet, result);
      }
    } catch (err: unknown) {
      // Closed first by somebody else or on another device: show what became of the questions.
      const closed = isQuestionClosedError(err) ? await readQuestionSet(message, set.id).catch(() => null) : null;
      if (closed && !isOpenSet(closed)) {
        // The person's own request can have arrived although its response was lost; then nothing needs saying.
        const own = !!me && closed.closedByUserId === me && closed.state === (action === 'answer' ? 'Answered' : 'Dismissed');
        if (!own) onNotice(t('Nothing was sent, because the questions were already closed.'));
        onChanged?.(closed);
      } else {
        const text = apiErrorMessage(err, action === 'answer' ? t('The answer was not saved. Try again.') : t('The questions could not be dismissed. Try again.'));
        setError(text);
        announce(text);
      }
    } finally {
      setBusy(null);
    }
  }

  return (
    <View style={styles.form}>
      {set.questions.map((question, index) => (
        <QuestionField key={index} testID={`question-${set.id}-${index + 1}`} question={question} draft={drafts[index]} disabled={!!busy} onChange={(draft) => change(index, draft)} onEdit={onEdit} />
      ))}
      {error ? <AppText color="danger" accessibilityRole="alert" testID={`questions-error-${set.id}`}>{error}</AppText> : null}
      {total > 1 ? <AppText variant="caption" muted accessibilityLiveRegion="polite" testID={`questions-progress-${set.id}`}>{t('{{done}} of {{total}} questions answered', { done, total })}</AppText> : null}
      <View style={styles.actions}>
        <Button
          label={t('Dismiss')}
          variant="secondary"
          accessibilityHint={t('Close these questions without an answer. The executive goes on when you write to it.')}
          onPress={() => void run('dismiss')}
          disabled={!!busy}
          busy={busy === 'dismiss'}
          testID={`questions-dismiss-${set.id}`}
          style={styles.noMargin}
        />
        <Button label={busy === 'answer' ? t('Sending...') : t('Send the answer')} onPress={() => void run('answer')} disabled={!!busy || !ready} busy={busy === 'answer'} testID={`questions-send-${set.id}`} style={styles.noMargin} />
      </View>
    </View>
  );
}

function QuestionTitle({ question }: { question: ConversationQuestion }) {
  return (
    <>
      {question.header ? <AppText variant="caption" muted>{question.header}</AppText> : null}
      <AppText variant="body" style={styles.bold} selectable>{question.question}</AppText>
    </>
  );
}

interface QuestionFieldProps {
  question: ConversationQuestion;
  draft: QuestionDraft;
  disabled: boolean;
  onChange: (draft: QuestionDraft) => void;
  onEdit: (field: QuestionTextField | null) => void;
  testID: string;
}

function QuestionField({ question, draft, disabled, onChange, onEdit, testID }: QuestionFieldProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const inputRef = useRef<TextInput>(null);
  const choices = questionChoices(t, question);
  const multiple = isMultiple(question);
  const hint = multiple ? t('Choose one or more') : t('Choose one');
  const textLabel = choices.length > 0 ? t('Other: answer in your own words, or add to your choice') : t('Your answer');

  function choose(next: QuestionDraft) {
    onEdit(null);
    onChange(next);
  }

  return (
    <View style={styles.question} testID={testID}>
      <QuestionTitle question={question} />
      {choices.length > 0 ? (
        <>
          <AppText variant="caption" muted>{hint}</AppText>
          <View accessibilityRole={multiple ? undefined : 'radiogroup'} accessibilityLabel={`${question.question} ${hint}`} style={styles.options}>
            {choices.map((choice) => {
              const checked = draft.choices.includes(choice.number);
              return (
                <Pressable
                  key={choice.number}
                  accessibilityRole={multiple ? 'checkbox' : 'radio'}
                  accessibilityLabel={[choice.label, choice.recommended ? t('Recommended') : null, choice.detail].filter(Boolean).join(', ')}
                  accessibilityState={{ checked, disabled }}
                  disabled={disabled}
                  onPress={() => choose(pickChoice(question, draft, choice.number))}
                  style={({ pressed }) => [styles.option, { borderColor: checked ? colors.primary : colors.control, opacity: disabled ? 0.55 : pressed ? 0.75 : 1 }]}
                  testID={`${testID}-option-${choice.number}`}
                >
                  <Icon name={multiple ? (checked ? 'checkbox' : 'square-outline') : checked ? 'radio-button-on' : 'radio-button-off'} color={checked ? 'primary' : 'textMuted'} />
                  <View style={styles.optionText}>
                    <View style={styles.optionHead}>
                      <AppText variant="label" style={styles.shrink}>{choice.label}</AppText>
                      {choice.recommended ? <StatusBadge label={t('Recommended')} tone="success" /> : null}
                    </View>
                    {choice.detail ? <AppText variant="caption" muted>{choice.detail}</AppText> : null}
                  </View>
                </Pressable>
              );
            })}
          </View>
        </>
      ) : null}
      {!multiple && draft.choices.length > 0 ? <Button label={t('Clear the choice')} variant="ghost" onPress={() => choose({ ...draft, choices: [] })} disabled={disabled} testID={`${testID}-clear`} style={styles.noMargin} /> : null}
      <TextField
        ref={inputRef}
        label={textLabel}
        accessibilityLabel={`${question.question} ${textLabel}`}
        value={draft.text}
        onChangeText={(text) => onChange({ ...draft, text })}
        onFocus={() => onEdit(inputRef.current)}
        onBlur={() => onEdit(null)}
        editable={!disabled}
        multiline
        maxLength={ANSWER_TEXT_LIMIT}
        testID={`${testID}-text`}
      />
    </View>
  );
}

/** The questions with the chosen answers, or with all their options when nobody answered. */
function QuestionAnswers({ set }: { set: ConversationQuestionSet }) {
  const { t } = useLocale();
  return (
    <View style={styles.form} testID={`questions-answers-${set.id}`}>
      {set.questions.map((question, index) => {
        const answer = set.answers?.find((entry) => entry.question === index + 1);
        const choices = questionChoices(t, question).filter((choice) => !answer || answer.choices?.includes(choice.number));
        return (
          <View key={index} style={styles.answer}>
            <QuestionTitle question={question} />
            {choices.map((choice) => (
              <View key={choice.number} style={styles.answerRow}>
                <Icon name={answer ? 'checkmark' : 'ellipse-outline'} size={16} color={answer ? 'success' : 'textMuted'} />
                <AppText muted={!answer} style={styles.shrink} selectable>{choice.label}</AppText>
              </View>
            ))}
            {answer?.text ? <AppText selectable>{answer.text}</AppText> : null}
          </View>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  card: { borderWidth: 1, borderLeftWidth: 4, borderRadius: radius.md, padding: spacing.md, gap: spacing.sm },
  header: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  shrink: { flexShrink: 1 },
  bold: { fontWeight: '600' },
  form: { gap: spacing.md },
  question: { gap: spacing.xs },
  options: { gap: spacing.sm, marginVertical: spacing.xs },
  option: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, minHeight: MIN_TOUCH, borderWidth: 1, borderRadius: radius.md, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
  optionText: { flex: 1, gap: 2 },
  optionHead: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  actions: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'flex-end', gap: spacing.sm },
  noMargin: { marginBottom: 0 },
  answer: { gap: spacing.xs },
  answerRow: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
});
