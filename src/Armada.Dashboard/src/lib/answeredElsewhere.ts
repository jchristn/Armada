import { ApiError } from 'armada-ai-client';
import type { AlreadyAnsweredDetail } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/** Whether an answer was refused because what it was based on moved. Nothing was applied, and the question is asked anew. */
export function isOutOfDate(err: unknown): boolean {
  return err instanceof ApiError && err.status === 409 && (err.data as { code?: string } | null | undefined)?.code === 'Stale';
}

/** Who answered first, or what moved, when a refused answer or read says so (code AlreadyAnswered, DisputeDecided or Stale). */
export function answeredDetail(err: unknown): AlreadyAnsweredDetail | null {
  if (!(err instanceof ApiError) || err.status !== 409) return null;
  const data = err.data as AlreadyAnsweredDetail | null | undefined;
  return data && (data.code === 'AlreadyAnswered' || data.code === 'DisputeDecided' || (data.code === 'Stale' && !!data.moved)) && data.answeredUtc ? data : null;
}

/** Who answered an item and what, in one sentence. The time stands beside it. */
export function answeredElsewhereText(t: Translate, detail: AlreadyAnsweredDetail, ownUserId: string | null | undefined): string {
  if (detail.code === 'Stale') return t('Out of date, so nothing was applied. {{moved}}', { moved: detail.moved ? t(detail.moved) : '' });
  const answer = detail.answer ? t(detail.answer) : t('Answered');
  // No person is recorded: the server, or a credential that names no person, released it.
  if (detail.answeredByKind === 'Server') return t('Armada answered this, with no person recorded: {{answer}}', { answer });
  if (detail.answeredByUserId && detail.answeredByUserId === ownUserId) return t('You answered this on another device: {{answer}}', { answer });
  return t('{{name}} answered this: {{answer}}', { name: detail.answeredByName || t('Somebody else'), answer });
}
