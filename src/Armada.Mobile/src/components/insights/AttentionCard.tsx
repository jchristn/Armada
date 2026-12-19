import { useRouter, type Href } from 'expo-router';
import { useEffect, useRef } from 'react';
import { getInsightsAttention } from 'armada-ai-client';
import { attentionAnswer, oldestItem, waitingAnswer } from '@dashboard/lib/insightAnswers';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useLoad } from '../../resource/useLoad';
import { ListRow } from '../ui/ListRow';
import { AnswerText, InsightCard } from './InsightText';

const RANGE = '7d';

/**
 * How much of a person's time the last seven days took against the seven before, and the item that has waited the longest.
 * Tapping the item opens it alone at the top of Needs You. The numbers are read again when the list changes or the screen is
 * pulled; until they are, the item they were read for stays away rather than beside another item's time.
 */
export function AttentionCard({ refreshToken = 0, showEmpty = true, testID = 'attention-card' }: { refreshToken?: number; /** Say it when nothing waits. Needs You says that itself. */ showEmpty?: boolean; testID?: string }) {
  const { t } = useLocale();
  const router = useRouter();
  const { items, loaded } = useApprovals();
  const oldest = oldestItem(items);
  const oldestId = oldest ? oldest.id ?? oldest.entityId : null;
  const key = `${oldestId ?? ''}|${items.length}`;
  const { data, loading, error, reload } = useLoad(async () => ({ key, report: await getInsightsAttention({ range: RANGE, table: 'trend' }) }), [key], { fallbackError: t('The numbers could not be read.') });
  const first = useRef(refreshToken);
  useEffect(() => { if (refreshToken !== first.current) { first.current = refreshToken; void reload(); } }, [refreshToken, reload]);

  const report = data?.report;
  const waiting = report && loaded && data.key === key && (showEmpty || items.length > 0) ? waitingAnswer(t, report, items) : null;
  const spent = report ? attentionAnswer(t, report, RANGE) : null;
  return (
    <InsightCard title={t('Your attention, last 7 days')} loading={loading} error={error} testID={testID}>
      {spent ? (
        <>
          <AnswerText answer={{ answer: spent.answer, evidence: spent.evidence.slice(0, 1) }} testID={`${testID}-spent`} />
          {waiting ? (
            <ListRow
              title={waiting.answer}
              subtitle={waiting.evidence.join(' ') || null}
              onPress={items.length > 0 ? () => router.push((oldestId ? `/inbox?item=${encodeURIComponent(oldestId)}` : '/inbox') as Href) : undefined}
              accessibilityHint={oldestId ? t('Open the item that has waited the longest') : undefined}
              testID={`${testID}-oldest`}
            />
          ) : null}
        </>
      ) : null}
    </InsightCard>
  );
}
