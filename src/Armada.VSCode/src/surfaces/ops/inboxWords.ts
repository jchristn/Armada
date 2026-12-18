import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxItemDetail, inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { t, tf } from '../../i18n';

const translate = (text: string, params?: Record<string, string | number | null | undefined>) => (params ? tf(text, params) : t(text));

/** Title of a Needs You item in VS Code's language. */
export function inboxTitle(item: InboxItem): string {
  return inboxItemTitle(translate, item);
}

/** Detail of a Needs You item in VS Code's language. */
export function inboxDetail(item: InboxItem): string {
  return inboxItemDetail(translate, item);
}
