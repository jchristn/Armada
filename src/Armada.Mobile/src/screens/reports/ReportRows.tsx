import { useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { enumerateReports } from 'armada-ai-client';
import type { Report, ReportKind } from 'armada-ai-client/types/models';
import { healthWord } from '@dashboard/lib/executiveRecords';
import { REPORT_KIND_TEXT } from '@dashboard/lib/reports';
import { FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { SelectField } from '../../components/ui/SelectSheet';
import { useLocale } from '../../i18n/LocaleContext';
import { reportsPath } from '../../navigation/hubLinks';
import { usePagedLoad } from '../activity/usePagedLoad';
import { View } from 'react-native';

/** One report in a list: its title, what it is and who wrote it, and how that area stands. */
export function ReportRow({ report, showEmployee = false }: { report: Pick<Report, 'id' | 'employeeId' | 'employeeName' | 'title' | 'kind' | 'health' | 'createdUtc'>; showEmployee?: boolean }) {
  const { t, formatRelativeTime } = useLocale();
  const router = useRouter();
  const health = healthWord(report.health);
  return (
    <ResourceRow
      title={report.title}
      subtitle={[t(REPORT_KIND_TEXT[report.kind] ?? report.kind), showEmployee ? report.employeeName ?? report.employeeId : ''].filter(Boolean).join(', ')}
      badge={{ label: t(health.text), tone: health.tone }}
      meta={formatRelativeTime(report.createdUtc)}
      onPress={() => router.push(reportsPath(report.employeeId, report.id) as Href)}
      testID={`report-${report.id}`}
    />
  );
}

/** The briefs and reports of an executive, newest first, or those its team filed. */
export function ExecutiveReports({ id, name }: { id: string; name: string }) {
  const { t } = useLocale();
  const [from, setFrom] = useState<'own' | 'team'>('own');
  const [kind, setKind] = useState<ReportKind | 'all'>('all');
  const reports = usePagedLoad((page) => enumerateReports({
    maxResults: 25, continuationToken: page.continuationToken, ...(from === 'own' ? { employeeId: id } : { belowEmployeeId: id }), ...(kind === 'all' ? {} : { kind }),
  }), [id, from, kind], { live: ['report.'], fallbackError: t('The reports could not be read.') });
  return (
    <>
      <View style={resourceStyles.pad}>
        <SelectField
          label={t('Written by')} value={from} onChange={setFrom} closeLabel={t('Close')} testID="reports-from"
          options={[{ value: 'own', label: name }, { value: 'team', label: t('Its team') }]}
        />
        <SelectField
          label={t('Show')} value={kind} onChange={setKind} closeLabel={t('Close')} testID="reports-kind"
          options={[{ value: 'all', label: t('All') }, ...(Object.keys(REPORT_KIND_TEXT) as ReportKind[]).map((key) => ({ value: key, label: t(REPORT_KIND_TEXT[key]) }))]}
        />
      </View>
      <FieldCard title={t('Briefs and reports')} testID="executive-reports">
        {reports.loading ? <AppText muted style={resourceStyles.pad}>{t('Loading...')}</AppText> : null}
        {reports.error ? <AppText color="danger" accessibilityRole="alert" style={resourceStyles.pad}>{reports.error}</AppText> : null}
        {!reports.loading && !reports.error && reports.items.length === 0 ? <AppText muted style={resourceStyles.pad}>{kind === 'all' ? t('Nothing filed yet. A standing order can ask for a brief every morning.') : t('Nothing matches this filter.')}</AppText> : null}
        {reports.items.map((report) => <ReportRow key={report.id} report={report} showEmployee={from === 'team'} />)}
        {reports.hasMore ? <Button label={t('Load more')} variant="ghost" onPress={reports.loadMore} busy={reports.loadingMore} /> : null}
      </FieldCard>
    </>
  );
}
