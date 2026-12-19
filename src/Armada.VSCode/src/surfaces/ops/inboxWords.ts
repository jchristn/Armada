import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxItemDetail, inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { freezeSentence } from '@dashboard/lib/feedbackWords';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { t, tf } from '../../i18n';

/** The extension's translation in the form the dashboard's shared words take. */
export const translate = (text: string, params?: Record<string, string | number | null | undefined>) => (params ? tf(text, params) : t(text));

/** Title of a Needs You item in VS Code's language. */
export function inboxTitle(item: InboxItem): string {
  return inboxItemTitle(translate, item);
}

/** Detail of a Needs You item in VS Code's language. */
export function inboxDetail(item: InboxItem): string {
  // A guard by its plain words and figures, not by its name in the server.
  if (item.kind === INBOX_KINDS.guardFreeze || item.kind === INBOX_KINDS.lineageRenewal) return freezeSentence(translate, item);
  return inboxItemDetail(translate, item);
}
