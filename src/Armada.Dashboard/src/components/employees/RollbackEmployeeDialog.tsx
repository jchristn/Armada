import { useEffect, useState } from 'react';
import { apiErrorMessage } from 'armada-ai-client';
import type { Employee, EmployeeRevision } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';

interface RollbackEmployeeDialogProps {
  employee: Employee;
  /** The revision to go back to, or null when the dialog is closed. */
  revision: EmployeeRevision | null;
  onClose: () => void;
  /** Does it; a failure is shown here. */
  onConfirm: (revision: EmployeeRevision, reason: string) => Promise<void>;
}

/** Confirm going back to an earlier definition, with an optional reason for the history. */
export default function RollbackEmployeeDialog({ employee, revision, onClose, onConfirm }: RollbackEmployeeDialogProps) {
  const { t } = useLocale();
  const [reason, setReason] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => { setReason(''); setError(''); }, [revision]);
  if (!revision) return null;

  async function handleConfirm() {
    if (!revision) return;
    try {
      setSaving(true);
      setError('');
      await onConfirm(revision, reason.trim());
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The employee could not be rolled back.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <DialogShell open title={t('Roll back {{name}} to revision {{number}}', { name: employee.name, number: revision.number })} onClose={onClose} dismissible={!saving} zIndex={1300}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void handleConfirm()} disabled={saving}>{saving ? t('Rolling back...') : t('Roll back')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-stack">
        <p>{t('Missions assigned from now on use the definition of revision {{number}}. It becomes a new revision, so you can undo this the same way. The text of the prompt template, the name and the manager stay as they are.', { number: revision.number })}</p>
        <label className="form-field"><span>{t('Reason for the change')}</span><input value={reason} onChange={(e) => setReason(e.target.value)} /></label>
      </div>
    </DialogShell>
  );
}
