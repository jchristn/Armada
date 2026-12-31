import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, createTrigger, enumerateChatLinks, enumerateStandingOrders, listPipelines, listVessels, updateTrigger } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityKind, ChatLink, Employee, ObjectiveKind, ObjectivePriority, StandingOrder, Trigger, TriggerIntakeAction, TriggerKind, TriggerLabelMapping } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { OBJECTIVE_KINDS, OBJECTIVE_PRIORITIES } from '../../lib/backlogUtils';
import { CHAT_PATH, chatChannelName, DIRECT_CHANNEL } from '../../lib/chat';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import { PERMISSION_TEXT } from '../../lib/executives';
import { isRemote } from '../../lib/remoteAgents';
import { ARMADA_EVENT_SUGGESTIONS, eventList, GITHUB_EVENTS, INTAKE_ACTION_TEXT, TRIGGER_KIND_TEXT, targetKinds, TRIGGER_TARGET_TEXT, triggerBody, triggerForm, triggerFormError, type TriggerForm } from '../../lib/triggers';
import { useAuthorityItems } from '../../lib/useAuthorityItems';
import { userLabel, useUsers } from '../../lib/useUserNames';
import { WORK_CHOICE_HINT } from '../../lib/workChoice';
import WorkSelect from '../employees/WorkSelect';
import DialogShell from '../shared/DialogShell';

interface TriggerFormDialogProps {
  trigger: Trigger | null;
  /** What a new trigger starts when the screen already knows it. */
  defaults?: { employeeId?: string; standingOrderId?: string };
  onClose: () => void;
  /** `secret` is there once, when Armada made a new signing secret. */
  onSaved: (trigger: Trigger, secret: string | null) => void;
}

/** Add a trigger or change one: what it listens to, what it starts and how much that work may do. */
export default function TriggerFormDialog({ trigger, defaults, onClose, onSaved }: TriggerFormDialogProps) {
  const { t } = useLocale();
  const [form, setForm] = useState<TriggerForm>(() => triggerForm(trigger, defaults));
  const [labels, setLabels] = useState<TriggerLabelMapping[]>(() => (trigger?.labelMappings ?? []).map((mapping) => ({ ...mapping })));
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [orders, setOrders] = useState<StandingOrder[]>([]);
  const [vessels, setVessels] = useState<{ id: string; name: string }[]>([]);
  const [pipelines, setPipelines] = useState<{ id: string; name: string }[]>([]);
  const [channels, setChannels] = useState<ChatLink[] | null>(null);
  const users = useUsers();
  const [touched, setTouched] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const set = (patch: Partial<TriggerForm>) => { setTouched(true); setForm((current) => ({ ...current, ...patch })); };

  useEffect(() => {
    listWorkingEmployees().then((all) => setEmployees(all.filter((employee) => !isRemote(employee)))).catch(() => undefined);
    listAll(enumerateStandingOrders).then((page) => setOrders(page.objects)).catch(() => undefined);
    listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined);
    listAll(enumerateChatLinks).then((page) => setChannels(page.objects.filter((link) => link.kind === 'Office' && link.channelId !== DIRECT_CHANNEL))).catch(() => undefined);
    listAll(listPipelines).then((page) => setPipelines(page.objects)).catch(() => undefined);
  }, []);

  const problem = triggerFormError(form);
  const worker = form.targetKind === 'StandingOrder' ? orders.find((order) => order.id === form.standingOrderId)?.employeeId ?? (form.standingOrderId ? form.employeeId : '') : form.employeeId;
  const { items } = useAuthorityItems(worker ? [worker] : NOBODY);
  const held = [...new Set([...items.filter((item) => item.employeeId === worker && item.state === 'Active').map((item) => item.kind), ...form.authorityKinds])];
  const makesObjectives = form.kind === 'GitHub' && form.targetKind === 'IntakeRule' && form.intakeAction === 'CreateObjective';

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    const body = { ...triggerBody(form, trigger), ...(form.kind === 'GitHub' ? { labelMappings: makesObjectives ? labels.filter((mapping) => mapping.label.trim()) : [] } : {}) };
    try {
      setBusy(true);
      setError('');
      const result = trigger ? await updateTrigger(trigger.id, body) : await createTrigger(body);
      onSaved(result.trigger, result.signingSecret);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The trigger could not be saved.')));
      setBusy(false);
    }
  }

  const toggle = <T extends string>(list: T[], value: T, on: boolean) => (on ? [...list, value] : list.filter((entry) => entry !== value));
  return (
    <DialogShell open size="lg" title={trigger ? t('Edit {{name}}', { name: trigger.name }) : t('New trigger')} onClose={onClose} dismissible={!busy}
      subtitle={t('A trigger starts work when something happens, without waiting for a schedule.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="trigger-form" className="btn btn-primary" disabled={!!problem || busy} title={problem ? t(problem) : undefined}>{busy ? t('Saving...') : trigger ? t('Save') : t('Add trigger')}</button>
        </>
      )}>
      <form id="trigger-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        <label className="form-field"><span>{t('Name')}</span><input type="text" value={form.name} onChange={(event) => set({ name: event.target.value })} disabled={busy} /></label>
        <fieldset className="form-fieldset" disabled={busy || !!trigger}>
          <legend>{t('What it listens to')}</legend>
          {(Object.keys(TRIGGER_KIND_TEXT) as TriggerKind[]).map((kind) => (
            <label key={kind} className="checkbox-row"><input type="radio" name="trigger-kind" checked={form.kind === kind} onChange={() => set({ kind, filter: '', ...(targetKinds(kind).includes(form.targetKind) ? {} : { targetKind: 'Employee' as const }) })} /> <span><strong>{t(TRIGGER_KIND_TEXT[kind].name)}</strong> <span className="text-dim">{t(TRIGGER_KIND_TEXT[kind].detail)}</span></span></label>
          ))}
          {trigger && <p className="text-dim">{t('This does not change. Add another trigger to listen to something else.')}</p>}
        </fieldset>
        {form.kind === 'GitHub' && (
          <>
            <fieldset className="form-fieldset" disabled={busy}>
              <legend>{t('GitHub events')}</legend>
              {GITHUB_EVENTS.map((event) => <label key={event.id} className="checkbox-row"><input type="checkbox" checked={form.githubEvents.includes(event.id)} onChange={(change) => set({ githubEvents: toggle(form.githubEvents, event.id, change.target.checked) })} /> <span>{t(event.label)}</span></label>)}
              {form.githubEvents.length === 0 && <p className="text-dim">{t('With none chosen it takes all five.')}</p>}
            </fieldset>
            <label className="form-field"><span>{t('Only this repository (optional)')}</span><input type="text" value={form.filter} onChange={(event) => set({ filter: event.target.value })} disabled={busy} placeholder="owner/name" spellCheck={false} /></label>
          </>
        )}
        {form.kind === 'Event' && (
          <div className="form-grid-2">
            <label className="form-field"><span>{t('Events')}</span><input type="text" className="mono" value={form.eventTypes} onChange={(event) => set({ eventTypes: event.target.value })} disabled={busy} placeholder="mission.failed, pool.*" spellCheck={false} />
              <small className="act-permission">{ARMADA_EVENT_SUGGESTIONS.filter((name) => !eventList(form.eventTypes).includes(name)).map((name) => <button key={name} type="button" className="btn-link mono" disabled={busy} onClick={() => set({ eventTypes: [...eventList(form.eventTypes), name].join(', ') })} aria-label={t('Add {{name}}', { name })}>{name}</button>)}</small>
            </label>
            <label className="form-field"><span>{t('Only this vessel (optional)')}</span><select value={form.filter} onChange={(event) => set({ filter: event.target.value })} disabled={busy}><option value="">{t('Every vessel')}</option>{vessels.map((vessel) => <option key={vessel.id} value={vessel.id}>{vessel.name}</option>)}</select></label>
          </div>
        )}
        {form.kind === 'Chat' && (
          <>
            <label className="form-field"><span>{t('Channel')}</span><select value={form.chatLinkId} onChange={(event) => set({ chatLinkId: event.target.value })} disabled={busy}><option value="">{t('Choose the channel.')}</option>{(channels ?? []).map((link) => { const name = employees.find((employee) => employee.id === link.employeeId)?.name; return <option key={link.id} value={link.id}>{`${chatChannelName(link, t)}${name ? ` (${name})` : ''}`}</option>; })}</select></label>
            {channels?.length === 0 && <p className="text-dim">{t('No channel is linked to talk to an executive. Link one first.')} <Link to={CHAT_PATH}>{t('Chat')}</Link></p>}
            <div className="form-grid-2">
              <label className="form-field"><span>{t('Only from this person (optional)')}</span><select value={form.chatSender} onChange={(event) => set({ chatSender: event.target.value })} disabled={busy}><option value="">{t('Everybody whom the link allows')}</option>{form.chatSender && !users.some((user) => user.id === form.chatSender) && <option value={form.chatSender}>{form.chatSender}</option>}{users.map((user) => <option key={user.id} value={user.id}>{userLabel(user)}</option>)}</select></label>
              <label className="form-field"><span>{t('Only with one of these words (optional)')}</span><input type="text" value={form.filter} onChange={(event) => set({ filter: event.target.value })} disabled={busy} /><small className="text-dim">{t('With commas between them, such as: outage, server down')}</small></label>
            </div>
          </>
        )}
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('What it starts')}</legend>
          {targetKinds(form.kind).map((kind) => (
            <label key={kind} className="checkbox-row"><input type="radio" name="trigger-target" checked={form.targetKind === kind} onChange={() => set({ targetKind: kind, authorityKinds: [] })} /> <span><strong>{t(TRIGGER_TARGET_TEXT[kind].name)}</strong> <span className="text-dim">{t(TRIGGER_TARGET_TEXT[kind].detail)}</span></span></label>
          ))}
          {form.targetKind === 'IntakeRule' && (
            <label className="form-field"><span>{t('What to do with it')}</span><select value={form.intakeAction} onChange={(event) => set({ intakeAction: event.target.value as TriggerIntakeAction })}>{(Object.keys(INTAKE_ACTION_TEXT) as TriggerIntakeAction[]).map((action) => <option key={action} value={action}>{t(INTAKE_ACTION_TEXT[action])}</option>)}</select></label>
          )}
          {form.targetKind === 'StandingOrder' ? (
            <label className="form-field"><span>{t('Standing order')}</span><select value={form.standingOrderId} onChange={(event) => set({ standingOrderId: event.target.value, authorityKinds: [] })}><option value="">{t('Choose a standing order')}</option>{orders.map((order) => <option key={order.id} value={order.id}>{`${order.definition.title} (${order.employeeName ?? order.employeeId})`}</option>)}</select></label>
          ) : (
            <label className="form-field"><span>{t('Employee')}</span><select value={form.employeeId} onChange={(event) => set({ employeeId: event.target.value, authorityKinds: [] })}><option value="">{t('Choose an employee')}</option>{employees.map((employee) => <option key={employee.id} value={employee.id}>{employeeLabel(employee)}</option>)}</select></label>
          )}
          {(form.targetKind === 'Pipeline' || makesObjectives) && (
            <div className="form-grid-2">
              {form.targetKind === 'Pipeline' && <label className="form-field"><span>{t('Who does the work')}</span><WorkSelect employees={employees} pipelines={pipelines.map((pipeline) => ({ value: pipeline.id, label: pipeline.name }))} choice={{ pipeline: form.pipeline, employee: form.workEmployee, duty: form.workDuty }} onChange={(choice) => set({ pipeline: choice.pipeline, workEmployee: choice.employee, workDuty: choice.duty })} emptyLabel={t('Choose who does the work')} /><small className="text-dim">{t(WORK_CHOICE_HINT)}</small></label>}
              <label className="form-field"><span>{makesObjectives ? t('Vessel (optional)') : t('Vessel')}</span><select value={form.vesselId} onChange={(event) => set({ vesselId: event.target.value })}><option value="">{t('Choose a vessel')}</option>{vessels.map((vessel) => <option key={vessel.id} value={vessel.id}>{vessel.name}</option>)}</select></label>
            </div>
          )}
        </fieldset>
        {makesObjectives && (
          <fieldset className="form-fieldset" disabled={busy}>
            <legend>{t('Labels that set the kind and the priority (optional)')}</legend>
            {labels.map((mapping, index) => {
              const change = (patch: Partial<TriggerLabelMapping>) => setLabels(labels.map((entry, at) => (at === index ? { ...entry, ...patch } : entry)));
              return (
                <div key={index} className="label-mapping">
                  <input type="text" value={mapping.label} onChange={(event) => change({ label: event.target.value })} aria-label={t('Label on GitHub')} placeholder="bug" />
                  <select value={mapping.kind ?? ''} onChange={(event) => change({ kind: (event.target.value || null) as ObjectiveKind | null })} aria-label={t('Kind')}><option value="">{t('Any kind')}</option>{OBJECTIVE_KINDS.map((kind) => <option key={kind} value={kind}>{t(kind)}</option>)}</select>
                  <select value={mapping.priority ?? ''} onChange={(event) => change({ priority: (event.target.value || null) as ObjectivePriority | null })} aria-label={t('Priority')}><option value="">{t('Any priority')}</option>{OBJECTIVE_PRIORITIES.map((priority) => <option key={priority} value={priority}>{priority}</option>)}</select>
                  <button type="button" className="btn btn-sm" onClick={() => setLabels(labels.filter((_, at) => at !== index))} aria-label={t('Remove label {{name}}', { name: mapping.label || String(index + 1) })}>{t('Remove')}</button>
                </div>
              );
            })}
            <button type="button" className="btn btn-sm" onClick={() => setLabels([...labels, { label: '' }])}>+ {t('Label')}</button>
          </fieldset>
        )}
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('What the work may do without asking')}</legend>
          <p className="text-dim">{t('What arrives can come from a stranger. With nothing ticked, the work can read and answer, and asks you before it does anything else.')}</p>
          {!worker ? <p className="text-dim">{t('Choose first what it starts.')}</p> : held.length === 0 ? <p className="text-dim">{t('This employee has no permissions to pass on.')}</p> : held.map((kind: AuthorityKind) => (
            <label key={kind} className="checkbox-row"><input type="checkbox" checked={form.authorityKinds.includes(kind)} onChange={(event) => set({ authorityKinds: toggle(form.authorityKinds, kind, event.target.checked) })} /> <span>{t(PERMISSION_TEXT[kind]?.name ?? kind)}</span></label>
          ))}
          {worker && <Link to={`/employees/${encodeURIComponent(worker)}?tab=authority`} target="_blank" rel="noopener">{t('See its permissions')}</Link>}
        </fieldset>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('At most in a minute')}</span><input type="number" min={1} max={600} value={form.ratePerMinute} onChange={(event) => set({ ratePerMinute: event.target.value })} disabled={busy} /></label>
          <label className="checkbox-row"><input type="checkbox" checked={form.enabled} onChange={(event) => set({ enabled: event.target.checked })} disabled={busy} /> <span>{t('Turned on')}</span></label>
        </div>
        {problem && touched && <p className="form-error" role="status">{t(problem)}</p>}
        {error && <div className="alert alert-error" role="alert">{error}</div>}
      </form>
    </DialogShell>
  );
}

const NOBODY: string[] = [];
