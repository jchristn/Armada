import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { updateSettings } from 'armada-ai-client';
import type { CliPermissionPolicy, CliPermissionSettingsData } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import CliPermissionPolicySelect from '../cliPermissions/CliPermissionPolicySelect';
import { PROMPT_TIMEOUT_RANGE } from '../../lib/cliPermissions';
import { CLI_PERMISSION_DEFAULTS, validPromptTimeout } from '../../lib/settingsRanges';
import { cliPermissionsHref } from '../../lib/navTargets';

interface CliPermissionSettingsProps {
  permissions: CliPermissionSettingsData | null | undefined;
  /** Disable editing (remote proxy mode). */
  locked: boolean;
  /** Called with the full settings payload the server returned after a save. */
  onSaved: (updated: Record<string, unknown>) => void;
  /** Toast helper from the host page. */
  notify: (severity: 'success' | 'error', message: string) => void;
}

export { CLI_PERMISSION_DEFAULTS, validPromptTimeout } from '../../lib/settingsRanges';

interface Draft {
  turnDefaultPolicy: CliPermissionPolicy;
  missionDefaultPolicy: CliPermissionPolicy;
  allowOwnerApproval: boolean;
  promptParkSeconds: string;
}

function toDraft(s: CliPermissionSettingsData | null | undefined): Draft {
  const v = { ...CLI_PERMISSION_DEFAULTS, ...(s ?? {}) };
  return {
    turnDefaultPolicy: v.turnDefaultPolicy,
    missionDefaultPolicy: v.missionDefaultPolicy,
    allowOwnerApproval: !!v.allowOwnerApproval,
    promptParkSeconds: String(v.promptParkSeconds),
  };
}

/**
 * Settings page section for CLI tool permissions (`Permissions`, global admin only): the default policy of an
 * executive's turns and of missions, whether conversation and mission owners may approve their own requests, and how
 * long a run waits for an answer before it is stopped with its work kept. Choosing Bypass needs the strong warning confirmation.
 */
export default function CliPermissionSettings({ permissions, locked, onSaved, notify }: CliPermissionSettingsProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<Draft>(() => toDraft(permissions));
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => { if (!dirty) setDraft(toDraft(permissions)); }, [permissions, dirty]);

  const timeoutValid = validPromptTimeout(draft.promptParkSeconds);

  function set<K extends keyof Draft>(field: K, value: Draft[K]) {
    setDraft((d) => ({ ...d, [field]: value }));
    setDirty(true);
  }

  async function save() {
    if (!timeoutValid) return;
    setSaving(true);
    try {
      const updated = await updateSettings({
        permissions: {
          turnDefaultPolicy: draft.turnDefaultPolicy,
          missionDefaultPolicy: draft.missionDefaultPolicy,
          allowOwnerApproval: draft.allowOwnerApproval,
          promptParkSeconds: Number(draft.promptParkSeconds),
        },
      });
      setDirty(false);
      onSaved(updated as Record<string, unknown>);
      notify('success', t('CLI tool permission settings saved.'));
    } catch (e: unknown) {
      notify('error', t('Failed: {{message}}', { message: e instanceof Error ? e.message : t('Unknown error') }));
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="settings-section" style={{ marginTop: '1.5rem' }}>
      <h3>{t('CLI Tool Permissions')}</h3>
      <p className="text-muted" style={{ marginBottom: '0.75rem' }}>
        {t('How CLI captains handle shell commands, file edits, and fetches that need permission when no conversation, employee or captain sets a policy. Refuse lets the CLI refuse them; Approve in Armada asks an approver here (Claude Code, Mux 1.5 or later, pi, and API endpoints; other runtimes fall back to Refuse); Bypass runs them without asking.')}
        {' '}
        <Link to={cliPermissionsHref()} title={t('Pending CLI tool requests and the allow and deny rules live under Settings > Security > CLI Tool Permissions.')}>{t('Requests and rules')}</Link>
      </p>
      <fieldset disabled={locked} className="settings-fieldset">
        <div className="settings-grid">
          <div className="form-group">
            <label htmlFor="cli-perm-turn-default" title={t('Used by the turns of an executive, such as its answers in a conversation, when nothing nearer sets a policy (default Approve in Armada). Narrations and summaries never ask; they refuse instead.')}>{t('Turn default')}</label>
            <CliPermissionPolicySelect
              id="cli-perm-turn-default"
              value={draft.turnDefaultPolicy}
              onChange={(v) => set('turnDefaultPolicy', v ?? CLI_PERMISSION_DEFAULTS.turnDefaultPolicy)}
              allowInherit={false}
              allowBypass
              disabled={locked}
              ariaDescribedBy="cli-perm-turn-default-help"
              title={t('Used by the turns of an executive, such as its answers in a conversation, when nothing nearer sets a policy (default Approve in Armada). Narrations and summaries never ask; they refuse instead.')}
            />
            <span id="cli-perm-turn-default-help" className="text-dim form-help">{t('Used by the turns of an executive, such as its answers in a conversation, when nothing nearer sets a policy (default Approve in Armada). Narrations and summaries never ask; they refuse instead.')}</span>
          </div>
          <div className="form-group">
            <label htmlFor="cli-perm-mission-default" title={t('Used by missions when neither the employee nor its captain sets a policy (default Bypass). A rule that denies every command turns Bypass into Refuse.')}>{t('Mission default')}</label>
            <CliPermissionPolicySelect
              id="cli-perm-mission-default"
              value={draft.missionDefaultPolicy}
              onChange={(v) => set('missionDefaultPolicy', v ?? CLI_PERMISSION_DEFAULTS.missionDefaultPolicy)}
              allowInherit={false}
              allowBypass
              disabled={locked}
              ariaDescribedBy="cli-perm-mission-default-help"
              title={t('Used by missions when neither the employee nor its captain sets a policy (default Bypass). A rule that denies every command turns Bypass into Refuse.')}
            />
            <span id="cli-perm-mission-default-help" className="text-dim form-help">{t('Used by missions when neither the employee nor its captain sets a policy (default Bypass). A rule that denies every command turns Bypass into Refuse.')}</span>
          </div>
          <div className="form-group">
            <label htmlFor="cli-perm-timeout" title={t('How long a run waits for an answer before it is stopped with its work kept (10-3600, default 600). The request stays open, and the answer starts the run again.')}>{t('Stop the run after (seconds)')}</label>
            <input
              id="cli-perm-timeout"
              type="number"
              min={PROMPT_TIMEOUT_RANGE.min}
              max={PROMPT_TIMEOUT_RANGE.max}
              value={draft.promptParkSeconds}
              onChange={(e) => set('promptParkSeconds', e.target.value)}
              aria-invalid={!timeoutValid}
              aria-describedby="cli-perm-timeout-help"
              title={t('How long a run waits for an answer before it is stopped with its work kept (10-3600, default 600). The request stays open, and the answer starts the run again.')}
            />
            <span id="cli-perm-timeout-help" className={timeoutValid ? 'text-dim form-help' : 'field-error'}>
              {timeoutValid
                ? t('How long a run waits for an answer before it is stopped with its work kept (10-3600, default 600). The request stays open, and the answer starts the run again.')
                : t('Must be a whole number from {{min}} to {{max}}.', { min: PROMPT_TIMEOUT_RANGE.min, max: PROMPT_TIMEOUT_RANGE.max.toLocaleString() })}
            </span>
          </div>
          <div className="form-group">
            <label className="settings-checkbox" title={t('When on, the owner of a conversation or mission may allow once or deny its own requests. Admins can always decide; only admins can save rules.')}>
              <input type="checkbox" title={t('When on, the owner of a conversation or mission may allow once or deny its own requests. Admins can always decide; only admins can save rules.')} checked={draft.allowOwnerApproval} onChange={(e) => set('allowOwnerApproval', e.target.checked)} />
              {' '}{t('Let owners approve their own requests')}
            </label>
            <span className="text-dim form-help">{t('When on, the owner of a conversation or mission may allow or deny its requests. Admins and tenant admins can always decide; only they can create rules.')}</span>
          </div>
        </div>
        <div className="settings-actions">
          <button type="button" className="btn-primary btn-sm" onClick={() => void save()} disabled={!timeoutValid || saving || !dirty} title={t('Save this section to the Admiral. It applies immediately; other sections are saved separately.')}>
            {saving ? t('Saving...') : t('Save CLI Tool Permissions')}
          </button>
          {dirty && <button type="button" className="btn btn-sm" onClick={() => { setDirty(false); setDraft(toDraft(permissions)); }} title={t('Throw away the unsaved edits in this section and show the saved values again.')}>{t('Discard changes')}</button>}
          {dirty && <span className="text-dim">{t('Unsaved changes')}</span>}
        </div>
      </fieldset>
    </div>
  );
}
