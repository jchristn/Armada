import { Fragment, useEffect, useState } from 'react';
import { updateSettings } from 'armada-ai-client';
import type { RuntimeLoginIdentityDisplay, RuntimeLoginSettings as RuntimeLoginSettingsData } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import ListEditor from './ListEditor';
import { runtimeLabel } from '../../lib/runtimeLogins';
import {
  buildRuntimeLoginSettingsPatch, RUNTIME_LOGIN_RANGES, runtimeLoginDraft, validateRuntimeLoginDraft,
  type RuntimeLoginNumberField, type RuntimeLoginSettingsDraft,
} from '../../lib/runtimeLoginSettings';

interface RuntimeLoginSettingsProps {
  runtimeLogins: RuntimeLoginSettingsData | null | undefined;
  /** Disable editing (remote proxy mode or insufficient permission). */
  locked: boolean;
  /** Called with the full settings payload the server returned after a save. */
  onSaved: (updated: Record<string, unknown>) => void;
  notify: (severity: 'success' | 'error', message: string) => void;
}

/**
 * Settings page section for runtime logins (`RuntimeLogins`): where managed login directories live, how often logins
 * are verified and their usage refreshed, when to warn before a sign-in expires, how account emails are shown, idle
 * renewal, the Antigravity version gate, and how API keys reach a harness at launch. Saves only the members that
 * changed, which the Admiral applies live (no restart).
 */
export default function RuntimeLoginSettings({ runtimeLogins, locked, onSaved, notify }: RuntimeLoginSettingsProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<RuntimeLoginSettingsDraft>(() => runtimeLoginDraft(runtimeLogins));
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => { if (!dirty) setDraft(runtimeLoginDraft(runtimeLogins)); }, [runtimeLogins, dirty]);

  const errors = validateRuntimeLoginDraft(draft);
  const valid = Object.keys(errors).length === 0;

  function update(patch: Partial<RuntimeLoginSettingsDraft>) {
    setDraft((d) => ({ ...d, ...patch }));
    setDirty(true);
  }

  async function save() {
    if (!valid) return;
    setSaving(true);
    try {
      const updated = await updateSettings({ runtimeLogins: buildRuntimeLoginSettingsPatch(draft, runtimeLoginDraft(runtimeLogins)) as RuntimeLoginSettingsData });
      setDirty(false);
      onSaved(updated as Record<string, unknown>);
      notify('success', t('Runtime login settings saved and applied.'));
    } catch (e: unknown) {
      notify('error', t('Failed: {{message}}', { message: e instanceof Error ? e.message : t('Unknown error') }));
    } finally {
      setSaving(false);
    }
  }

  function help(id: string, text: string, error?: string, params?: Record<string, string | number>) {
    return <span id={`${id}-help`} className={error ? 'field-error' : 'text-dim form-help'}>{error ? t(error, params) : text}</span>;
  }

  function numberInput(id: string, field: RuntimeLoginNumberField, label: string, text: string) {
    const range = RUNTIME_LOGIN_RANGES[field];
    const error = errors[`numbers.${field}`];
    const rangeHint = t('{{min}} to {{max}}, default {{default}}.', { min: range.min.toLocaleString(), max: range.max.toLocaleString(), default: range.defaultValue.toLocaleString() });
    return (
      <div className="form-group">
        <label htmlFor={id} title={text}>{label}</label>
        <input id={id} type="number" min={range.min} max={range.max} step={1} value={draft.numbers[field]} title={text}
          onChange={(e) => update({ numbers: { ...draft.numbers, [field]: e.target.value } })}
          aria-invalid={Boolean(error)} aria-describedby={`${id}-help`} />
        {help(id, `${text} ${rangeHint}`, error, { min: range.min.toLocaleString(), max: range.max.toLocaleString() })}
      </div>
    );
  }

  function textInput(id: string, value: string, onChange: (v: string) => void, label: string, text: string, error?: string, mono = true) {
    return (
      <div className="form-group">
        <label htmlFor={id} title={text}>{label}</label>
        <input id={id} className={mono ? 'mono' : undefined} value={value} title={text} onChange={(e) => onChange(e.target.value)}
          aria-invalid={Boolean(error)} aria-describedby={`${id}-help`} />
        {help(id, text, error)}
      </div>
    );
  }

  function toggle(id: string, checked: boolean, onChange: (v: boolean) => void, label: string, text: string) {
    return (
      <div className="form-group">
        <label className="checkbox-row" htmlFor={id} title={text} style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
          <input id={id} type="checkbox" checked={checked} onChange={(e) => onChange(e.target.checked)} aria-describedby={`${id}-help`} />
          <span>{label}</span>
        </label>
        {help(id, text)}
      </div>
    );
  }

  const variableRuntimes = Object.keys(draft.apiKeyVariables).sort();

  return (
    <div className="settings-section runtime-login-settings" style={{ marginTop: '1.5rem' }}>
      <h3>{t('Runtime Logins')}</h3>
      <p className="text-muted" style={{ marginBottom: '0.75rem' }}>
        {t('How Armada checks, renews and shows the vendor accounts captains run as. Changes apply immediately; no restart is needed.')}
      </p>
      <fieldset disabled={locked} className="settings-fieldset">
        <h4>{t('Verification and usage')}</h4>
        <div className="settings-grid">
          {toggle('rl-verify-on', draft.verificationEnabled, (v) => update({ verificationEnabled: v }), t('Verify logins on a schedule'),
            t('Checks every login on its host at the verify interval. When off, a login is checked only when someone verifies it.'))}
          {toggle('rl-renew-on', draft.renewalEnabled, (v) => update({ renewalEnabled: v }), t('Renew sign-ins automatically'),
            t('Renews a sign-in before it expires when the harness supports it. When off, an expiring login needs a manual sign-in.'))}
          {toggle('rl-admiral-terminal', draft.admiralOpensSignInTerminal, (v) => update({ admiralOpensSignInTerminal: v }), t('Open sign-in terminals on the Admiral desktop'),
            t('Lets Open sign-in terminal start a terminal on the Admiral host for its own logins. Turn on only when the Admiral runs in a desktop session someone sits at.'))}
          {numberInput('rl-verify', 'verifyIntervalMinutes', t('Verify every (minutes)'), t('How often each active login is checked on its host. A login that is signed out or expired holds its captains until it verifies again.'))}
          {numberInput('rl-probe-timeout', 'probeTimeoutSeconds', t('Check timeout (seconds)'), t('How long one sign-in check may run on the host before it counts as failed.'))}
          {numberInput('rl-expiry', 'expiryWarningDays', t('Warn before expiry (days)'), t('Home and the Logins tab warn when a sign-in expires within this many days.'))}
          {numberInput('rl-usage', 'usageRefreshMinutes', t('Refresh usage every (minutes)'), t('How often each subscription login\'s usage is read, even when it has no missions, so lowest-usage choices stay current.'))}
          {numberInput('rl-renewal', 'renewalLeadMinutes', t('Renew before expiry (minutes)'), t('An idle Claude Code login is renewed when its sign-in expires within this many minutes. Renewal never runs while a mission uses the login.'))}
          <div className="form-group">
            <label htmlFor="rl-identity" title={t('How account emails appear on every surface and in API responses.')}>{t('Account email display')}</label>
            <select id="rl-identity" value={draft.identityDisplay} onChange={(e) => update({ identityDisplay: e.target.value as RuntimeLoginIdentityDisplay })} aria-describedby="rl-identity-help">
              <option value="Full">{t('Full (personal@example.com)')}</option>
              <option value="Masked">{t('Masked (p***@example.com)')}</option>
            </select>
            {help('rl-identity', t('Masked shows only the first character and the domain, for shared screens and recordings.'))}
          </div>
          {textInput('rl-root', draft.managedRoot, (v) => update({ managedRoot: v }), t('Managed login directory'),
            t('Where Armada creates a directory for each new signed-in login, on the login\'s host. Existing logins keep their directory.'), errors.managedRoot && t(errors.managedRoot))}
        </div>

        <h4>{t('API keys at launch')}</h4>
        <div className="settings-grid">
          {textInput('rl-key-file', draft.apiKeyFileName, (v) => update({ apiKeyFileName: v }), t('API key file name'),
            t('The file inside an API key login\'s directory that holds its key, with owner-only access.'), errors.apiKeyFileName && t(errors.apiKeyFileName))}
          {numberInput('rl-key-bytes', 'maxApiKeyFileBytes', t('Largest API key file (bytes)'), t('A key file larger than this is refused at launch.'))}
          <label className="checkbox-row" title={t('Gemini logins keep their sign-in in a file inside the login directory instead of the shared OS keychain item, so two logins on one host stay apart.')}>
            <input type="checkbox" checked={draft.geminiForceFileStorage} onChange={(e) => update({ geminiForceFileStorage: e.target.checked })} />
            <span>{t('Keep Gemini sign-ins in the login directory')}</span>
          </label>
        </div>
        {variableRuntimes.length > 0 && (
          <div className="settings-grid">
            {variableRuntimes.map((runtime) => (
              <Fragment key={runtime}>
                {textInput(`rl-var-${runtime}`, draft.apiKeyVariables[runtime], (v) => update({ apiKeyVariables: { ...draft.apiKeyVariables, [runtime]: v } }),
                  t('{{runtime}} key variable', { runtime: runtimeLabel(runtime) }), t('The environment variable the harness reads its API key from at launch.'),
                  errors[`apiKeyVariables.${runtime}`] && t(errors[`apiKeyVariables.${runtime}`]))}
              </Fragment>
            ))}
          </div>
        )}
        <ListEditor id="rl-inherited" label={t('Credential variables removed at launch')} mono
          help={t('Environment variables removed from a captain\'s inherited environment before its login is applied, so a key or token on the host never leaks into another account. Captains on the host default login keep their environment.')}
          placeholder="AWS_PROFILE" values={draft.inheritedCredentialVariables} onChange={(values) => update({ inheritedCredentialVariables: values })} />

        <h4>{t('Antigravity')}</h4>
        <div className="settings-grid">
          {textInput('rl-agy-min', draft.antigravityMinimumVersion, (v) => update({ antigravityMinimumVersion: v }), t('Minimum agy version'),
            t('Antigravity captains on an older agy are refused at launch with a message naming the version.'), errors.antigravityMinimumVersion && t(errors.antigravityMinimumVersion))}
          {numberInput('rl-agy-timeout', 'antigravityProbeTimeoutSeconds', t('agy version check timeout (seconds)'), t('How long the agy capability check may run before launch.'))}
        </div>
        <ListEditor id="rl-agy-good" label={t('Verified agy versions')} mono
          help={t('agy versions verified with Armada. A newer version that is not listed still runs, with a warning.')}
          placeholder="1.5.18" values={draft.antigravityKnownGoodVersions} onChange={(values) => update({ antigravityKnownGoodVersions: values })} />
        {errors.antigravityKnownGoodVersions && <p className="field-error" role="alert">{t(errors.antigravityKnownGoodVersions)}</p>}

        <div className="settings-actions">
          <button type="button" className="btn-primary btn-sm" onClick={() => void save()} disabled={!valid || saving || !dirty} title={t('Save this section to the Admiral. It applies immediately; other sections are saved separately.')}>
            {saving ? t('Saving...') : t('Save Runtime Login Settings')}
          </button>
          {dirty && <button type="button" className="btn btn-sm" onClick={() => { setDirty(false); setDraft(runtimeLoginDraft(runtimeLogins)); }} title={t('Throw away the unsaved edits in this section and show the saved values again.')}>{t('Discard changes')}</button>}
          {dirty && <span className="text-dim">{t('Unsaved changes')}</span>}
        </div>
      </fieldset>
    </div>
  );
}
