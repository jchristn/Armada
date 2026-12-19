import { Stack, useRouter, type Href } from 'expo-router';
import { StyleSheet, View } from 'react-native';
import { getReport } from 'armada-ai-client';
import type { ReportMetric } from 'armada-ai-client/types/models';
import { metricLabel, REPORT_KIND_TEXT } from '@dashboard/lib/reports';
import { metricValue, REPORT_AUDIENCE_TEXT, healthWord } from '@dashboard/lib/executiveRecords';
import { Markdown, linkTarget } from '../../components/ask/Markdown';
import { DetailBody, DetailHeader, DetailPending, Field, FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { confirmOpenExternalUrl } from '../../lib/externalLinks';
import { employeePath, reportsPath, wakePath } from '../../navigation/hubLinks';
import { appPathForPushLink } from '../../push/payload';
import { useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

/** The lines of a list in a report, one under the other. */
function Lines({ title, lines, testID }: { title: string; lines: string[]; testID: string }) {
  if (lines.length === 0) return null;
  return (
    <FieldCard title={title} testID={testID}>
      <View style={styles.lines} accessibilityRole="list">{lines.map((line, i) => <Markdown key={`${i}-${line.slice(0, 20)}`}>{line}</Markdown>)}</View>
    </FieldCard>
  );
}

/**
 * A brief or report as a page to read (/executives/:id?tab=reports&report=rpt_...), where the push of a brief opens: who
 * wrote it and for which time, what it says, then its figures. Every figure opens the list it was counted from.
 */
export function ReportScreen({ id }: { id: string }) {
  const { t, locale, formatDateTime } = useLocale();
  const router = useRouter();
  const { data: report, loading, refreshing, error, reload, refresh } = useLoad(() => getReport(id), [id], { fallbackError: t('The report could not be read.') });
  if (!report) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;

  const go = (path: string) => router.push(path as Href);
  const health = healthWord(report.health);
  const author = report.employeeName ?? report.employeeId;
  const numbers = (value: number) => { try { return value.toLocaleString(locale); } catch { return String(value); } };
  const open = (metric: ReportMetric): (() => void) | undefined => {
    const target = linkTarget(metric.source);
    if (target.kind === 'external') return () => { confirmOpenExternalUrl(target.url, t); };
    const path = target.kind === 'app' ? appPathForPushLink(metric.source) : null;
    return path ? () => go(path) : undefined;
  };

  return (
    <DetailBody refreshing={refreshing} onRefresh={() => void refresh()} testID="report">
      <Stack.Screen options={{ title: t(REPORT_KIND_TEXT[report.kind] ?? report.kind) }} />
      <DetailHeader title={report.title} badges={<StatusBadge label={t(health.text)} tone={health.tone} />} testID="report-title" />
      {error ? <Banner tone="danger" title={error} /> : null}
      <AppText muted style={resourceStyles.pad} testID="report-byline">
        {report.periodStartUtc
          ? t('{{name}}, {{date}}. It covers the time since {{since}}.', { name: author, date: formatDateTime(report.createdUtc), since: formatDateTime(report.periodStartUtc) })
          : t('{{name}}, {{date}}', { name: author, date: formatDateTime(report.createdUtc) })}
      </AppText>
      {report.body ? <View style={resourceStyles.pad} testID="report-body"><Markdown>{report.body}</Markdown></View> : null}
      <Lines title={t('Open problems')} lines={report.issues ?? []} testID="report-issues" />
      <Lines title={t('Decisions')} lines={report.decisions ?? []} testID="report-decisions" />
      {report.metrics?.length ? (
        <FieldCard title={t('In numbers')} testID="report-metrics">
          {report.metrics.map((metric, i) => (
            <ResourceRow
              key={`${metric.name}-${i}`}
              title={metricLabel(t, metric)}
              subtitle={metric.counted ? t('Counted by Armada') : t('Reported by {{name}}', { name: author })}
              meta={metricValue(metric, numbers)}
              onPress={open(metric)}
              testID={`report-metric-${metric.name}`}
            />
          ))}
        </FieldCard>
      ) : null}
      <FieldCard>
        <Field label={t('Written by')} value={author} onPress={() => go(employeePath(report.employeeId))} />
        <Field label={t('Readers')} value={t(REPORT_AUDIENCE_TEXT[report.audience] ?? report.audience)} />
        {report.wakeId ? <Field label={t('Why now')} value={t('A standing order woke it for this')} onPress={() => go(wakePath(report.wakeId!))} testID="report-wake" /> : null}
        <Field label={t('Briefs and reports')} value={t('See all from {{name}}', { name: author })} onPress={() => go(reportsPath(report.employeeId))} testID="report-all" />
      </FieldCard>
    </DetailBody>
  );
}

const styles = StyleSheet.create({
  lines: { padding: spacing.md, gap: spacing.sm },
});
