import { useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { answerInboxItem, apiErrorMessage } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { INBOX_KINDS } from '../../lib/inboxKinds';
import { lineageHref } from '../../lib/lineages';
import ConfirmDialog from '../shared/ConfirmDialog';
import '../feedback/Feedback.css';

/** What the items of a group are, with their number. */
const GROUP_TEXT: Record<string, string> = {
  [INBOX_KINDS.failed]: '{count, plural, one {# failed mission} other {# failed missions}} of one piece of work',
  [INBOX_KINDS.landingFailed]: '{count, plural, one {# failed landing} other {# failed landings}} of one piece of work',
  [INBOX_KINDS.escalation]: '{count, plural, one {# question} other {# questions}} about one piece of work',
  [INBOX_KINDS.dispute]: '{count, plural, one {# dispute} other {# disputes}} about one piece of work',
  [INBOX_KINDS.askProposal]: '{count, plural, one {# request} other {# requests}} from one piece of work',
};
const OTHER_TEXT = '{count, plural, one {# item} other {# items}} of one piece of work';

/** The answers a whole group can take at once, with their button. */
const ANSWER_TEXT: Record<string, string> = { restart: 'Restart all', retry_landing: 'Retry all landings' };

/** The answer that all these items take together, or undefined. */
export function sharedAnswer(items: InboxItem[]): string | undefined {
  const option = items[0]?.options?.find((name) => name in ANSWER_TEXT);
  return option && items.every((item) => item.groupAnswer && item.options?.includes(option)) ? option : undefined;
}

/** The button that gives several items one answer, after a question. Says which of them refused it, and why. */
export function AnswerAllButton({ items, onSent, onChanged }: { items: InboxItem[]; onSent: (item: InboxItem) => void; onChanged: () => void }) {
  const { t } = useLocale();
  const [asking, setAsking] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const option = sharedAnswer(items);

  async function answerAll() {
    setAsking(false);
    setBusy(true);
    setError('');
    const failures: string[] = [];
    // One after another: each starts work, and the first refusal usually explains the rest.
    for (const item of items) {
      if (!item.id) continue;
      try {
        await answerInboxItem(item.id, { option: option! });
        onSent(item);
      } catch (err: unknown) {
        failures.push(apiErrorMessage(err, t('The answer was not saved. Try again.')));
      }
    }
    setBusy(false);
    if (failures.length > 0) setError(t('{{failed}} of {{count}} were not answered. {{reason}}', { failed: failures.length, count: items.length, reason: failures[0] }));
    onChanged();
  }

  return (
    <>
      {option && <button type="button" className="btn btn-sm btn-primary" disabled={busy} onClick={() => setAsking(true)}>{busy ? t('Working...') : t(ANSWER_TEXT[option])}</button>}
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {option && <ConfirmDialog open={asking} title={t(ANSWER_TEXT[option])} message={t('This answers all {{count}} at once.', { count: items.length })} confirmLabel={t(ANSWER_TEXT[option])} onCancel={() => setAsking(false)} onConfirm={() => void answerAll()} />}
    </>
  );
}

interface InboxGroupProps {
  items: InboxItem[];
  /** Open from the start, for items that wait for a decision or the one a link points at. */
  open: boolean;
  /** One of the items took the answer. */
  onSent: (item: InboxItem) => void;
  onChanged: () => void;
  children: ReactNode;
}

/** Items of one kind from one piece of work, under one line, with an answer for all of them where the kind takes one. */
export default function InboxGroup({ items, open, onSent, onChanged, children }: InboxGroupProps) {
  const { t } = useLocale();
  const [first] = items;

  return (
    <details className="inbox-group" open={open}>
      <summary>{t(GROUP_TEXT[first.kind] ?? OTHER_TEXT, { count: items.length })}</summary>
      <div className="inbox-group-tools">
        {first.lineageId && <Link to={lineageHref(first.lineageId)}>{t('Everything this piece of work caused')}</Link>}
        <AnswerAllButton items={items} onSent={onSent} onChanged={onChanged} />
      </div>
      <div className="inbox-group-items">{children}</div>
    </details>
  );
}
