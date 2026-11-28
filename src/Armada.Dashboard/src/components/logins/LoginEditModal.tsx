import { useEffect, useState } from 'react';
import { apiErrorMessage, setRuntimeLoginApiKey, updateRuntimeLogin } from '../../api/client';
import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLogin, RuntimeLoginRequest } from '../../types/models';
import { LOGIN_MODE_TEXT, runtimeLabel, runtimeLoginErrorDetail, runtimeLoginErrorText } from '../../lib/runtimeLogins';
import DialogShell from '../shared/DialogShell';
import ApiKeyInput from './ApiKeyInput';
import './LoginsPages.css';

interface LoginEditModalProps {
  login: RuntimeLogin | null;
  hostLabel: string;
  onClose: () => void;
  onSaved: (login: RuntimeLogin) => void;
}

interface EditForm {
  name: string;
  configDirectory: string;
  maxConcurrentMissions: string;
  notes: string;
  active: boolean;
  apiKey: string;
}

function formFrom(login: RuntimeLogin): EditForm {
  return {
    name: login.name,
    configDirectory: login.configDirectory ?? '',
    maxConcurrentMissions: login.maxConcurrentMissions ? String(login.maxConcurrentMissions) : '',
    notes: login.notes ?? '',
    active: login.active,
    apiKey: '',
  };
}

/** The PUT body: only what changed. A cleared cap sends 0, cleared notes an empty string (both documented). */
export function buildLoginUpdate(login: RuntimeLogin, form: EditForm): RuntimeLoginRequest {
  const body: RuntimeLoginRequest = {};
  if (form.name.trim() !== login.name) body.name = form.name.trim();
  if (login.mode === 'ConfigDirectory' && form.configDirectory.trim() !== (login.configDirectory ?? '')) body.configDirectory = form.configDirectory.trim();
  const cap = form.maxConcurrentMissions.trim() ? Number(form.maxConcurrentMissions) : 0;
  if (cap !== (login.maxConcurrentMissions ?? 0)) body.maxConcurrentMissions = cap;
  if (form.notes.trim() !== (login.notes ?? '')) body.notes = form.notes.trim();
  if (form.active !== login.active) body.active = form.active;
  return body;
}

/** Edit a login's name, directory, concurrency cap, notes and Active switch; rotate an API key login's key. */
export default function LoginEditModal({ login, hostLabel, onClose, onSaved }: LoginEditModalProps) {
  const { t } = useLocale();
  const [form, setForm] = useState<EditForm | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => { setForm(login ? formFrom(login) : null); setError(''); }, [login]);

  if (!login || !form) return null;

  async function save() {
    if (!login || !form) return;
    if (!form.name.trim()) { setError(t('Give the login a name.')); return; }
    if (form.maxConcurrentMissions.trim()) {
      const n = Number(form.maxConcurrentMissions);
      if (!Number.isInteger(n) || n < 1 || n > 64) { setError(t('Maximum concurrent missions must be a whole number from 1 to 64.')); return; }
    }
    setSaving(true);
    setError('');
    try {
      let saved = login;
      const body = buildLoginUpdate(login, form);
      if (Object.keys(body).length > 0) saved = await updateRuntimeLogin(login.id, body);
      if (login.mode === 'ApiKey' && form.apiKey.trim()) {
        const key = await setRuntimeLoginApiKey(login.id, form.apiKey.trim());
        saved = { ...saved, hasApiKey: key.hasApiKey, apiKeyPreview: key.apiKeyPreview ?? null, apiKeyUpdatedUtc: key.apiKeyUpdatedUtc ?? null };
      }
      onSaved(saved);
    } catch (err: unknown) {
      const detail = runtimeLoginErrorDetail(err);
      const known = detail ? runtimeLoginErrorText(detail.code) : null;
      setError(known ? t(known) : apiErrorMessage(err, t('Save failed.')));
    } finally {
      setSaving(false);
    }
  }

  const set = (patch: Partial<EditForm>) => setForm((f) => (f ? { ...f, ...patch } : f));

  return (
    <DialogShell
      open
      title={t('Edit login')}
      subtitle={`${runtimeLabel(login.runtime)} · ${hostLabel} · ${t(LOGIN_MODE_TEXT[login.mode] ?? login.mode)}`}
      onClose={onClose}
      dismissible={!saving}
      footer={(
        <>
          <button type="button" className="btn btn-primary" onClick={() => void save()} disabled={saving}>{saving ? t('Saving...') : t('Save')}</button>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
        </>
      )}
    >
      <div className="login-form">
        <div className="login-field">
          <label htmlFor="login-edit-name">{t('Name')}</label>
          <input id="login-edit-name" value={form.name} maxLength={64} onChange={(e) => set({ name: e.target.value })} />
          <small className="text-dim">{t('Use the account email as the name to get a warning when a sign-in lands on a different account.')}</small>
        </div>
        {login.mode === 'ConfigDirectory' && (
          <div className="login-field">
            <label htmlFor="login-edit-dir">{t('Directory on the host')}</label>
            <input id="login-edit-dir" className="mono" value={form.configDirectory} onChange={(e) => set({ configDirectory: e.target.value })} />
            <small className="text-dim">{t('Changing the directory sets the login back to Not verified. Sign in or verify again afterward.')}</small>
          </div>
        )}
        {login.mode === 'ApiKey' && (
          <>
            <p className="text-dim">{login.hasApiKey ? t('Current key ends in {{preview}}.', { preview: login.apiKeyPreview ?? '????' }) : t('No key stored yet.')}</p>
            <ApiKeyInput id="login-edit-key" label={t('New API key (leave empty to keep the current key)')} value={form.apiKey} onChange={(apiKey) => set({ apiKey })} />
          </>
        )}
        <div className="login-field">
          <label htmlFor="login-edit-cap">{t('Maximum concurrent missions')}</label>
          <input id="login-edit-cap" type="number" min={1} max={64} step={1} value={form.maxConcurrentMissions} placeholder={t('Unlimited')} onChange={(e) => set({ maxConcurrentMissions: e.target.value })} />
          <small className="text-dim">{t('Most missions at once across every captain on this login, 1 to 64. Empty means unlimited.')}</small>
        </div>
        <div className="login-field">
          <label htmlFor="login-edit-notes">{t('Notes')}</label>
          <textarea id="login-edit-notes" rows={3} value={form.notes} onChange={(e) => set({ notes: e.target.value })} />
        </div>
        <label className="checkbox-row">
          <input type="checkbox" checked={form.active} onChange={(e) => set({ active: e.target.checked })} />
          <span>{t('Active: new missions may start on this login')}</span>
        </label>
        {error && <p className="alert alert-error" role="alert">{error}</p>}
      </div>
    </DialogShell>
  );
}
