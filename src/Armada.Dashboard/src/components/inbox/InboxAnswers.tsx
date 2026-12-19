import { useState } from 'react';
import { answerInboxItem, apiErrorMessage } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { inboxItemTitle } from '../../lib/deploymentApprovalLabel';
import { inboxAnswers, type InboxItemAnswer } from '../../lib/inboxAnswers';
import ConfirmDialog from '../shared/ConfirmDialog';

interface InboxAnswersProps {
  item: InboxItem;
  /** Options the row already offers in a way of its own. */
  own?: readonly string[];
  onError: (message: string) => void;
  onAnswered: () => void;
  /** The answer was taken. Not called when it failed. */
  onSent?: (item: InboxItem) => void;
}

/** A button for every option an item declares. What starts or ends work is asked first. */
export default function InboxAnswers({ item, own, onError, onAnswered, onSent }: InboxAnswersProps) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [asking, setAsking] = useState<InboxItemAnswer | null>(null);
  const [busy, setBusy] = useState(false);
  const answers = item.id ? inboxAnswers(t, item, own) : [];
  if (answers.length === 0) return null;

  async function send(answer: InboxItemAnswer) {
    setAsking(null);
    setBusy(true);
    try {
      await answerInboxItem(item.id as string, { option: answer.option });
      onSent?.(item);
      pushToast('success', t('Answered "{{title}}".', { title: inboxItemTitle(t, item) }));
    } catch (err: unknown) {
      onError(apiErrorMessage(err, t('The answer could not be sent.')));
    }
    setBusy(false);
    onAnswered();
  }

  // The row opens its page on a click; a button or its question must not.
  return (
    <span style={{ display: 'contents' }} onClick={(e) => e.stopPropagation()}>
      {answers.map((answer) => (
        <button
          key={answer.option}
          type="button"
          className={`btn btn-sm${answer.danger ? ' btn-danger' : answer.option === 'resume' ? ' btn-primary' : ''}`}
          disabled={busy}
          onClick={() => (answer.asks ? setAsking(answer) : void send(answer))}
          title={answer.question}
        >
          {answer.label}
        </button>
      ))}
      <ConfirmDialog
        open={asking !== null}
        title={asking?.label}
        message={asking?.question ?? ''}
        confirmLabel={asking?.label}
        cancelLabel={t('Keep it')}
        danger={asking?.danger}
        onCancel={() => setAsking(null)}
        onConfirm={() => { if (asking) void send(asking); }}
      />
    </span>
  );
}
