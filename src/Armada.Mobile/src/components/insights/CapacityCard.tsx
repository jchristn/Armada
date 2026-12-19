import { getInsightsCapacity } from 'armada-ai-client';
import { allowanceAnswer } from '@dashboard/lib/insightAnswers';
import { insightTable, insightText, WINDOW_LABEL } from '@dashboard/lib/insights';
import { useLocale } from '../../i18n/LocaleContext';
import { useLoad } from '../../resource/useLoad';
import { Field } from '../resource/DetailParts';
import { AnswerText, InsightCard, MeasureField } from './InsightText';

/**
 * Where the allowance went in the last seven days, and every window that runs out before it starts again. How full each
 * window is now, with its bar, is in the accounts under this card.
 */
export function CapacityCard() {
  const { t } = useLocale();
  const { data, loading, error } = useLoad(() => getInsightsCapacity({ range: '7d', limit: 50 }), [], { live: ['usage.'], fallbackError: t('The numbers could not be read.') });
  const ending = (insightTable(data, 'allowance')?.rows ?? []).filter((row) => row.values.windowRunsOutIn && !row.values.windowRunsOutIn.unavailable);
  const answer = data ? allowanceAnswer(t, data, '7d') : null;
  return (
    <InsightCard title={t('Capacity, last 7 days')} loading={loading} error={error} testID="capacity-card">
      {data && answer ? (
        <>
          <AnswerText answer={answer} testID="capacity-answer" />
          {ending.length > 1 ? ending.map((row) => (
            <Field
              key={`${row.key}-${row.group}`}
              label={`${row.name ?? row.key}, ${t(WINDOW_LABEL[row.group ?? ''] ?? row.group ?? '')}`}
              value={t('{{used}} used. Runs out in {{time}} at this rate.', { used: insightText(t, row.values.allowanceUsed), time: insightText(t, row.values.windowRunsOutIn) })}
            />
          )) : null}
          <MeasureField report={data} id="seatTime" label={t('Seat time')} />
          <MeasureField report={data} id="capacityWait" label={t('Capacity wait')} />
        </>
      ) : null}
    </InsightCard>
  );
}
