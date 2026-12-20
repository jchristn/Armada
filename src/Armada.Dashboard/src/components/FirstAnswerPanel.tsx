import type { FormEvent, ReactNode } from 'react';
import { useLocale } from '../context/LocaleContext';
import type { FirstAnswer } from '../lib/useFirstAnswer';
import { SETUP_TOOLTIPS } from '../lib/setupWizard';
import Markdown from './shared/Markdown';

interface FirstAnswerPanelProps {
  executive: string;
  vesselName: string;
  /** The person chose No Repository Yet: the executive is asked without a vessel. */
  withoutRepository?: boolean;
  question: string;
  onQuestionChange: (question: string) => void;
  answer: FirstAnswer;
  /** Why no agent can answer yet, in place of the general advice. */
  note: ReactNode;
  /** A vessel and a captain are chosen. */
  ready: boolean;
  onAsk: (event?: FormEvent) => void;
  onChooseCaptain: () => void;
  onOpenConversation: () => void;
  onOpenVessel: () => void;
  onFinish: () => void;
}

/** The last step of the setup wizard: ask the built-in executive about the vessel, wait, and read its answer. */
export default function FirstAnswerPanel({ executive, vesselName, withoutRepository = false, question, onQuestionChange, answer, note, ready, onAsk, onChooseCaptain, onOpenConversation, onOpenVessel, onFinish }: FirstAnswerPanelProps) {
  const { t } = useLocale();
  const { state } = answer;
  const running = state === 'asking' || state === 'waiting';
  const openConversation = answer.conversationId && (
    <button type="button" className={`btn${state === 'answered' ? ' btn-primary' : ''}`} onClick={onOpenConversation} title={t('Close the wizard and open this conversation, where you can ask more.')}>
      {state === 'answered' ? t('Keep Talking') : t('Open Conversation')}
    </button>
  );

  return (
    <form onSubmit={onAsk} className="wizard-step-form">
      <h2 className="wizard-step-heading">{t('Ask your first question')}</h2>
      <p className="wizard-text">
        {withoutRepository
          ? t('{{executive}} is your executive: the agent you talk to. It answers your questions, and it asks you before it changes anything.', { executive })
          : t('{{executive}} is your executive: the agent you talk to. It reads the repository and answers. It asks you before it changes anything.', { executive })}
      </p>

      <div className="wizard-context-strip" title={t('The vessel your question is about.')}>
        <span>{t('Vessel')}</span>
        <strong>{vesselName}</strong>
      </div>

      <div className="form-group">
        <label htmlFor="wizard-question" title={t(SETUP_TOOLTIPS.question)}>{t('Your question')}</label>
        <textarea id="wizard-question" rows={4} title={t(SETUP_TOOLTIPS.question)} value={question} readOnly={running} onChange={(event) => onQuestionChange(event.target.value)} />
      </div>

      {note}

      <div aria-live="polite">
        {running && (
          <div className="wizard-result wizard-result-info" role="status">
            {answer.needsPermission
              ? t('The agent waits for your permission. Open the conversation to allow or refuse what it wants to do.')
              : answer.waitDetail || (answer.slow
                ? t('This takes longer than usual. You do not have to wait: close the wizard, and the answer will be in the conversation.')
                : withoutRepository
                  ? t('{{executive}} is thinking about your question. The first answer can take a minute or two.', { executive })
                  : t('{{executive}} is reading the repository. The first answer can take a minute or two.', { executive }))}
          </div>
        )}
        {state === 'failed' && !note && (
          <div className="wizard-result wizard-result-error" role="alert">
            <strong>{t('No answer this time.')}</strong>{' '}
            {answer.error && <span>{answer.error} </span>}
            {t('Try again, or choose another captain. If the agent is not signed in, sign in to it first on the computer that runs it.')}
          </div>
        )}
        {answer.text && (
          <section className="wizard-answer" aria-label={t('Answer from {{executive}}', { executive })}>
            <h3>{executive}</h3>
            <Markdown>{answer.text}</Markdown>
          </section>
        )}
        {state === 'answered' && (
          <p className="wizard-text">
            {withoutRepository
              ? t('Setup is done. You can keep talking, and add a repository under Vessels when you have one.')
              : t('Setup is done. You can keep talking, or look at your repository.')}
          </p>
        )}
      </div>

      <div className="wizard-inline-actions">
        {state !== 'answered' && (
          <button type="submit" className="btn btn-primary" disabled={!ready || running} title={ready ? t('Send the question. Nothing in the repository changes.') : t('Choose a vessel and a captain first.')}>
            {running ? t('Waiting for the answer...') : state === 'failed' ? t('Try Again') : t('Ask')}
          </button>
        )}
        {openConversation}
        {state === 'failed' && <button type="button" className="btn" onClick={onChooseCaptain} title={t('Go back to the captain step.')}>{t('Choose Another Captain')}</button>}
        {state === 'answered' && (
          <>
            {!withoutRepository && <button type="button" className="btn" onClick={onOpenVessel} title={t('Close the wizard and open the checklist that prepares this repository for work.')}>{t('Prepare Repository')}</button>}
            <button type="button" className="btn" onClick={onFinish} title={t('Close the wizard.')}>{t('Finish')}</button>
          </>
        )}
      </div>
    </form>
  );
}
