import { useState } from 'react';
import { View } from 'react-native';
import { exportInsights, exportInsightsJson, getInsightsCost } from 'armada-ai-client';
import { INSIGHT_RANGES, insightRowName, insightSentence, insightTable, insightText } from '@dashboard/lib/insights';
import { useRouter, type Href } from 'expo-router';
import { useLocale } from '../../i18n/LocaleContext';
import { employeePath } from '../../navigation/hubLinks';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText, useLoad } from '../../resource/useLoad';
import { exportTimestamp, shareTextFile } from '../../screens/activity/exportFile';
import { resourceStyles } from '../resource/styles';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { ListRow } from '../ui/ListRow';
import { SegmentedControl } from '../ui/SegmentedControl';
import { InsightCard } from './InsightText';

/** Employees shown before "Show all". */
const FIRST_ROWS = 8;
const RANGES = INSIGHT_RANGES.filter((range) => range.key === '7d' || range.key === '30d');

/**
 * Tokens and API-equivalent cost by employee. It counts whole days, so it has a range of its own rather than the hours above
 * it. Tokens without a known price are said beside the cost, never counted as free.
 */
export function UsageByEmployee() {
  const { t } = useLocale();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const [range, setRange] = useState('7d');
  const [all, setAll] = useState(false);
  const [sharing, setSharing] = useState(false);
  const query = { range, table: 'by_employee', limit: 500 };
  const { data, loading, error } = useLoad(() => getInsightsCost(query), [range], { fallbackError: t('The numbers could not be read.') });
  const table = insightTable(data, 'by_employee');
  const rows = (table?.rows ?? []).filter((row) => (row.values.tokens?.value ?? 0) > 0);

  async function share(json: boolean) {
    setSharing(true);
    try {
      const name = `armada-usage-by-employee-${exportTimestamp()}`;
      if (json) await shareTextFile(`${name}.json`, JSON.stringify(await exportInsightsJson('Cost', query), null, 2), 'application/json');
      else await shareTextFile(`${name}.csv`, await exportInsights('Cost', query), 'text/csv');
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('Export failed.')));
    } finally {
      setSharing(false);
    }
  }

  return (
    <View>
      <View style={resourceStyles.pad}>
        <SegmentedControl label={t('Time range of usage by employee')} value={range} onChange={(next) => { setRange(next); setAll(false); }} options={RANGES.map((one) => ({ value: one.key, label: t(one.label), testID: `employee-usage-${one.key}` }))} />
      </View>
      <InsightCard title={t('Usage by employee')} loading={loading} error={error} testID="usage-by-employee">
        {data && table ? (rows.length === 0
          ? <AppText variant="caption" muted style={[resourceStyles.pad, { marginTop: 12 }]}>{table.note ? insightSentence(t, table.note) : t('No tokens were recorded in this time.')}</AppText>
          : (
            <View>
              {(all ? rows : rows.slice(0, FIRST_ROWS)).map((row) => {
                const cost = row.values.cost;
                const priced = cost && !cost.unavailable ? t('{{cost}} API-equivalent cost', { cost: insightText(t, cost) }) : t('No known price');
                const left = cost && !cost.unavailable && (row.values.unpricedTokens?.value ?? 0) > 0 ? t('{{tokens}} tokens have no known price', { tokens: insightText(t, row.values.unpricedTokens) }) : '';
                return (
                  <ListRow
                    key={row.key}
                    title={insightRowName(t, table, row)}
                    subtitle={[t('{{tokens}} tokens', { tokens: insightText(t, row.values.tokens) }), priced, left].filter(Boolean).join(', ')}
                    onPress={row.key.startsWith('emp_') ? () => router.push(employeePath(row.key) as Href) : undefined}
                    testID={`usage-employee-${row.key}`}
                  />
                );
              })}
              {!all && rows.length > FIRST_ROWS ? <Button label={t('Show all')} variant="ghost" onPress={() => setAll(true)} testID="usage-employee-all" /> : null}
              {table.note ? <AppText variant="caption" muted style={resourceStyles.pad}>{insightSentence(t, table.note)}</AppText> : null}
              <Button label={t('Share as CSV')} icon="share-outline" variant="ghost" busy={sharing} onPress={() => void share(false)} testID="usage-employee-share" />
              <Button label={t('Share as JSON')} icon="share-outline" variant="ghost" disabled={sharing} onPress={() => void share(true)} testID="usage-employee-share-json" />
            </View>
          )) : null}
      </InsightCard>
    </View>
  );
}
