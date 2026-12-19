import { useRouter, type Href } from 'expo-router';
import { View } from 'react-native';
import type { InsightsReport } from 'armada-ai-client/types/models';
import { strugglingAnswer } from '@dashboard/lib/insightAnswers';
import { hasData, insightShort, insightTable } from '@dashboard/lib/insights';
import { useLocale } from '../../i18n/LocaleContext';
import type { LoadState } from '../../resource/useLoad';
import { ListRow } from '../ui/ListRow';
import { AnswerText, InsightCard, MeasureField } from './InsightText';

/** Pure: what each employee's reviewed work came to, as a short text by employee id. One with nothing reviewed has none. */
export function firstPassByEmployee(t: (text: string, params?: Record<string, string | number | null | undefined>) => string, report: InsightsReport | null): Map<string, string> {
  const shown = new Map<string, string>();
  for (const row of (report ? insightTable(report, 'by_employee')?.rows : null) ?? []) {
    const value = row.values.firstPassRate;
    const rate = hasData(value) ? insightShort(t, value) : null;
    if (rate) shown.set(row.key, t('{{rate}} passed the first review', { rate }));
  }
  return shown;
}

/** The last seven days of the organization above its chart: whether somebody stands out, and the three numbers it rests on. */
export function OrganizationHealth({ insights }: { insights: Pick<LoadState<InsightsReport>, 'data' | 'loading' | 'error'> }) {
  const { t } = useLocale();
  const router = useRouter();
  const { data: report, loading, error } = insights;
  const answer = report ? strugglingAnswer(t, report, '7d') : null;
  const employee = answer?.links.find((link) => link.to.startsWith('/employees/'));
  return (
    <InsightCard title={t('Health, last 7 days')} loading={loading} error={error} testID="org-health">
      {report && answer ? (
        <View>
          {employee
            ? <ListRow icon="alert-circle-outline" title={answer.answer} subtitle={answer.evidence.join(' ')} onPress={() => router.push(employee.to as Href)} testID="org-health-answer" />
            : <AnswerText answer={{ answer: answer.answer, evidence: [] }} testID="org-health-answer" />}
          <MeasureField report={report} id="changesLanded" label={t('Changes landed')} />
          <MeasureField report={report} id="firstPassRate" label={t('First-pass rate')} />
          <MeasureField report={report} id="failureRate" label={t('Failure rate')} />
        </View>
      ) : null}
    </InsightCard>
  );
}

