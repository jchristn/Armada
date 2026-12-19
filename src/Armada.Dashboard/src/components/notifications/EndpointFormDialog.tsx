import { useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, createNotificationEndpoint, enumerateSecrets, listNotificationEvents, updateNotificationEndpoint } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { NotificationEndpoint, NotificationEventDefinition, NotificationEventSeverity, Secret } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { endpointBody, endpointForm, endpointFormError, NOTIFICATION_EVENT_TEXT, SEVERITY_TEXT, type EndpointForm } from '../../lib/deliveryPreferences';
import DialogShell from '../shared/DialogShell';

interface EndpointFormDialogProps {
  endpoint: NotificationEndpoint | null;
  onClose: () => void;
  /** `secret` is there once, for a new endpoint. */
  onSaved: (endpoint: NotificationEndpoint, secret: string | null) => void;
}

/** Add an address that Armada tells what happens, or change one. */
export default function EndpointFormDialog({ endpoint, onClose, onSaved }: EndpointFormDialogProps) {
  const { t } = useLocale();
  const [form, setForm] = useState<EndpointForm>(() => endpointForm(endpoint));
  const [events, setEvents] = useState<NotificationEventDefinition[] | null>(null);
  const [eventsFailed, setEventsFailed] = useState(false);
  const [secrets, setSecrets] = useState<Secret[]>([]);
  const [touched, setTouched] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const set = (patch: Partial<EndpointForm>) => { setTouched(true); setForm({ ...form, ...patch }); };
  const problem = endpointFormError(form);
  useEffect(() => {
    listNotificationEvents().then(setEvents).catch(() => setEventsFailed(true));
    listAll(enumerateSecrets).then((page) => setSecrets(page.objects)).catch(() => undefined);
  }, []);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    try {
      setBusy(true);
      setError('');
      const body = endpointBody(form, endpoint);
      const result = endpoint ? await updateNotificationEndpoint(endpoint.id, body) : await createNotificationEndpoint(body);
      onSaved(result.endpoint, result.signingSecret);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The address could not be saved.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open size="lg" title={endpoint ? t('Edit {{name}}', { name: endpoint.name }) : t('New notification address')} subtitle={t('Armada sends a signed request to this address when something happens.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="endpoint-form" className="btn btn-primary" disabled={!!problem || busy} title={problem ? t(problem) : undefined}>{busy ? t('Saving...') : endpoint ? t('Save') : t('Add')}</button>
        </>
      )}>
      <form id="endpoint-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('Name')}</span><input type="text" value={form.name} onChange={(event) => set({ name: event.target.value })} disabled={busy} /></label>
          <label className="form-field"><span>{t('Address')}</span><input type="url" value={form.url} onChange={(event) => set({ url: event.target.value })} disabled={busy} placeholder="https://" spellCheck={false} /></label>
        </div>
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('What it is told')}</legend>
          <label className="checkbox-row"><input type="radio" name="endpoint-events" checked={form.all} onChange={() => set({ all: true })} /> <span>{t('Everything')}</span></label>
          <label className="checkbox-row"><input type="radio" name="endpoint-events" checked={!form.all} onChange={() => set({ all: false })} /> <span>{t('Only these')}</span></label>
          {!form.all && (eventsFailed ? <p className="form-error">{t('The list of events could not be read.')}</p> : (
            <ul className="secret-choices">
              {(events ?? []).map((entry) => <li key={entry.name}><label className="checkbox-row"><input type="checkbox" checked={form.events.includes(entry.name)} onChange={(event) => set({ events: event.target.checked ? [...form.events, entry.name] : form.events.filter((name) => name !== entry.name) })} /> <span>{t(NOTIFICATION_EVENT_TEXT[entry.name] ?? entry.description)} <span className="text-dim">({t(entry.severity)})</span></span></label></li>)}
            </ul>
          ))}
          <label className="form-field"><span>{t('How serious')}</span><select value={form.minSeverity} onChange={(event) => set({ minSeverity: event.target.value as NotificationEventSeverity })}>{(Object.keys(SEVERITY_TEXT) as NotificationEventSeverity[]).map((value) => <option key={value} value={value}>{t(SEVERITY_TEXT[value])}</option>)}</select></label>
        </fieldset>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('Pause before the same thing is sent again (minutes)')}</span><input type="number" min={0} max={1440} step="any" value={form.cooldownMinutes} onChange={(event) => set({ cooldownMinutes: event.target.value })} disabled={busy} /></label>
          <label className="form-field"><span>{t('Token the address asks for (optional)')}</span>
            <select value={form.credentialSecret} onChange={(event) => set({ credentialSecret: event.target.value })} disabled={busy}>
              <option value="">{t('None')}</option>
              {form.credentialSecret && !secrets.some((secret) => secret.id === form.credentialSecret) && <option value={form.credentialSecret}>{form.credentialSecret}</option>}
              {secrets.map((secret) => <option key={secret.id} value={secret.id}>{secret.name}</option>)}
            </select>
            <small className="text-dim">{t('Keep it in the vault first. Armada sends it with each request.')}</small>
          </label>
        </div>
        {problem && touched && <p className="form-error" role="status">{t(problem)}</p>}
        {error && <div className="alert alert-error" role="alert">{error}</div>}
      </form>
    </DialogShell>
  );
}
