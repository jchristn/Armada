import { useEffect, useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, scheduleWake } from 'armada-ai-client';
import type { Employee, Wake } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import { isRemote } from '../../lib/remoteAgents';
import { intervalText, ONE_TIME_DELAYS, ONE_TIME_NOTE_LENGTH, oneTimeWakeBody, oneTimeWakeError, oneTimeWakeForm, type OneTimeWakeForm } from '../../lib/standingOrders';
import DialogShell from '../shared/DialogShell';

interface ScheduleWakeDialogProps {
  /** The employee to wake when the screen already knows it. */
  employee?: Pick<Employee, 'id' | 'name'>;
  onClose: () => void;
  onScheduled: (wake: Wake) => void;
}

/** Wake an employee once, later, with a note that says what for. */
export default function ScheduleWakeDialog({ employee, onClose, onScheduled }: ScheduleWakeDialogProps) {
  const { t } = useLocale();
  const id = useId();
  const [form, setForm] = useState<OneTimeWakeForm>(oneTimeWakeForm);
  const [employeeId, setEmployeeId] = useState(employee?.id ?? '');
  const [employees, setEmployees] = useState<Employee[] | null>(null);
  const [touched, setTouched] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const pick = !employee;
  useEffect(() => {
    if (pick) listWorkingEmployees().then((all) => setEmployees(all.filter((candidate) => !isRemote(candidate)))).catch(() => setEmployees([]));
  }, [pick]);

  const set = (patch: Partial<OneTimeWakeForm>) => { setTouched(true); setForm((current) => ({ ...current, ...patch })); };
  const problem = employeeId ? oneTimeWakeError(form) : 'Choose an employee.';

  async function submit(event: FormEvent) {
    event.preventDefault();
    setTouched(true);
    if (problem || busy) return;
    setBusy(true);
    setError('');
    try {
      onScheduled(await scheduleWake(oneTimeWakeBody(form, employeeId)));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The wake was not set.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={employee ? t('Wake {{name}} once', { name: employee.name }) : t('Wake an employee once')} onClose={onClose} dismissible={!busy}
      subtitle={t('It wakes one time and looks at what you write. For something it should look after again and again, add a standing order.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form={id} className="btn btn-primary" disabled={!!problem || busy} title={problem ? t(problem) : undefined}>{busy ? t('Saving...') : t('Set the wake')}</button>
        </>
      )}>
      <form id={id} className="form-stack" onSubmit={(event) => void submit(event)}>
        {pick && (
          <label className="form-field"><span>{t('Employee')}</span>
            <select value={employeeId} onChange={(event) => { setTouched(true); setEmployeeId(event.target.value); }} disabled={busy || !employees}>
              <option value="">{employees ? t('Choose an employee') : t('Loading...')}</option>
              {employees?.map((candidate) => <option key={candidate.id} value={candidate.id} data-i18n-skip="true">{employeeLabel(candidate)}</option>)}
            </select>
          </label>
        )}
        <label className="form-field"><span>{t('What it should look at or do')}</span>
          <textarea rows={4} value={form.note} maxLength={ONE_TIME_NOTE_LENGTH} autoFocus={!pick} onChange={(event) => set({ note: event.target.value })} disabled={busy} placeholder={t('Example: Check that the release is still healthy, and tell me what you find.')} />
        </label>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('When')}</span>
            <select value={form.after} onChange={(event) => set({ after: event.target.value })} disabled={busy}>
              {ONE_TIME_DELAYS.map((minutes) => <option key={minutes} value={minutes}>{t('In {{time}}', { time: intervalText(t, minutes) })}</option>)}
              <option value="at">{t('At a time I choose')}</option>
            </select>
          </label>
          {form.after === 'at' && <label className="form-field"><span>{t('Time')}</span><input type="datetime-local" value={form.at} onChange={(event) => set({ at: event.target.value })} disabled={busy} /></label>}
        </div>
        {problem && touched && <p className="form-error" role="status">{t(problem)}</p>}
        {error && <div className="alert alert-error" role="alert">{error}</div>}
      </form>
    </DialogShell>
  );
}
