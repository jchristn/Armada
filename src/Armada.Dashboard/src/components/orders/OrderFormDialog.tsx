import { useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, createStandingOrder, listPipelines, listVessels, updateStandingOrder } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, StandingOrder } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import { isRemote } from '../../lib/remoteAgents';
import { CRON_REPEAT_TEXT, intervalText, standingOrderBody, standingOrderForm, standingOrderFormError, type CronRepeat, type StandingOrderForm } from '../../lib/standingOrders';
import DialogShell from '../shared/DialogShell';
import TimeZoneInput from '../shared/TimeZoneInput';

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

  useEffect(() => {
    if (!pickEmployee) return;
    listWorkingEmployees().then((all) => setEmployees(all.filter((candidate) => !isRemote(candidate)))).catch(() => setEmployees([]));
  }, [pickEmployee]);
  const dispatches = form.action === 'Dispatch';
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

  const min = Number(form.minMinutes);
  const max = Number(form.maxMinutes);
  const minutes = (key: 'minMinutes' | 'maxMinutes', label: string) => (
    <label className="form-field"><span>{label}</span>
      <input type="number" min={5} max={10080} step={1} value={form[key]} onChange={(event) => set({ [key]: event.target.value })} disabled={busy} />
      {Number(form[key]) >= 60 && <small className="text-dim">{intervalText(t, Number(form[key]))}</small>}
    </label>
  );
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
        <label className="form-field"><span>{t('What it watches or does')}</span>
          <textarea rows={4} value={form.objective} onChange={(event) => set({ objective: event.target.value })} disabled={busy} autoFocus={!pickEmployee} placeholder={t('Example: Look at the main branch. If the build is broken, find out why and have it fixed.')} />
        </label>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('What healthy looks like (optional)')}</span>
            <textarea rows={2} value={form.healthy} onChange={(event) => set({ healthy: event.target.value })} disabled={busy} placeholder={t('Example: The build is green.')} />
            <small className="text-dim">{t('When it finds this, it ends quietly and tells nobody.')}</small>
          </label>
          <label className="form-field"><span>{t('What it may do (optional)')}</span>
            <textarea rows={2} value={form.mayDo} onChange={(event) => set({ mayDo: event.target.value })} disabled={busy} placeholder={t('Example: Dispatch a fix. Never change the release branch.')} />
            <small className="text-dim">{t('Its permissions still apply. This cannot give it more.')}</small>
          </label>
        </div>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('Who it tells (optional)')}</span><input type="text" value={form.escalateTo} onChange={(event) => set({ escalateTo: event.target.value })} disabled={busy} placeholder={t('Example: The head of engineering')} /></label>
          <label className="form-field"><span>{t('Title (optional)')}</span><input type="text" value={form.title} onChange={(event) => set({ title: event.target.value })} disabled={busy} placeholder={t('The first line of the text above')} /></label>
        </div>
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('When it wakes')}</legend>
          <label className="checkbox-row"><input type="radio" name="order-schedule" checked={form.schedule === 'Interval'} onChange={() => set({ schedule: 'Interval' })} /> <span>{t('As often as needed')}</span></label>
          <label className="checkbox-row"><input type="radio" name="order-schedule" checked={form.schedule === 'Cron'} onChange={() => set({ schedule: 'Cron' })} /> <span>{t('At set times')}</span></label>
          {form.schedule === 'Interval' ? (
            <>
              <div className="form-grid-2">
                {minutes('minMinutes', t('At the soonest after (minutes)'))}
                {minutes('maxMinutes', t('At the latest after (minutes)'))}
              </div>
              {!problem && min < max && <p className="text-dim">{t('While it finds nothing, it waits longer each time: from {{min}} up to {{max}}.', { min: intervalText(t, min), max: intervalText(t, max) })}</p>}
            </>
          ) : (
            <div className="form-grid-2">
              <label className="form-field"><span>{t('Days')}</span>
                <select value={form.repeat} onChange={(event) => set({ repeat: event.target.value as CronRepeat })}>
                  {(Object.keys(CRON_REPEAT_TEXT) as CronRepeat[]).map((repeat) => <option key={repeat} value={repeat}>{t(CRON_REPEAT_TEXT[repeat])}</option>)}
                </select>
              </label>
              {form.repeat === 'custom'
                ? <label className="form-field"><span>{t('Cron expression')}</span><input type="text" className="mono" value={form.cronExpression} onChange={(event) => set({ cronExpression: event.target.value })} placeholder="0 8 1 * *" spellCheck={false} /><small className="text-dim">{t('Minute, hour, day, month, weekday.')}</small></label>
                : <label className="form-field"><span>{t('Time')}</span><input type="time" value={form.time} onChange={(event) => set({ time: event.target.value })} /></label>}
              <TimeZoneInput label={t('Time zone')} value={form.timeZone} onChange={(timeZone) => set({ timeZone })} />
            </div>
          )}
          <label className="checkbox-row"><input type="checkbox" checked={form.runMissed} onChange={(event) => set({ runMissed: event.target.checked })} /> <span>{t('If Armada was off when it was due, wake once as soon as it is back')}</span></label>
        </fieldset>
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
                  <label className="form-field"><span>{t('Pipeline')}</span><select value={form.pipeline} onChange={(event) => set({ pipeline: event.target.value })} disabled={busy}><option value="">{t('The default of the vessel')}</option>{pipelines.map((pipeline) => <option key={pipeline.id} value={pipeline.name}>{pipeline.name}</option>)}</select></label>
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
