import { useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, createStandingOrder, listPipelines, listVessels, updateStandingOrder } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, StandingOrder } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import { isRemote } from '../../lib/remoteAgents';
import { standingOrderBody, standingOrderForm, standingOrderFormError, type StandingOrderForm } from '../../lib/standingOrders';
import { WORK_CHOICE_HINT } from '../../lib/workChoice';
import WorkSelect from '../employees/WorkSelect';
import DialogShell from '../shared/DialogShell';
import OrderFields from './OrderFields';

interface OrderFormDialogProps {
  /** The stored order, or null to write a new one. */
  order: StandingOrder | null;
  /** The employee of a new order when the screen already knows it. */
  employee?: Pick<Employee, 'id' | 'name'>;
  /** The bounds in force for a stored order, in minutes. */
  bounds?: { min: number; max: number };
  onClose: () => void;
  onSaved: (order: StandingOrder) => void;
}

/** Write a standing order in plain words, or change one. */
export default function OrderFormDialog({ order, employee, bounds, onClose, onSaved }: OrderFormDialogProps) {
  const { t } = useLocale();
  const [form, setForm] = useState<StandingOrderForm>(() => standingOrderForm(order, employee?.id, bounds));
  const [employees, setEmployees] = useState<Employee[] | null>(null);
  const [vessels, setVessels] = useState<{ id: string; name: string }[]>([]);
  const [pipelines, setPipelines] = useState<{ id: string; name: string }[]>([]);
  const [busy, setBusy] = useState(false);
  const [touched, setTouched] = useState(false);
  const [error, setError] = useState('');
  const set = (patch: Partial<StandingOrderForm>) => { setTouched(true); setForm((current) => ({ ...current, ...patch })); };
  const problem = standingOrderFormError(form);
  const pickEmployee = !order && !employee;
  const dispatches = form.action === 'Dispatch';

  useEffect(() => {
    if (!pickEmployee && !dispatches) return;
    listWorkingEmployees().then((all) => setEmployees(all.filter((candidate) => !isRemote(candidate)))).catch(() => setEmployees([]));
  }, [pickEmployee, dispatches]);
  useEffect(() => {
    if (!dispatches) return;
    listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined);
    listAll(listPipelines).then((page) => setPipelines(page.objects)).catch(() => undefined);
  }, [dispatches]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    try {
      setBusy(true);
      setError('');
      const body = standingOrderBody(form, order);
      onSaved(order ? await updateStandingOrder(order.id, body) : await createStandingOrder(body));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The standing order could not be saved.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open size="lg" title={order ? t('Edit {{name}}', { name: order.definition.title }) : employee ? t('New standing order for {{name}}', { name: employee.name }) : t('New standing order')} onClose={onClose} dismissible={!busy}
      subtitle={t('A duty that the employee keeps without being asked.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="order-form" className="btn btn-primary" disabled={!!problem || busy} title={problem ? t(problem) : undefined}>{busy ? t('Saving...') : order ? t('Save') : t('Add standing order')}</button>
        </>
      )}>
      <form id="order-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        {pickEmployee && (
          <label className="form-field"><span>{t('Who keeps it')}</span>
            <select value={form.employeeId} onChange={(event) => set({ employeeId: event.target.value })} disabled={busy || !employees}>
              <option value="">{employees ? t('Choose an employee') : t('Loading...')}</option>
              {employees?.map((candidate) => <option key={candidate.id} value={candidate.id}>{employeeLabel(candidate)}</option>)}
            </select>
          </label>
        )}
        <OrderFields form={form} onChange={set} busy={busy} autoFocus={!pickEmployee} />
        <details open={form.action === 'Dispatch' || undefined}>
          <summary>{t('More choices')}</summary>
          <div className="form-stack">
            <label className="form-field"><span>{t('What a wake does')}</span>
              <select value={form.action} onChange={(event) => set({ action: event.target.value as StandingOrderForm['action'] })} disabled={busy}>
                <option value="Wake">{t('Wakes the employee, which decides what to do')}</option>
                <option value="Dispatch">{t('Sends the same work to a vessel each time')}</option>
              </select>
            </label>
            {dispatches && (
              <>
                <div className="form-grid-2">
                  <label className="form-field"><span>{t('Vessel')}</span><select value={form.vesselId} onChange={(event) => set({ vesselId: event.target.value })} disabled={busy}><option value="">{t('Choose a vessel')}</option>{vessels.map((vessel) => <option key={vessel.id} value={vessel.id}>{vessel.name}</option>)}</select></label>
                  <label className="form-field"><span>{t('Who does the work')}</span><WorkSelect employees={employees ?? []} pipelines={pipelines.map((pipeline) => ({ value: pipeline.name, label: pipeline.name }))} choice={{ pipeline: form.pipeline, employee: form.workEmployee, duty: form.workDuty }} onChange={(choice) => set({ pipeline: choice.pipeline, workEmployee: choice.employee, workDuty: choice.duty })} disabled={busy} emptyLabel={t('The default pipeline of the vessel')} /><small className="text-dim">{t(WORK_CHOICE_HINT)}</small></label>
                </div>
                <label className="form-field"><span>{t('Instructions for the work')}</span><textarea rows={3} value={form.instructions} onChange={(event) => set({ instructions: event.target.value })} disabled={busy} /></label>
              </>
            )}
          </div>
        </details>
        {order
          ? <label className="form-field"><span>{t('Why you change it (optional)')}</span><input type="text" value={form.reason} onChange={(event) => set({ reason: event.target.value })} disabled={busy} /></label>
          : <label className="checkbox-row"><input type="checkbox" checked={form.start} onChange={(event) => set({ start: event.target.checked })} disabled={busy} /> <span>{t('Turn it on')} <small className="text-dim">{t('It first wakes when its schedule says. To wake it at once, use Wake now on its page.')}</small></span></label>}
        {problem && touched && <p className="form-error" role="status">{t(problem)}</p>}
        {error && <div className="alert alert-error" role="alert">{error}</div>}
      </form>
    </DialogShell>
  );
}
