import { useCallback, useEffect, useState } from 'react';
import { apiErrorMessage, enumerateEmployeeRevisions, getEmployeeRevision, rollbackEmployee } from 'armada-ai-client';
import { pageAt, pageCount } from 'armada-ai-client/paging';
import type { Employee, EmployeeRevision } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import type { PrioritySummaryNames } from '../../lib/employeePriorities';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useUserNames } from '../../lib/useUserNames';
import ActionMenu from '../shared/ActionMenu';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';
import EmployeeRevisionDialog from './EmployeeRevisionDialog';
import EmployeeTrials from './EmployeeTrials';
import RollbackEmployeeDialog from './RollbackEmployeeDialog';
import { REVISION_ORIGIN_TEXT, REVISION_STATE_TEXT, revisionAuthorText } from './revisionText';

interface EmployeeHistoryProps {
  employee: Employee;
  names: PrioritySummaryNames;
  /** Whether the viewer may change the employee, and so roll it back. */
  canChange: boolean;
  onChanged: () => void;
}

/** The revisions of an employee's definition, newest first: what changed, who changed it and why; and below them the trials. */
export default function EmployeeHistory({ employee, names, canChange, onChanged }: EmployeeHistoryProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const [revisions, setRevisions] = useState<EmployeeRevision[]>([]);
  const [total, setTotal] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [shown, setShown] = useState<{ revision: EmployeeRevision; previous: EmployeeRevision | null } | null>(null);
  const [rollback, setRollback] = useState<EmployeeRevision | null>(null);

  const userName = useUserNames();
  const employeeName = useEmployeeNames(revisions.map((revision) => revision.authorEmployeeId));

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const page = await enumerateEmployeeRevisions(employee.id, { ...pageAt(pageNumber, pageSize), order: 'CreatedDescending' });
      setRevisions(page.objects ?? []);
      setTotal(page.totalRecords);
      setTotalPages(pageCount(page.totalRecords, pageSize));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Failed to load the revisions.')));
    } finally {
      setLoading(false);
    }
  }, [employee.id, pageNumber, pageSize, t]);

  // A new current revision means that the list grew.
  useEffect(() => { void load(); }, [load, employee.currentRevisionId]);

  const open = useCallback(async (revision: EmployeeRevision) => {
    const known = revisions.find((other) => other.number === revision.number - 1);
    // Without the one before it the revision still opens, only with no comparison.
    const previous = known ?? (revision.number > 1 ? await getEmployeeRevision(employee.id, revision.number - 1).catch(() => null) : null);
    setShown({ revision, previous });
  }, [employee.id, revisions]);

  async function handleRollback(revision: EmployeeRevision, reason: string) {
    await rollbackEmployee(employee.id, revision.number, reason ? { reason } : {});
    setRollback(null);
    setShown(null);
    pushToast('success', t('{{name}} is back on the definition of revision {{number}}.', { name: employee.name, number: revision.number }));
    setPageNumber(1);
    onChanged();
  }

  const mayRollBack = (revision: EmployeeRevision) => canChange && revision.id !== employee.currentRevisionId && revision.state !== 'Draft';

  const columns: DataTableColumn<EmployeeRevision>[] = [
    { key: 'number', label: t('Revision'), required: true, headerTitle: t('Number of the revision. Each change to the definition adds one.'), cellClassName: 'cell-nowrap', render: (r) => <strong>{r.number}</strong> },
    { key: 'state', label: t('State'), headerTitle: t('Active is the definition in use now. Superseded and rolled back ones were in use before.'), render: (r) => <StatusBadge status={r.state} title={t(REVISION_STATE_TEXT[r.state] ?? '')} /> },
    { key: 'origin', label: t('Changed by'), headerTitle: t('Who or what made the change.'), cellTitle: (r) => t(REVISION_ORIGIN_TEXT[r.origin] ?? r.origin), render: (r) => revisionAuthorText(t, r, { employee: employeeName(r.authorEmployeeId), author: userName(r.authorUserId), director: userName(r.directedByUserId) }) },
    { key: 'reason', label: t('Reason'), headerTitle: t('Why it was changed, as the person or the employee that changed it wrote.'), cellClassName: 'truncate-cell', render: (r) => (r.reason ? <span className="truncate-text" title={r.reason}>{r.reason}</span> : <span className="text-dim">-</span>) },
    { key: 'created', label: t('Created'), headerTitle: t('When the revision was written. Hover a value for the exact time.'), cellClassName: 'text-dim cell-nowrap', cellTitle: (r) => formatDateTime(r.createdUtc), render: (r) => formatRelativeTime(r.createdUtc) },
    {
      key: 'actions', label: t('Actions'), headerTitle: t('Open the menu in a row to read a revision or go back to it.'), fixed: true, interactive: true, className: 'text-right',
      render: (r) => (
        <ActionMenu id={`revision-${r.id}`} items={[
          { label: 'View Revision', title: 'Read this definition and see what it changed.', onClick: () => void open(r) },
          ...(mayRollBack(r) ? [{ label: 'Roll Back to This', title: 'Put this definition back in use, as a new revision. You confirm first.', onClick: () => setRollback(r) }] : []),
        ]} />
      ),
    },
  ];

  return (
    <>
      <p className="text-dim section-intro">{t('Each change to the definition is kept here. A mission records the revision it ran with. A new name, title, manager or visibility writes no revision.')}</p>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      <DataTable tableKey="employee-revisions" columns={columns} rows={revisions} rowKey={(r) => r.id} onRowClick={(r) => void open(r)} loading={loading}
        ariaLabel={t('Revisions')} onRefresh={load} refreshTitle={t('Refresh the revisions')}
        emptyMessage={error ? undefined : t('This employee has no revisions yet. The first change to its definition writes one.')}
        pagination={{ pageNumber, pageSize, totalPages, totalRecords: total, onPageChange: setPageNumber, onPageSizeChange: (size) => { setPageSize(size); setPageNumber(1); } }} />
      <EmployeeRevisionDialog shown={shown} names={names} onClose={() => setShown(null)} onRollBack={shown && mayRollBack(shown.revision) ? () => setRollback(shown.revision) : undefined} />
      <RollbackEmployeeDialog employee={employee} revision={rollback} onClose={() => setRollback(null)} onConfirm={handleRollback} />
      <EmployeeTrials employee={employee} canChange={canChange} />
    </>
  );
}
