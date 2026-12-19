import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, getEmployeeTrackRecord } from 'armada-ai-client';
import type { Employee, EmployeeTrackRecordReport, ReviewerDetection, TrackRecordRate } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { isRemote } from '../../lib/remoteAgents';
import { attemptsOf, checksWork, emptyRecordText, isEarlierDefinition, measuredModel, readRate, TRACK_RECORD_TEXT, unreviewedText, unsettledText } from '../../lib/trackRecord';
import ReviewerBatteryDialog from '../reliability/ReviewerBatteryDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState, LoadingState } from '../shared/StateBlocks';

/** A rate as its headline with the counts and the likely range under it. */
function RateCell({ rate, missing }: { rate: TrackRecordRate; missing: string }) {
  const { t, locale } = useLocale();
  const reading = readRate(t, rate, (value) => value.toLocaleString(locale));
  if (!reading) return <span className="text-dim">{missing}</span>;
  return <span className="track-rate"><strong>{reading.headline}</strong> <span className="text-dim">{reading.detail}</span></span>;
}

interface EmployeeTrackRecordProps {
  employee: Employee;
  /** A captain's name by id, when it is known. */
  captainName: (captainId: string) => string | undefined;
}

/**
 * How well the employee catches planted defects on each captain, how its findings fared and how its own work went. Every
 * rate shows its counts and its likely range; nothing measured is said in words. Administrators start a measurement here.
 */
export default function EmployeeTrackRecord({ employee, captainName }: EmployeeTrackRecordProps) {
  const { t, locale, formatDateTime, formatRelativeTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const [record, setRecord] = useState<EmployeeTrackRecordReport | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [measuring, setMeasuring] = useState(false);
  const formatNumber = (value: number) => value.toLocaleString(locale);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      setRecord(await getEmployeeTrackRecord(employee.id));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The track record could not be read.')));
    } finally {
      setLoading(false);
    }
  }, [employee.id, t]);
  useEffect(() => { void load(); }, [load]);

  const checks = checksWork(employee);
  const canMeasure = checks && (isAdmin || isTenantAdmin) && employee.status !== 'Retired' && !isRemote(employee);
  const empty = record ? emptyRecordText(record, checks) : null;
  const attempts = record ? attemptsOf(record) : null;

  const columns: DataTableColumn<ReviewerDetection>[] = [
    {
      key: 'captain', label: t('Captain'), required: true, interactive: true, cellClassName: 'cell-ident',
      render: (row) => <><Link to={`/captains/${encodeURIComponent(row.captainId)}`}>{captainName(row.captainId) ?? row.captainId}</Link> <span className="text-dim">{measuredModel(t, row.modelIdentity)}</span></>,
    },
    {
      key: 'found', label: t(TRACK_RECORD_TEXT.found), headerTitle: t('Planted defects it reported, of all that were there. Higher is better.'),
      render: (row) => <RateCell rate={row.detectionRate} missing={t('Not measured')} />,
      cellTitle: (row) => unreviewedText(t, row, formatNumber) ?? undefined,
    },
    {
      key: 'stopped', label: t(TRACK_RECORD_TEXT.stopped), headerTitle: t('Clean changes it reported as defective, of all the clean ones it checked. Lower is better.'),
      render: (row) => <RateCell rate={row.falsePositiveRate} missing={t('Not measured')} />,
    },
    {
      key: 'definition', label: t('Definition'), headerTitle: t('Whether it was measured with the definition it has now. After a change, measure again.'),
      render: (row) => (isEarlierDefinition(row, employee.currentRevisionId) ? <span className="tag">{t(TRACK_RECORD_TEXT.earlier)}</span> : t(TRACK_RECORD_TEXT.inUse)),
    },
    { key: 'measured', label: t(TRACK_RECORD_TEXT.measured), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastReviewUtc), render: (row) => formatRelativeTime(row.lastReviewUtc) },
  ];

  const lost = record ? record.detection.reduce((sum, row) => sum + row.unreviewed, 0) : 0;
  return (
    <section className="detail-section employee-track-record" aria-labelledby="employee-track-record-heading">
      <div className="authority-sections-head">
        <h3 id="employee-track-record-heading">{t(TRACK_RECORD_TEXT.title)}</h3>
        {canMeasure && <button type="button" className="btn btn-sm" onClick={() => setMeasuring(true)} title={t('Let this employee check changes with planted defects and count what it finds. You see first what runs.')}>{t('Measure it')}</button>}
      </div>
      {checks && <p className="text-dim section-intro">{t(TRACK_RECORD_TEXT.intro)}</p>}
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {!record && loading && !error && <LoadingState />}
      {empty && <p role="status">{t(empty)}</p>}
      {record && !empty && (
        <>
          {record.detection.length > 0 && <DataTable tableKey="employee-track-record" columns={columns} rows={record.detection} rowKey={(row) => `${row.duty} ${row.captainId} ${row.modelIdentity} ${row.revisionId ?? ''}`} onRefresh={load} ariaLabel={t(TRACK_RECORD_TEXT.title)} />}
          {lost > 0 && <p className="text-dim form-help">{unreviewedText(t, { unreviewed: lost }, formatNumber)}</p>}
          {checks && record.detection.length === 0 && <p role="status">{t(TRACK_RECORD_TEXT.notMeasured)}</p>}
          <div className="detail-grid">
            {(checks || record.findings.raised > 0) && (
              <div className="detail-field">
                <span className="detail-label" title={t(TRACK_RECORD_TEXT.upheldHelp)}>{t(TRACK_RECORD_TEXT.upheld)}</span>
                <RateCell rate={record.precision} missing={t(TRACK_RECORD_TEXT.noFindings)} />
                {unsettledText(t, record, formatNumber) && <span className="text-dim form-help">{unsettledText(t, record, formatNumber)}</span>}
              </div>
            )}
            {attempts && attempts.attempts > 0 && (
              <div className="detail-field">
                <span className="detail-label" title={t('Missions this employee worked on that ended well, over every captain.')}>{t(TRACK_RECORD_TEXT.work)}</span>
                <span>{t('{{count}} of {{of}}', { count: formatNumber(attempts.succeeded), of: formatNumber(attempts.attempts) })}</span>
              </div>
            )}
          </div>
        </>
      )}
      {measuring && <ReviewerBatteryDialog employee={employee} onClose={() => setMeasuring(false)} />}
    </section>
  );
}
