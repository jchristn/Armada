import { useEffect, useId, useMemo, useRef, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { apiErrorMessage, createExecutive, listCaptains, listExecutiveTemplates, listFleets, listUsers, listVessels, previewExecutive } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityKind, Captain, ExecutivePreview, ExecutiveTemplate, Fleet, StandingOrderDefinition, UserMaster, Vessel } from 'armada-ai-client/types/models';
import AuthorityPreviewPanel from '../components/executives/AuthorityPreviewPanel';
import ChoiceList from '../components/executives/ChoiceList';
import OrderFields from '../components/orders/OrderFields';
import PageHeader from '../components/shared/PageHeader';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { executivePath, EXECUTIVES_PATH } from '../lib/askNavigation';
import { choiceProblem, executiveBody, executiveErrorText, executiveForm, executiveReadyText, formProblem, needsPlace, PERMISSION_TEXT, PERMISSIONS, permissionsOf, STARTING_POINTS, startingPointOf, type ExecutiveForm, type FormProblem, type ShipBy } from '../lib/executives';
import { scheduleText, standingOrderBody, templateOrderForm, type StandingOrderForm } from '../lib/standingOrders';

const PREVIEW_DELAY_MS = 300;

/** Create an executive: who it is, what it may do without asking, where, and with whom, with a preview that follows each choice. */
export default function ExecutiveCreate() {
  const { t } = useLocale();
  const id = useId();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const mayNameOwner = isAdmin || isTenantAdmin;
  const [form, setForm] = useState<ExecutiveForm>(executiveForm);
  const [templates, setTemplates] = useState<ExecutiveTemplate[]>([]);
  const [fleets, setFleets] = useState<Fleet[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [users, setUsers] = useState<UserMaster[]>([]);
  const [preview, setPreview] = useState<ExecutivePreview | null>(null);
  const [previewError, setPreviewError] = useState('');
  const [problem, setProblem] = useState<FormProblem | null>(null);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const formRef = useRef<HTMLFormElement>(null);

  useEffect(() => {
    let cancelled = false;
    Promise.all([listExecutiveTemplates(), listAll(listFleets), listAll(listVessels), listAll(listCaptains)])
      .then(([templateRows, fleetRows, vesselRows, captainRows]) => {
        if (cancelled) return;
        setTemplates(templateRows.templates);
        setFleets(fleetRows.objects);
        setVessels(vesselRows.objects);
        setCaptains(captainRows.objects);
      })
      .catch((err: unknown) => { if (!cancelled) setError(apiErrorMessage(err, t('Failed to load the choices for this form. Close it and try again.'))); });
    return () => { cancelled = true; };
  }, [t]);

  useEffect(() => {
    if (!mayNameOwner) return;
    // Without the list the person who creates it stays the owner.
    listAll(listUsers).then((page) => setUsers(page.objects)).catch(() => {});
  }, [mayNameOwner]);

  const missing = choiceProblem(form);
  const { template, permissions, headcount, anyPlace, fleetIds, vesselIds, anyCaptain, captainIds } = form;
  // Typing a name does not change what it may do, so it asks for no new preview.
  const previewBody = useMemo(
    () => (missing ? null : { ...executiveBody({ ...executiveForm(), template, permissions, headcount, anyPlace, fleetIds, vesselIds, anyCaptain, captainIds }) }),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [missing?.field, template, permissions, headcount, anyPlace, fleetIds, vesselIds, anyCaptain, captainIds],
  );

  useEffect(() => {
    if (!previewBody) return;
    let cancelled = false;
    const timer = window.setTimeout(() => {
      previewExecutive(previewBody)
        .then((result) => { if (!cancelled) { setPreview(result); setPreviewError(''); } })
        .catch((err: unknown) => { if (!cancelled) { setPreview(null); setPreviewError(apiErrorMessage(err, t('The preview could not be loaded.'))); } });
    }, PREVIEW_DELAY_MS);
    return () => { cancelled = true; window.clearTimeout(timer); };
  }, [previewBody, t]);

  const point = startingPointOf(form.permissions);
  const shipBy: ShipBy = form.permissions.includes('Land') ? 'Land' : 'OpenPullRequest';
  const chosen = templates.find((row) => row.id === form.template);
  const set = (change: Partial<ExecutiveForm>) => { setForm({ ...form, ...change }); setProblem(null); };
  const setOrder = (patch: Partial<StandingOrderForm>) => { setForm((current) => ({ ...current, order: current.order && { ...current.order, ...patch } })); setProblem(null); };
  const orderPreview = form.order && standingOrderBody(form.order, null);
  const toggle = (kind: AuthorityKind) => set({ permissions: form.permissions.includes(kind) ? form.permissions.filter((other) => other !== kind) : [...form.permissions, kind] });
  const problemOf = (field: FormProblem['field']) => problem?.field === field && <p id={`${id}-${field}-problem`} className="form-error" role="alert">{t(problem.message)}</p>;

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    const wrong = formProblem(form);
    setProblem(wrong);
    if (wrong) {
      formRef.current?.querySelector<HTMLElement>(`[data-field="${wrong.field}"] :is(input, summary)`)?.focus();
      return;
    }

    try {
      setSaving(true);
      setError('');
      const made = await createExecutive(executiveBody(form));
      pushToast('success', executiveReadyText(form, made.name, t));
      navigate(executivePath(made.id));
    } catch (err: unknown) {
      setError(executiveErrorText(err, t));
      setSaving(false);
    }
  }

  return (
    <div>
      <PageHeader breadcrumb={[{ label: t('Executives'), to: EXECUTIVES_PATH }, { label: t('New executive') }]} title={t('New executive')}
        subtitle={t('An executive is an agent you talk to. It plans, gives work to captains and reports back to you. You decide what it may do without asking.')} />
      <div className="executive-create">
        <form ref={formRef} className="executive-create-form" onSubmit={(event) => void handleSubmit(event)} noValidate>
          <section className="card">
            <h3>{t('Who is it?')}</h3>
            <fieldset className="form-fieldset choice-cards">
              <legend>{t('Start from')}</legend>
              <label className="choice-card">
                <input type="radio" name={`${id}-template`} checked={form.template === ''} onChange={() => set({ template: '', order: null })} />
                <span><strong>{t('Blank')}</strong><span className="text-dim">{t('General instructions. You describe the job.')}</span></span>
              </label>
              {templates.map((row) => (
                <label key={row.id} className="choice-card">
                  <input type="radio" name={`${id}-template`} checked={form.template === row.id} onChange={() => set({ template: row.id, order: row.standingOrder ? templateOrderForm(row.standingOrder, t) : null })} />
                  <span><strong>{t(row.title)}</strong><span className="text-dim">{t(row.description)}</span></span>
                </label>
              ))}
            </fieldset>
            <div className="form-field" data-field="name">
              <label htmlFor={`${id}-name`}>{t('Name')}</label>
              <input id={`${id}-name`} value={form.name} onChange={(e) => set({ name: e.target.value })} required aria-invalid={problem?.field === 'name'} aria-describedby={problem?.field === 'name' ? `${id}-name-problem` : undefined} autoComplete="off" />
              {problemOf('name')}
            </div>
            <details>
              <summary>{t('Title, description and owner')}</summary>
              <div className="form-field">
                <label htmlFor={`${id}-title`}>{t('Job title')}</label>
                <input id={`${id}-title`} value={form.title} placeholder={chosen?.title} onChange={(e) => set({ title: e.target.value })} />
              </div>
              <div className="form-field">
                <label htmlFor={`${id}-description`}>{t('Description')}</label>
                <textarea id={`${id}-description`} rows={3} value={form.description} placeholder={chosen?.description} onChange={(e) => set({ description: e.target.value })} />
              </div>
              {mayNameOwner && users.length > 0 && (
                <div className="form-field">
                  <label htmlFor={`${id}-owner`}>{t('Who does it answer to?')}</label>
                  <select id={`${id}-owner`} value={form.ownerUserId} onChange={(e) => set({ ownerUserId: e.target.value })}>
                    <option value="">{t('You')}</option>
                    {users.filter((row) => row.active && row.id !== user?.user?.id && row.tenantId === user?.user?.tenantId).map((row) => <option key={row.id} value={row.id}>{row.email}</option>)}
                  </select>
                  <span className="text-dim form-help">{t('This person gets its questions and approves what it asks for.')}</span>
                </div>
              )}
            </details>
          </section>

          <section className="card">
            <h3>{t('What may it do without asking?')}</h3>
            <fieldset className="form-fieldset choice-cards">
              <legend>{t('Pick a starting point. You can change it later.')}</legend>
              {STARTING_POINTS.map((row) => (
                <label key={row.key} className="choice-card">
                  <input type="radio" name={`${id}-point`} checked={point === row.key} onChange={() => set({ permissions: permissionsOf(row.key, shipBy) })} />
                  <span><strong>{t(row.name)}</strong><span className="text-dim">{t(row.detail)}</span></span>
                </label>
              ))}
            </fieldset>
            {point === null && <p className="text-dim" role="status">{t('You chose your own mix of permissions below.')}</p>}
            {point === 'Ship' && (
              <fieldset className="form-fieldset">
                <legend>{t('How does finished work get out?')}</legend>
                <label className="checkbox-row"><input type="radio" name={`${id}-ship`} checked={shipBy === 'OpenPullRequest'} onChange={() => set({ permissions: permissionsOf('Ship') })} /><span>{t('It opens a pull request, and a person merges it')}</span></label>
                <label className="checkbox-row"><input type="radio" name={`${id}-ship`} checked={shipBy === 'Land'} onChange={() => set({ permissions: permissionsOf('Ship', 'Land') })} /><span>{t('It merges into the main branch itself')}</span></label>
              </fieldset>
            )}
            {form.permissions.includes('Hire') && (
              <div className="form-field executive-create-number" data-field="headcount">
                <label htmlFor={`${id}-headcount`}>{t('How many employees may it have?')}</label>
                <input id={`${id}-headcount`} type="number" min={1} value={form.headcount} onChange={(e) => set({ headcount: e.target.value })} aria-invalid={problem?.field === 'headcount'} />
                {problemOf('headcount')}
              </div>
            )}
            <details>
              <summary>{t('Choose each permission yourself')}</summary>
              <ul className="duty-picker-list">
                {PERMISSIONS.map((kind) => (
                  <li key={kind} className="duty-picker-row">
                    <input id={`${id}-${kind}`} type="checkbox" checked={form.permissions.includes(kind)} onChange={() => toggle(kind)} aria-describedby={`${id}-${kind}-text`} />
                    <div className="duty-picker-text">
                      <label htmlFor={`${id}-${kind}`}>{t(PERMISSION_TEXT[kind].name)}</label>
                      <span id={`${id}-${kind}-text`} className="text-dim">{t(PERMISSION_TEXT[kind].detail)}</span>
                    </div>
                  </li>
                ))}
              </ul>
            </details>
          </section>

          {needsPlace(form) && (
            <section className="card" data-field="place">
              <h3>{t('Where may it work?')}</h3>
              <label className="checkbox-row"><input type="radio" name={`${id}-place`} checked={!form.anyPlace} onChange={() => set({ anyPlace: false })} /><span>{t('Only where I choose')}</span></label>
              <label className="checkbox-row"><input type="radio" name={`${id}-place`} checked={form.anyPlace} onChange={() => set({ anyPlace: true })} /><span>{t('Everywhere, repositories added later included')}</span></label>
              {!form.anyPlace && (
                <div className="form-grid-2">
                  <ChoiceList legend={t('Vessels (repositories)')} choices={vessels} selected={form.vesselIds} onChange={(ids) => set({ vesselIds: ids })} empty={t('No repositories yet.')} />
                  <ChoiceList legend={t('Fleets (groups of repositories)')} choices={fleets} selected={form.fleetIds} onChange={(ids) => set({ fleetIds: ids })} empty={t('No fleets yet.')} />
                </div>
              )}
              {problemOf('place')}
            </section>
          )}

          <section className="card" data-field="captains">
            <h3>{t('Which captains may it use?')}</h3>
            <p className="text-dim">{t('Captains are the coding agents that run on your computers. The executive runs on them and gives them work.')}</p>
            <label className="checkbox-row"><input type="radio" name={`${id}-captains`} checked={form.anyCaptain} onChange={() => set({ anyCaptain: true })} /><span>{t('Any captain')}</span></label>
            <label className="checkbox-row"><input type="radio" name={`${id}-captains`} checked={!form.anyCaptain} onChange={() => set({ anyCaptain: false })} /><span>{t('Only the captains I choose')}</span></label>
            {!form.anyCaptain && <ChoiceList legend={t('Captains')} choices={captains.map((captain) => ({ id: captain.id, name: captain.name, note: captain.runtime }))} selected={form.captainIds} onChange={(ids) => set({ captainIds: ids })} empty={t('No captains yet.')} />}
            {problemOf('captains')}
          </section>

          <section className="card" data-field="order">
            <h3>{t('What does it look after by itself?')}</h3>
            {!form.order ? <p className="text-dim">{t('Nothing yet. It works only when somebody talks to it. You can add a standing order after you create it.')}</p> : (
              <>
                <p className="text-dim">{t('This standing order comes with the template. Without one, it works only when somebody talks to it.')}</p>
                <p><strong>{form.order.title}</strong> <span className="text-dim">{scheduleText(t, orderPreview as StandingOrderDefinition)}</span><br />{form.order.objective}</p>
                <label className="checkbox-row"><input type="checkbox" checked={form.order.start} onChange={(event) => setOrder({ start: event.target.checked })} /><span>{t('Start it as soon as the executive is created')}</span></label>
                <p className="text-dim">{form.order.start ? t('Each wake runs an agent and uses your allowance. You can pause it at any time.') : t('It is kept as a draft and wakes nobody until you start it.')}</p>
                <details>
                  <summary>{t('Read it in full or change it')}</summary>
                  <div className="form-stack"><OrderFields form={form.order} onChange={setOrder} busy={saving} /></div>
                </details>
              </>
            )}
            {problemOf('order')}
          </section>

          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <div className="executive-create-actions">
            <button type="submit" className="btn btn-primary" disabled={saving}>{saving ? t('Creating...') : t('Create executive')}</button>
            <Link className="btn" to={EXECUTIVES_PATH}>{t('Cancel')}</Link>
            {form.permissions.length > 0 && <span className="text-dim">{t('You are asked for your password, because it may act without asking.')}</span>}
          </div>
        </form>

        <aside className="card executive-create-preview" aria-labelledby={`${id}-preview`}>
          <h3 id={`${id}-preview`}>{t('What this means')}</h3>
          {missing ? <p className="text-dim" role="status">{t(missing.message)}</p>
            : previewError ? <div className="alert alert-error">{previewError}</div>
              : preview ? <AuthorityPreviewPanel preview={preview} captains={preview.captains} /> : <p className="text-dim">{t('Loading...')}</p>}
        </aside>
      </div>
    </div>
  );
}
