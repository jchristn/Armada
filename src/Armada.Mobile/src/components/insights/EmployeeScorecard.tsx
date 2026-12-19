import { View } from 'react-native';
import { getInsightsDefinitions, getInsightsPeople } from 'armada-ai-client';
import { comparisonOf, INSIGHT_VERDICT_TEXT, insightSentence, insightTable, insightText } from '@dashboard/lib/insights';
import { useLocale } from '../../i18n/LocaleContext';
import { useLoad } from '../../resource/useLoad';
import { resourceStyles } from '../resource/styles';
import { Field } from '../resource/DetailParts';
import { AppText } from '../ui/AppText';
import { Disclosure } from '../ui/Disclosure';
import { InsightCard } from './InsightText';

/** What a person asks about an employee first. The rest is behind "More numbers". */
const FIRST = ['missionsFinished', 'firstPassRate', 'failureRate', 'attentionActs'];

/** An employee's last 30 days in numbers, the same as its row of Insights > People. No grade: the numbers carry their counts and intervals. */
export function EmployeeScorecard({ employeeId }: { employeeId: string }) {
  const { t } = useLocale();
  const { data, loading, error } = useLoad(async () => {
    const [report, definitions] = await Promise.all([getInsightsPeople({ range: '30d', employeeId, table: 'by_employee' }), getInsightsDefinitions()]);
    return { report, names: new Map(definitions.map((definition) => [definition.id, definition.name])) };
  }, [employeeId], { fallbackError: t('The numbers could not be read.') });
  const table = insightTable(data?.report, 'by_employee');
  const row = table?.rows.find((one) => one.key === employeeId);

  function field(id: string) {
    if (!data || !row) return null;
    const verdict = comparisonOf(data.report, id)?.verdict;
    const changed = verdict === 'Better' || verdict === 'Worse' ? t('{{verdict}} than the time before', { verdict: t(INSIGHT_VERDICT_TEXT[verdict]) }) : '';
    return <Field key={id} label={t(data.names.get(id) ?? id)} value={[insightText(t, row.values[id]), changed].filter(Boolean).join('. ')} testID={`scorecard-${id}`} />;
  }

  const more = table?.columns.filter((id) => !FIRST.includes(id)) ?? [];
  return (
    <InsightCard title={t('Scorecard, last 30 days')} loading={loading} error={error} testID="employee-scorecard">
      {data ? (row ? (
        <>
          {FIRST.filter((id) => table?.columns.includes(id)).map(field)}
          {more.length > 0 ? <View style={resourceStyles.pad}><Disclosure title={t('More numbers')} testID="scorecard-more">{more.map(field)}</Disclosure></View> : null}
        </>
      ) : <AppText variant="caption" muted style={[resourceStyles.pad, { marginTop: 12 }]}>{table?.note ? insightSentence(t, table.note) : t('No work is recorded for it in this time.')}</AppText>) : null}
    </InsightCard>
  );
}
