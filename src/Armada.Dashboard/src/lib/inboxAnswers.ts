import type { InboxItem } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { APPROVAL_KINDS, INBOX_KINDS } from './inboxKinds';

// The one rule for the answers of a Needs You item: a client shows every option the item declares. The server's
// InboxKindCatalog says which those are; this file only has their words. Shared with the phone app and VS Code.

/** One option of an item, in words. */
export interface InboxItemAnswer {
  /** What is sent to the server. */
  option: string;
  label: string;
  /** What it does, or the question before it is sent. */
  question: string;
  /** Asked first on every client, because it starts or ends work. */
  asks: boolean;
  danger: boolean;
}

const WORDS: Record<string, Omit<InboxItemAnswer, 'option'>> = {
  retry_landing: { label: 'Retry Landing', question: 'Retry landing "{{title}}"?', asks: true, danger: false },
  restart: { label: 'Restart Mission', question: 'Restart mission "{{title}}"? This will reset the mission to Pending status.', asks: true, danger: false },
  cancel: { label: 'Cancel Mission', question: 'Cancel mission "{{title}}"? The mission will be set to Cancelled status but remains in the database. Use Purge to permanently remove it.', asks: true, danger: true },
  resume: { label: 'Resume the order', question: 'The order goes back to its schedule.', asks: false, danger: false },
  pause: { label: 'Pause the order', question: 'The order stops waking until someone resumes it.', asks: false, danger: false },
};

/**
 * Every option an item declares, less those the client offers in a way of its own. Decisions with a card of their own
 * (a request, a review, a dispute) and model alerts need more than a press and are left to that card. An option this
 * client has no words for is still offered, by its name.
 */
export function inboxAnswers(t: Translate, item: Pick<InboxItem, 'kind' | 'options' | 'entityName' | 'title'>, own: readonly string[] = []): InboxItemAnswer[] {
  if (APPROVAL_KINDS.has(item.kind) || item.kind === INBOX_KINDS.modelAlert) return [];
  const options = item.options?.length ? item.options : item.kind === INBOX_KINDS.wakeAttention ? ['resume', 'pause'] : [];
  const title = item.entityName || item.title;
  return options.filter((option) => !own.includes(option)).map((option) => {
    const words = Object.prototype.hasOwnProperty.call(WORDS, option) ? WORDS[option] : null;
    if (words) return { ...words, option, label: t(words.label), question: t(words.question, { title }) };
    const name = option.charAt(0).toUpperCase() + option.slice(1).replace(/_/g, ' ');
    return { option, label: name, question: `${name}: ${title}`, asks: true, danger: false };
  });
}
