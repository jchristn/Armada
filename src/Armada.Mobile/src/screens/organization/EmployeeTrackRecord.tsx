import { useRouter, type Href } from 'expo-router';
import { StyleSheet, View } from 'react-native';
import { getEmployeeTrackRecord } from 'armada-ai-client';
import type { Employee, ReviewerDetection, TrackRecordRate } from 'armada-ai-client/types/models';
import { attemptsOf, checksWork, emptyRecordText, isEarlierDefinition, measuredModel, readRate, TRACK_RECORD_TEXT, unreviewedText, unsettledText } from '@dashboard/lib/trackRecord';
import { Field, FieldCard } from '../../components/resource/DetailParts';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { useLocale } from '../../i18n/LocaleContext';
import { useLoad } from '../../resource/useLoad';

/** A rate as its headline with the counts and the likely range under it, so a few samples never look like a certainty. */
function Rate({ rate, missing }: { rate: TrackRecordRate; missing: string }) {
  const { t, locale } = useLocale();
  const reading = readRate(t, rate, (value) => value.toLocaleString(locale));
  if (!reading) return <AppText muted>{missing}</AppText>;
  return (
    <View>
      <AppText variant="label">{reading.headline}</AppText>
      <AppText variant="caption" muted>{reading.detail}</AppText>
    </View>
  );
}

interface EmployeeTrackRecordProps {
  employee: Employee;
  /** A captain's name by id, when it is known. */
  captainName: (captainId: string) => string | undefined;
}

/**
 * How well the employee catches planted defects on each captain, how its findings fared and how its own work went. Read
 * only: a measurement is started on the dashboard, in the terminal UI or with the CLI.
 */
export function EmployeeTrackRecord({ employee, captainName }: EmployeeTrackRecordProps) {
  const { t, locale, formatRelativeTime } = useLocale();
  const router = useRouter();
  const { data: record, error } = useLoad(() => getEmployeeTrackRecord(employee.id), [employee.id], { fallbackError: t('The track record could not be read.') });
  const formatNumber = (value: number) => value.toLocaleString(locale);
  const checks = checksWork(employee);

  if (!record) return error ? <FieldCard title={t(TRACK_RECORD_TEXT.title)} testID="employee-track-record"><AppText color="danger" accessibilityRole="alert" style={resourceStyles.pad}>{error}</AppText></FieldCard> : null;

  const empty = emptyRecordText(record, checks);
  const attempts = attemptsOf(record);
  const measured = (row: ReviewerDetection) => (
    <View key={`${row.duty} ${row.captainId} ${row.modelIdentity} ${row.revisionId ?? ''}`} style={styles.captain}>
      <Field
        label={`${t(TRACK_RECORD_TEXT.measured)}: ${formatRelativeTime(row.lastReviewUtc)}, ${t(isEarlierDefinition(row, employee.currentRevisionId) ? TRACK_RECORD_TEXT.earlier : TRACK_RECORD_TEXT.inUse)}`}
        value={`${captainName(row.captainId) ?? row.captainId}, ${measuredModel(t, row.modelIdentity)}`}
        onPress={() => router.push(`/captains/${encodeURIComponent(row.captainId)}` as Href)}
      />
      <Field label={t(TRACK_RECORD_TEXT.found)} value={<Rate rate={row.detectionRate} missing={t('Not measured')} />} />
      <Field label={t(TRACK_RECORD_TEXT.stopped)} value={<Rate rate={row.falsePositiveRate} missing={t('Not measured')} />} />
      {unreviewedText(t, row, formatNumber) ? <AppText variant="caption" muted style={resourceStyles.pad}>{unreviewedText(t, row, formatNumber)}</AppText> : null}
    </View>
  );

  return (
    <FieldCard title={t(TRACK_RECORD_TEXT.title)} testID="employee-track-record">
      {checks ? <AppText variant="caption" muted style={resourceStyles.pad}>{t(TRACK_RECORD_TEXT.intro)}</AppText> : null}
      {empty ? <AppText style={resourceStyles.pad}>{t(empty)}</AppText> : null}
      {!empty && checks && record.detection.length === 0 ? <AppText style={resourceStyles.pad}>{t(TRACK_RECORD_TEXT.notMeasured)}</AppText> : null}
      {record.detection.map(measured)}
      {!empty && (checks || record.findings.raised > 0) ? <Field label={t(TRACK_RECORD_TEXT.upheld)} value={<Rate rate={record.precision} missing={t(TRACK_RECORD_TEXT.noFindings)} />} /> : null}
      {unsettledText(t, record, formatNumber) ? <AppText variant="caption" muted style={resourceStyles.pad}>{unsettledText(t, record, formatNumber)}</AppText> : null}
      {attempts.attempts > 0 ? <Field label={t(TRACK_RECORD_TEXT.work)} value={t('{{count}} of {{of}}', { count: formatNumber(attempts.succeeded), of: formatNumber(attempts.attempts) })} /> : null}
    </FieldCard>
  );
}

const styles = StyleSheet.create({
  captain: { paddingBottom: 4 },
});
