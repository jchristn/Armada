import { useEffect, useId, useState } from 'react';
import { apiErrorMessage, moveEmployee, previewMove } from 'armada-ai-client';
import type { Employee, MovePreview, TreeOperationResult } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permissionName } from '../../lib/approvals';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import { moveTargets } from '../../lib/organization';
import DialogShell from '../shared/DialogShell';

/** The choice that makes the employee answer to a person, with no manager. */
const NO_MANAGER = ':none';

interface MoveEmployeeDialogProps {
  employee: Employee;
  /** The manager to start with, as when the employee was dropped on one. */
  managerId?: string | null;
  onClose: () => void;
  onMoved: (result: TreeOperationResult) => void;
}

/**
 * Move an employee, with everyone below it, under another manager. The preview comes first: who moves, and the authority
 * that the new chain cannot pass on, which the employee loses. A move never adds authority.
 */
export default function MoveEmployeeDialog({ employee, managerId, onClose, onMoved }: MoveEmployeeDialogProps) {
  const { t } = useLocale();
  const reasonId = useId();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [target, setTarget] = useState(managerId ?? '');
  const [reason, setReason] = useState('');
  const [preview, setPreview] = useState<MovePreview | null>(null);
  const [previewing, setPreviewing] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    listWorkingEmployees()
      .then((all) => { if (active) setEmployees(all); })
      .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('Failed to load employees.'))); });
    return () => { active = false; };
  }, [t]);

  useEffect(() => {
    setPreview(null);
    if (!target) return undefined;
    let active = true;
    setPreviewing(true);
    setError('');
    previewMove(employee.id, { managerId: target === NO_MANAGER ? null : target })
      .then((result) => { if (active) setPreview(result); })
      .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('The move could not be previewed.'))); })
      .finally(() => { if (active) setPreviewing(false); });
    return () => { active = false; };
  }, [employee.id, target, t]);

  const choices = moveTargets(employee, employees);
  const ready = !!preview && preview.refusals.length === 0 && !previewing;

  async function handleMove() {
    try {
      setSaving(true);
      setError('');
      onMoved(await moveEmployee(employee.id, { managerId: target === NO_MANAGER ? null : target, reason: reason.trim() || null }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The employee could not be moved.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <DialogShell open title={t('Move {{name}}', { name: employee.name })} onClose={onClose} dismissible={!saving}
      subtitle={t('Everyone below it moves with it. A move never gives a permission; it can take some away.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void handleMove()} disabled={!ready || saving} title={t('Move it now, with what the preview shows.')}>{saving ? t('Moving...') : t('Move')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-stack">
        <label className="form-field">
          <span>{t('New manager')}</span>
          <select value={target} onChange={(event) => setTarget(event.target.value)} disabled={saving}>
            <option value="">{t('Choose a manager...')}</option>
            {employee.parentEmployeeId && <option value={NO_MANAGER}>{t('No manager: it answers to a person')}</option>}
            {target && target !== NO_MANAGER && !choices.some((choice) => choice.id === target) && <option value={target}>{employees.find((e) => e.id === target)?.name ?? target}</option>}
            {choices.map((choice) => <option key={choice.id} value={choice.id}>{employeeLabel(choice)}</option>)}
          </select>
        </label>
        <div aria-live="polite">
          {previewing && <p className="text-dim">{t('Checking what the move would do...')}</p>}
          {preview && (
            <div className="tree-preview">
              <p>{t('From {{from}} to {{to}}.', { from: preview.fromManagerName ?? t('a person'), to: preview.toManagerName ?? t('a person') })}{' '}
                {t('{count, plural, one {# employee moves.} other {# employees move.}}', { count: preview.moving })}</p>
              {preview.refusals.length > 0 && (
                <div className="alert alert-error" role="alert">
                  <strong>{t('This move is refused:')}</strong>
                  <ul>{preview.refusals.map((refusal) => <li key={refusal.code + refusal.message}>{refusal.message}</li>)}</ul>
                </div>
              )}
              {preview.authorityLost.length === 0
                ? <p className="text-dim">{t('It loses no permission: the new chain can pass on everything it holds.')}</p>
                : (
                  <section className="alert alert-warning">
                    <h4>{t('Permissions it would lose')}</h4>
                    <ul>
                      {preview.authorityLost.map((change) => (
                        <li key={change.itemId}>{t('{{name}} loses {{permission}}: {{reason}}', { name: change.employeeName, permission: permissionName(t, change.kind), reason: change.reason })}</li>
                      ))}
                    </ul>
                  </section>
                )}
            </div>
          )}
        </div>
        <label className="form-field" htmlFor={reasonId}>
          <span>{t('Reason (optional)')}</span>
          <textarea id={reasonId} rows={2} value={reason} onChange={(event) => setReason(event.target.value)} disabled={saving} />
        </label>
      </div>
    </DialogShell>
  );
}
