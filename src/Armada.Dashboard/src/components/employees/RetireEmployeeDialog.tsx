import { useEffect, useState } from 'react';
import { apiErrorMessage, previewRetire, retireEmployeeWithReason } from 'armada-ai-client';
import type { Employee, RetirePreview } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permissionName } from '../../lib/approvals';
import { employeeLabel, listWorkingEmployees, ownTeamIds } from '../../lib/employees';
import DialogShell from '../shared/DialogShell';
import StatusBadge from '../shared/StatusBadge';

interface RetireEmployeeDialogProps {
  /** The employee to retire, or null when the dialog is closed. */
  employee: Employee | null;
  onClose: () => void;
  onRetired: (employee: Employee) => void;
}

/**
 * Retire an employee. The preview comes first: who takes over its direct reports, the work it has not finished and the
 * permissions that stop with it. Nothing is deleted, and a person can bring the employee back.
 */
export default function RetireEmployeeDialog({ employee, onClose, onRetired }: RetireEmployeeDialogProps) {
  const { t } = useLocale();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [successorId, setSuccessorId] = useState('');
  const [reason, setReason] = useState('');
  const [preview, setPreview] = useState<RetirePreview | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const employeeId = employee?.id ?? null;

  useEffect(() => {
    if (!employeeId) return undefined;
    let active = true;
    setSuccessorId('');
    setReason('');
    setPreview(null);
    setError('');
    listWorkingEmployees()
      .then((all) => { if (active) setEmployees(all); })
      .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('Failed to load employees.'))); });
    return () => { active = false; };
  }, [employeeId, t]);

  useEffect(() => {
    if (!employeeId) return undefined;
    let active = true;
    setPreview(null);
    previewRetire(employeeId, { successorId: successorId || null })
      .then((result) => { if (active) setPreview(result); })
      .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('What retiring it would do could not be read.'))); });
    return () => { active = false; };
  }, [employeeId, successorId, t]);

  if (!employee) return null;
  const reports = employees.filter((candidate) => candidate.parentEmployeeId === employee.id);
  const team = ownTeamIds(employee.id, employees);
  // A direct report may take over the others; someone further down would put the tree in a circle.
  const successors = employees.filter((candidate) => candidate.tenantId === employee.tenantId).filter((candidate) => !team.has(candidate.id) || reports.includes(candidate)).sort((a, b) => a.name.localeCompare(b.name));

  // With no manager above, somebody has to be named: the server does not leave a team without one.
  const needsSuccessor = reports.length > 0 && !employee.parentEmployeeId && !successorId;
  const refusals = needsSuccessor ? [] : preview?.refusals ?? [];
  const ready = !!preview && preview.refusals.length === 0 && !needsSuccessor;

  async function handleRetire() {
    if (!employee) return;
    try {
      setSaving(true);
      setError('');
      const result = await retireEmployeeWithReason(employee.id, { successorId: successorId || null, reason: reason.trim() || null });
      onRetired(result.employee ?? employee);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The employee could not be retired.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <DialogShell open title={t('Retire {{name}}', { name: employee.name })} onClose={onClose} dismissible={!saving}
      subtitle={t('{{name}} takes no new work. Its inbox closes, its permissions stop, and every record stays.', { name: employee.name })}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
          <button type="button" className="btn btn-danger" onClick={() => void handleRetire()} disabled={saving || !ready} title={t('Retire it now, with what the preview shows.')}>{saving ? t('Retiring...') : t('Retire')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-stack">
        {reports.length > 0 && (
          <label className="form-field">
            <span>{t('Who takes over its direct reports')}</span>
            <select value={successorId} onChange={(event) => setSuccessorId(event.target.value)} disabled={saving}>
              <option value="">{employee.parentEmployeeId ? t('Its manager') : t('Choose an employee...')}</option>
              {successors.map((candidate) => <option key={candidate.id} value={candidate.id}>{employeeLabel(candidate)}</option>)}
            </select>
          </label>
        )}
        <div className="tree-preview" aria-live="polite">
          {!preview && !error && <p className="text-dim">{t('Checking what this would do...')}</p>}
          {refusals.length > 0 && (
            <div className="alert alert-error" role="alert">
              <strong>{t('It cannot be retired:')}</strong>
              <ul>{refusals.map((refusal) => <li key={refusal.code + refusal.message}>{refusal.message}</li>)}</ul>
            </div>
          )}
          {preview && (
            <>
              {preview.directReports.length === 0 ? <p>{t('It has no direct reports.')}</p> : !needsSuccessor && (
                <section>
                  <h4>{t('Its direct reports move to {{successor}}:', { successor: preview.successorName ?? t('a person') })}</h4>
                  <ul>{preview.directReports.map((report) => <li key={report.id}>{employeeLabel(report)}</li>)}</ul>
                </section>
              )}
              {preview.openWork.length > 0 && (
                <section>
                  <h4>{t('Work that is not finished:')}</h4>
                  <ul>{preview.openWork.map((work) => <li key={work.kind + work.id}>{work.title || work.id} <StatusBadge status={work.status} /></li>)}</ul>
                </section>
              )}
              {preview.authority.length > 0 && (
                <section className="alert alert-warning">
                  <h4>{t('Permissions that stop with it:')}</h4>
                  <ul>{preview.authority.map((change) => <li key={change.itemId}>{change.employeeId === employee.id ? permissionName(t, change.kind) : `${change.employeeName}: ${permissionName(t, change.kind)}`}</li>)}</ul>
                </section>
              )}
              {preview.standingOrders.length > 0 && <p>{t('Standing orders it holds: {{count}}.', { count: preview.standingOrders.length })}</p>}
              {preview.secretGrants.length > 0 && <p>{t('Secret grants it holds: {{count}}.', { count: preview.secretGrants.length })}</p>}
            </>
          )}
        </div>
        <label className="form-field">
          <span>{t('Reason (optional)')}</span>
          <input type="text" value={reason} onChange={(event) => setReason(event.target.value)} disabled={saving} />
        </label>
      </div>
    </DialogShell>
  );
}
