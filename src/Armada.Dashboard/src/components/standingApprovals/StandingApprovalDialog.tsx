import { useEffect, useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, createStandingApproval } from 'armada-ai-client';
import type { Employee, HostCommandActKind, StandingApprovalScope } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { listWorkingEmployees } from '../../lib/employees';
import { STANDING_ACT_TEXT, STANDING_SCOPE_TEXT } from '../../lib/standingApprovals';
import ConfirmDialog from '../shared/ConfirmDialog';
import DialogShell from '../shared/DialogShell';

/** Turn on a standing approval: whose proposals it answers and which kinds of act. The person confirms what it allows. */
export default function StandingApprovalDialog({ onClose, onSaved }: { onClose: () => void; onSaved: () => void }) {
  const { t } = useLocale();
  const id = useId();
  const [scope, setScope] = useState<StandingApprovalScope>('Employee');
  const [employeeId, setEmployeeId] = useState('');
  const [acts, setActs] = useState<HostCommandActKind[]>([]);
  const [reason, setReason] = useState('');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => { listWorkingEmployees().then(setEmployees).catch(() => undefined); }, []);

  const needsEmployee = scope !== 'Tenant';
  const ready = acts.length > 0 && (!needsEmployee || !!employeeId);
  const employeeName = employees.find((employee) => employee.id === employeeId)?.name ?? employeeId;
  const who = scope === 'Tenant' ? t('Every employee of this tenant') : scope === 'Team' ? t('{{name}} and everyone below it', { name: employeeName }) : employeeName;
  const allowed = acts.map((act) => t(STANDING_ACT_TEXT[act])).join('; ');

  function toggle(act: HostCommandActKind, on: boolean) {
    setActs((current) => (on ? [...current.filter((item) => item !== act), act] : current.filter((item) => item !== act)));
  }

  async function save() {
    setConfirming(false);
    setBusy(true);
    setError('');
    try {
      await createStandingApproval({ scope, employeeId: needsEmployee ? employeeId : null, acts, reason: reason.trim() || null });
      onSaved();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Auto-approve was not turned on.')));
      setBusy(false);
    }
  }

  function submit(event: FormEvent) {
    event.preventDefault();
    if (ready && !busy) setConfirming(true);
  }

  return (
    <DialogShell open size="lg" title={t('Turn on auto-approve')} subtitle={t('Choose whose requests are approved at once, and for what.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form={id} className="btn btn-primary" disabled={busy || !ready}>{busy ? t('Saving...') : t('Turn on')}</button>
        </>
      )}>
      <form id={id} className="dialog-stack" onSubmit={submit}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <div className="form-group">
          <label htmlFor={`${id}-scope`}>{t('Whose requests')}</label>
          <select id={`${id}-scope`} value={scope} onChange={(event) => { setScope(event.target.value as StandingApprovalScope); setEmployeeId(''); }}>
            {(Object.keys(STANDING_SCOPE_TEXT) as StandingApprovalScope[]).map((key) => <option key={key} value={key}>{t(STANDING_SCOPE_TEXT[key])}</option>)}
          </select>
        </div>
        {needsEmployee && (
          <div className="form-group">
            <label htmlFor={`${id}-employee`}>{t('Employee')}</label>
            <select id={`${id}-employee`} value={employeeId} required onChange={(event) => setEmployeeId(event.target.value)}>
              <option value="">{t('Choose an employee')}</option>
              {employees.map((employee) => <option key={employee.id} value={employee.id}>{employee.name}</option>)}
            </select>
          </div>
        )}
        <div className="standing-acts" role="group" aria-labelledby={`${id}-acts`}>
          <div id={`${id}-acts`} className="standing-acts-title">{t('What is approved at once')}</div>
          {(Object.keys(STANDING_ACT_TEXT) as HostCommandActKind[]).map((act) => (
            <label key={act} className="checkbox-row">
              <input type="checkbox" checked={acts.includes(act)} onChange={(event) => toggle(act, event.target.checked)} />
              <span>{t(STANDING_ACT_TEXT[act])}</span>
            </label>
          ))}
        </div>
        <div className="form-group">
          <label htmlFor={`${id}-reason`}>{t('Note (optional)')}</label>
          <input id={`${id}-reason`} value={reason} maxLength={500} onChange={(event) => setReason(event.target.value)} />
        </div>
        <p className="text-dim">{t('You will be asked for your password. You can revoke it at any time, without a password.')}</p>
      </form>
      <ConfirmDialog
        open={confirming}
        title={t('Turn on auto-approve?')}
        message={t('From now on, when {{who}} asks to do this, it is approved at once in your name and nobody is asked: {{acts}}. A command can read everything the account of its host can read.', { who, acts: allowed })}
        confirmLabel={t('Turn on')}
        danger
        onConfirm={() => void save()}
        onCancel={() => setConfirming(false)}
      />
    </DialogShell>
  );
}
