import { useState, type FormEvent } from 'react';
import { apiErrorMessage, registerPeer, updatePeer } from 'armada-ai-client';
import type { A2APeer, Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeLabel } from '../../lib/employees';
import { peerForm, peerFormError, type PeerForm } from '../../lib/peers';
import DutyPicker from '../employees/DutyPicker';
import DialogShell from '../shared/DialogShell';
import PeerScopeText from './PeerScopeText';

interface PeerFormDialogProps {
  /** The stored peer, or null to register one. */
  peer: A2APeer | null;
  employees: readonly Employee[];
  onClose: () => void;
  /** `credential` is there once, for a new peer. */
  onSaved: (peer: A2APeer, credential: string | null) => void;
}

/** Register a peer or change one: whom it may send tasks to, and how many. */
export default function PeerFormDialog({ peer, employees, onClose, onSaved }: PeerFormDialogProps) {
  const { t } = useLocale();
  const [form, setForm] = useState<PeerForm>(() => peerForm(peer));
  const [filter, setFilter] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const set = (patch: Partial<PeerForm>) => setForm({ ...form, ...patch });
  const problem = peerFormError(form);
  const working = employees.filter((employee) => employee.status !== 'Retired');
  const shown = working.filter((employee) => employeeLabel(employee).toLowerCase().includes(filter.trim().toLowerCase()));

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    const body = {
      name: form.name.trim(), description: form.description.trim(), employees: form.employees, duties: form.duties,
      tasksPerHour: Number(form.tasksPerHour), tasksAtOnce: Number(form.tasksAtOnce), tasksPerDay: Number(form.tasksPerDay),
    };
    try {
      setBusy(true);
      setError('');
      if (peer) onSaved(await updatePeer(peer.id, body), null);
      else { const made = await registerPeer(body); onSaved(made.peer, made.credential); }
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The peer could not be saved.')));
      setBusy(false);
    }
  }

  const rate = (key: 'tasksPerHour' | 'tasksAtOnce' | 'tasksPerDay', label: string) => (
    <label className="form-field"><span>{label}</span><input type="number" min={1} step={1} value={form[key]} onChange={(event) => set({ [key]: event.target.value })} disabled={busy} /></label>
  );
  return (
    <DialogShell open size="lg" title={peer ? t('Edit {{name}}', { name: peer.name }) : t('Add a peer')} onClose={onClose} dismissible={!busy}
      subtitle={t('A peer is an agent system outside Armada that may send tasks to the employees you choose.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="peer-form" className="btn btn-primary" disabled={!!problem || busy} title={problem ? t(problem) : undefined}>{busy ? t('Saving...') : peer ? t('Save') : t('Add peer')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="peer-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('Name')}</span><input type="text" value={form.name} onChange={(event) => set({ name: event.target.value })} required disabled={busy} /></label>
          <label className="form-field"><span>{t('Description (optional)')}</span><input type="text" value={form.description} onChange={(event) => set({ description: event.target.value })} disabled={busy} /></label>
        </div>
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('Employees it may send tasks to')}</legend>
          {working.length > 10 && <label className="form-field"><span>{t('Filter by name')}</span><input type="search" value={filter} onChange={(event) => setFilter(event.target.value)} /></label>}
          <ul className="secret-choices">
            {shown.map((employee) => (
              <li key={employee.id}><label className="checkbox-row"><input type="checkbox" checked={form.employees.includes(employee.id)} onChange={(event) => set({ employees: event.target.checked ? [...form.employees, employee.id] : form.employees.filter((id) => id !== employee.id) })} /> <span>{employeeLabel(employee)}</span></label></li>
            ))}
          </ul>
          {shown.length === 0 && <p className="text-dim">{t('No employee has that name.')}</p>}
        </fieldset>
        <DutyPicker value={form.duties} onChange={(duties) => set({ duties })} disabled={busy} legend={t('Or every employee with one of these duties')} help={t('This includes employees you hire or expose later.')} />
        <div className="alert alert-info" aria-live="polite"><PeerScopeText scope={form} employees={employees} /></div>
        <div className="form-grid-2">
          {rate('tasksPerHour', t('Tasks in an hour'))}
          {rate('tasksPerDay', t('Tasks in a day'))}
          {rate('tasksAtOnce', t('Tasks at the same time'))}
        </div>
        {problem && form.name && <p className="form-error" role="status">{t(problem)}</p>}
      </form>
    </DialogShell>
  );
}
