import { useState } from 'react';
import { answerInboxItem, apiErrorMessage } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { inboxItemTitle } from '../../lib/deploymentApprovalLabel';
import { inboxAnswers, type InboxItemAnswer } from '../../lib/inboxAnswers';
import { INBOX_KINDS } from '../../lib/inboxKinds';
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
  // A list that reloads behind the question may hold a newer result: what was on screen when they clicked counts.
  const [asking, setAsking] = useState<{ answer: InboxItemAnswer; seenUtc?: string | null } | null>(null);
  const [busy, setBusy] = useState(false);
  const answers = item.id ? inboxAnswers(t, item, own) : [];
  if (answers.length === 0) return null;

  async function send(answer: InboxItemAnswer, seenUtc?: string | null) {
    setAsking(null);
    setBusy(true);
    try {
      await answerInboxItem(item.id as string, { option: answer.option, ...(item.kind === INBOX_KINDS.review ? { seenUtc } : {}), ...(item.argumentsBasis ? { argumentsBasis: item.argumentsBasis } : {}) });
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
          onClick={() => (answer.asks ? setAsking({ answer, seenUtc: item.waitingSinceUtc }) : void send(answer, item.waitingSinceUtc))}
          title={answer.question}
        >
          {answer.label}
        </button>
      ))}
      <ConfirmDialog
        open={asking !== null}
        title={asking?.answer.label}
        message={asking?.answer.question ?? ''}
        confirmLabel={asking?.answer.label}
        cancelLabel={t('Keep it')}
        danger={asking?.answer.danger}
        onCancel={() => setAsking(null)}
        onConfirm={() => { if (asking) void send(asking.answer, asking.seenUtc); }}
      />
    </span>
  );
}
