import { ApiError } from 'armada-ai-client';
import type { AlreadyAnsweredDetail } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/** Who answered first, when a refused answer or read says so (code AlreadyAnswered or DisputeDecided). */
export function answeredDetail(err: unknown): AlreadyAnsweredDetail | null {
  if (!(err instanceof ApiError) || err.status !== 409) return null;
  const data = err.data as AlreadyAnsweredDetail | null | undefined;
  return data && (data.code === 'AlreadyAnswered' || data.code === 'DisputeDecided') && data.answeredUtc ? data : null;
}

/** Who answered an item and what, in one sentence. The time stands beside it. */
export function answeredElsewhereText(t: Translate, detail: AlreadyAnsweredDetail, ownUserId: string | null | undefined): string {
  const answer = detail.answer ? t(detail.answer) : t('Answered');
  if (detail.answeredByUserId && detail.answeredByUserId === ownUserId) return t('You answered this on another device: {{answer}}', { answer });
  return t('{{name}} answered this: {{answer}}', { name: detail.answeredByName || t('Somebody else'), answer });
}
