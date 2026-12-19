import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateEmployees, getEmployee, getEmployeeDuties } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { CliPermissionPolicy, Employee, EmployeeDuty } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DUTY_EXPLANATION, dutyDescription, dutyName } from '../../lib/duties';
import { EMPLOYEE_CLI_POLICY_TOOLTIP, EMPLOYEE_STATUS_TEXT, employeeHref } from '../../lib/employees';
import { isRemote } from '../../lib/remoteAgents';
import CliPermissionPolicySelect from '../cliPermissions/CliPermissionPolicySelect';
import ChatLinksCard from '../chat/ChatLinksCard';
import { useProvenance } from '../organization/useProvenance';
import NextWakeCard from '../orders/NextWakeCard';
import CopyButton from '../shared/CopyButton';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import ScopeBadge from '../shared/ScopeBadge';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';
import EmployeeTrackRecord from './EmployeeTrackRecord';

/** What each kind of submission is called. */
const CONTRACT_TEXT: Record<string, string> = { Plan: 'A plan', Verdict: 'A verdict with findings', Result: 'A result' };

interface EmployeeOverviewProps {
  employee: Employee;
  /** A freeze holds its work. */
  frozen?: boolean;
  /** The viewer is an admin and the employee can still be changed. */
  canSetPolicy?: boolean;
  onSetPolicy?: (policy: CliPermissionPolicy | null) => void;
  /** A captain's name by id, when it is known. */
  captainName?: (captainId: string) => string | undefined;
}

/** Who the employee is, whom it reports to, who reports to it, what each of its duties asks for, and how well it did. */
export default function EmployeeOverview({ employee, frozen = false, canSetPolicy = false, onSetPolicy, captainName = () => undefined }: EmployeeOverviewProps) {
  const { t, formatDateTime } = useLocale();
  const [manager, setManager] = useState<Employee | null>(null);
  const [reports, setReports] = useState<Employee[]>([]);
  const [duties, setDuties] = useState<EmployeeDuty[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      const [above, below, work] = await Promise.all([
        // A manager the viewer may not see is shown by its id.
        employee.parentEmployeeId ? getEmployee(employee.parentEmployeeId).catch(() => null) : Promise.resolve(null),
        listAll(enumerateEmployees, { parentEmployeeId: employee.id, excludeRetired: true }),
        getEmployeeDuties(employee.id),
      ]);
      setManager(above);
      setReports([...below.objects].sort((a, b) => a.name.localeCompare(b.name)));
      setDuties(work.duties);
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Failed to load the team and the duties of this employee.')));
    } finally {
      setLoading(false);
    }
  }, [employee, t]);

  useEffect(() => { void load(); }, [load]);
  const provenance = useProvenance([employee]);
  const { ask } = provenance;
  useEffect(() => { ask(employee); }, [ask, employee]);

  const columns: DataTableColumn<EmployeeDuty>[] = [
    {
      key: 'duty', label: t('Duty'), required: true, headerTitle: t(DUTY_EXPLANATION), cellClassName: 'cell-ident',
      render: (row, index) => <><strong title={t(dutyDescription(row.duty))}>{dutyName(row.duty, t)}</strong>{index === 0 && <> <span className="tag duty" title={t('Work that names this employee and no duty runs with its default duty.')}>{t('Default duty')}</span></>}</>,
    },
    { key: 'what', label: t('What it does'), headerTitle: t('The work a stage with this duty asks for.'), render: (row) => t(dutyDescription(row.duty)) || '-' },
    {
      key: 'contract', label: t('Has to submit'), headerTitle: t('What the stage has to hand in. A stage with no output contract hands in free text that nothing checks.'),
      render: (row) => row.outputContract
        ? <>{t(CONTRACT_TEXT[row.outputContract] ?? row.outputContract)}{row.requiredSections.length > 0 && <span className="text-dim"> ({row.requiredSections.map((section) => t(section)).join(', ')})</span>}</>
        : <span className="text-dim">{t('No output contract')}</span>,
    },
    { key: 'verifies', label: t('Checks others\' work'), headerTitle: t('Whether a stage with this duty decides if the work of earlier stages is good.'), render: (row) => t(row.verifies ? 'Yes' : 'No') },
    { key: 'tools', label: t('Armada tools'), headerTitle: t('The Armada tools a stage with this duty gets.'), defaultHidden: true, cellClassName: 'mono text-dim', render: (row) => row.tools.join(', ') || '-' },
  ];

  const status = frozen && employee.status === 'Active' ? 'Frozen' : employee.status;
  // People talk to an executive in a channel, and follow the team of anybody who manages.
  const talks = employee.status !== 'Retired' && !isRemote(employee) && (employee.hasOffice || employee.duties.includes('Manage'));
  const onlyGeneral = employee.duties.length === 1 && employee.duties[0] === 'General';
  return (
    <>
      <div className="detail-grid">
        <div className="detail-field"><span className="detail-label">{t('Status')}</span><StatusBadge status={status} title={t(EMPLOYEE_STATUS_TEXT[status] ?? '')} /></div>
        <div className="detail-field"><span className="detail-label" title={t('Job title, shown beside the name in the org chart.')}>{t('Job title')}</span><span>{employee.title || '-'}</span></div>
        <div className="detail-field"><span className="detail-label">{t('Description')}</span><span>{employee.description || '-'}</span></div>
        <div className="detail-field">
          <span className="detail-label" title={t('The employee this one reports to. One with no manager answers to a person.')}>{t('Manager')}</span>
          <span>{employee.parentEmployeeId
            ? <Link to={employeeHref(employee.parentEmployeeId)}>{manager?.name ?? employee.parentEmployeeId}</Link>
            : t('None (answers to a person)')}</span>
        </div>
        <div className="detail-field">
          <span className="detail-label" title={t('The employees that report to this one.')}>{t('Direct reports')}</span>
          <span>{reports.length === 0
            ? <span className="text-dim">{loading ? t('Loading...') : t('None')}</span>
            : reports.map((report, index) => <span key={report.id}>{index > 0 && ', '}<Link to={employeeHref(report.id)}>{report.name}</Link></span>)}</span>
        </div>
        <div className="detail-field"><span className="detail-label">{t('Visibility')}</span><ScopeBadge scope={employee.scope} /></div>
        <div className="detail-field"><span className="detail-label" title={t('Every manager may give work to a shared employee.')}>{t('Shared')}</span><span>{t(employee.shared ? 'Yes' : 'No')}</span></div>
        <div className="detail-field">
          <span className="detail-label" title={t(EMPLOYEE_CLI_POLICY_TOOLTIP)}>{t('CLI tool permissions')}</span>
          <CliPermissionPolicySelect
            id="employee-cli-policy"
            ariaLabel={t('CLI tool permissions')}
            value={employee.cliPermissionPolicy ?? null}
            onChange={(policy) => onSetPolicy?.(policy)}
            allowBypass={canSetPolicy}
            disabled={!canSetPolicy || !onSetPolicy}
            inheritLabel={t('Inherit (captain, then server default)')}
            title={t(EMPLOYEE_CLI_POLICY_TOOLTIP)}
          />
        </div>
        <div className="detail-field"><span className="detail-label" title={t('Built-in employees ship with Armada. They cannot be renamed or retired.')}>{t('Built-in')}</span>{employee.isBuiltIn ? <span className="tag built-in">{t('Built-in')}</span> : <span className="text-dim">{t('No')}</span>}</div>
        <div className="detail-field">
          <span className="detail-label" title={t('Unique employee ID. It stays the same when the employee is renamed.')}>{t('ID')}</span>
          <span className="id-display"><span className="mono">{employee.id}</span><CopyButton text={employee.id} /></span>
        </div>
        <div className="detail-field"><span className="detail-label">{t('Created')}</span>{employee.createdByEmployeeId
          ? <Link to={employeeHref(employee.createdByEmployeeId)} title={formatDateTime(employee.createdUtc)}>{provenance.text(employee)}</Link>
          : <span title={formatDateTime(employee.createdUtc)}>{provenance.text(employee)}</span>}</div>
        <div className="detail-field"><span className="detail-label">{t('Last Updated')}</span><span>{formatDateTime(employee.lastUpdateUtc)}</span></div>
      </div>
      {employee.status !== 'Retired' && !isRemote(employee) && <NextWakeCard employee={employee} />}
      <section className="detail-section" aria-labelledby="employee-duties-heading">
        <h3 id="employee-duties-heading">{t('Duties')}</h3>
        <p className="text-dim">{t(DUTY_EXPLANATION)}</p>
        {onlyGeneral && <p className="alert alert-warning" role="note">{t('General has no output contract, so Armada cannot check what this employee hands in. Edit the employee and choose the duty that fits its work.')}</p>}
        {error ? <ErrorState message={error} onRetry={() => void load()} /> : (
          <DataTable tableKey="employee-duties" columns={columns} rows={duties} rowKey={(row) => row.duty} loading={loading} ariaLabel={t('Duties')} emptyMessage={t('This employee has no duties.')} />
        )}
      </section>
      {talks && <ChatLinksCard employee={employee} />}
      <EmployeeTrackRecord employee={employee} captainName={captainName} />
    </>
  );
}
