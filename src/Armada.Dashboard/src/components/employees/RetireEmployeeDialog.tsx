import { useEffect, useState } from 'react';
import { apiErrorMessage, retireEmployee } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { listWorkingEmployees, ownTeamIds } from '../../lib/employees';
import DialogShell from '../shared/DialogShell';

interface RetireEmployeeDialogProps {
  /** The employee to retire, or null when the dialog is closed. */
  employee: Employee | null;
  onClose: () => void;
  onRetired: (employee: Employee) => void;
}

/** Retire an employee and say who takes over its direct reports. Nothing is deleted. */
export default function RetireEmployeeDialog({ employee, onClose, onRetired }: RetireEmployeeDialogProps) {
  const { t } = useLocale();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [successorId, setSuccessorId] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!employee) return;
    let cancelled = false;
    setSuccessorId('');
    setError('');
    listWorkingEmployees()
      .then((all) => { if (!cancelled) setEmployees(all); })
      .catch((err: unknown) => { if (!cancelled) setError(apiErrorMessage(err, t('Failed to load employees.'))); });
    return () => { cancelled = true; };
  }, [employee, t]);

  if (!employee) return null;
  const reports = employees.filter((candidate) => candidate.parentEmployeeId === employee.id);
  const team = ownTeamIds(employee.id, employees);
  // A direct report may take over the others; someone further down would put the tree in a circle.
  const successors = employees.filter((candidate) => candidate.tenantId === employee.tenantId).filter((candidate) => !team.has(candidate.id) || reports.includes(candidate)).sort((a, b) => a.name.localeCompare(b.name));

  // With no manager above, somebody has to be named: the server does not leave a team without one.
  const needsSuccessor = reports.length > 0 && !employee.parentEmployeeId && !successorId;

  async function handleRetire() {
    if (!employee) return;
    try {
      setSaving(true);
      setError('');
      const retired = await retireEmployee(employee.id, successorId || null);
      onRetired(retired);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The employee could not be retired.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <DialogShell open title={t('Retire {{name}}', { name: employee.name })} onClose={onClose} dismissible={!saving}
      footer={(
        <>
          <button type="button" className="btn btn-danger" onClick={() => void handleRetire()} disabled={saving || needsSuccessor} title={t('Retire this employee now. This cannot be undone.')}>{saving ? t('Retiring...') : t('Retire')}</button>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <p>{t('A retired employee takes no new work, and this cannot be undone. Its record, its revisions and its missions stay, and its name stays taken.')}</p>
      {reports.length > 0 && (
        <label className="form-field">
          <span>{t('Who takes over its direct reports ({{names}})', { names: reports.map((report) => report.name).join(', ') })}</span>
          <select value={successorId} onChange={(e) => setSuccessorId(e.target.value)}>
            <option value="">{employee.parentEmployeeId ? t('Its manager') : t('Choose an employee...')}</option>
            {successors.map((candidate) => <option key={candidate.id} value={candidate.id}>{candidate.name}</option>)}
          </select>
        </label>
      )}
    </DialogShell>
  );
}
