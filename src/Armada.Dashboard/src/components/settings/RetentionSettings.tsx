import { useEffect, useState } from 'react';
import { updateSettings } from 'armada-ai-client';
import type { RetentionSettingsData } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { RETENTION_DEFAULTS, RETENTION_FIELDS, RETENTION_RANGE, validateRetentionDraft, type RetentionDraft, type RetentionField } from '../../lib/settingsRanges';

interface RetentionSettingsProps {
  retention: RetentionSettingsData | null | undefined;
  /** Disable editing (remote proxy mode or insufficient permission). */
  locked: boolean;
  /** Called with the full settings payload the server returned after a save. */
  onSaved: (updated: Record<string, unknown>) => void;
  /** Toast helper from the host page. */
  notify: (severity: 'success' | 'error', message: string) => void;
}

export { RETENTION_DEFAULTS, RETENTION_RANGE, validateRetentionDraft } from '../../lib/settingsRanges';

function toDraft(s: RetentionSettingsData | null | undefined): RetentionDraft {
  const v = { ...RETENTION_DEFAULTS, ...(s ?? {}) };
  return Object.fromEntries(RETENTION_FIELDS.map((field) => [field, String(v[field])])) as RetentionDraft;
}

/**
 * Settings page section for data retention (`Retention`): how long Ask threads, finished background jobs, finished
 * vessel import batches, and decided CLI tool permission requests are kept. Keeps a local draft so the page's auto-refresh never overwrites unsaved edits,
 * validates each field, and saves the whole group, which the server replaces and applies live.
 */
export default function RetentionSettings({ retention, locked, onSaved, notify }: RetentionSettingsProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<RetentionDraft>(() => toDraft(retention));
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => { if (!dirty) setDraft(toDraft(retention)); }, [retention, dirty]);

  const errors = validateRetentionDraft(draft);
  const valid = Object.keys(errors).length === 0;
  const rangeText = t('Must be a whole number from {{min}} to {{max}}.', { min: RETENTION_RANGE.min.toLocaleString(), max: RETENTION_RANGE.max.toLocaleString() });

  async function save() {
    if (!valid) return;
    setSaving(true);
    try {
      const updated = await updateSettings({
        retention: Object.fromEntries(RETENTION_FIELDS.map((field) => [field, Number(draft[field])])) as unknown as RetentionSettingsData,
      });
      setDirty(false);
      onSaved(updated as Record<string, unknown>);
      notify('success', t('Retention settings saved and applied.'));
    } catch (e: unknown) {
      notify('error', t('Failed: {{message}}', { message: e instanceof Error ? e.message : t('Unknown error') }));
    } finally {
      setSaving(false);
    }
  }

  function set(field: RetentionField, value: string) {
    setDraft((d) => ({ ...d, [field]: value }));
    setDirty(true);
  }

  function numberInput(id: string, field: RetentionField, label: string, help: string) {
    const error = errors[field];
    return (
      <div className="form-group">
        <label htmlFor={id} title={`${help} ${t('0 turns this off.')}`}>{label}</label>
        <input id={id} title={`${help} ${t('0 turns this off.')}`} type="number" min={RETENTION_RANGE.min} max={RETENTION_RANGE.max} value={draft[field]} onChange={(e) => set(field, e.target.value)} aria-invalid={Boolean(error)} aria-describedby={`${id}-help`} />
        <span id={`${id}-help`} className={error ? 'field-error' : 'text-dim form-help'}>{error ? rangeText : help}</span>
      </div>
    );
  }

  return (
    <div className="settings-section" style={{ marginTop: '1.5rem' }}>
      <h3>{t('Data Retention')}</h3>
      <p className="text-muted" style={{ marginBottom: '0.75rem' }}>
        {t('How long Armada keeps conversations, finished background jobs, and import history. 0 means never. Changes apply immediately; pruning runs in the background about once an hour.')}
      </p>
      <fieldset disabled={locked} className="settings-fieldset">
        <div className="settings-grid">
          {numberInput('retention-ask-archive', 'conversationArchiveAfterDays', t('Archive conversations after (days)'), t('Conversations with no activity for this long are archived; pinned conversations never are (0-3650, default 90).'))}
          {numberInput('retention-ask-delete', 'conversationDeleteAfterDays', t('Delete conversations after (days)'), t('Conversations with no activity for this long are deleted with their messages; pinned conversations never are (0-3650, default 0).'))}
          {numberInput('retention-jobs', 'jobRetentionDays', t('Job retention (days)'), t('Finished background jobs older than this are deleted; the latest of each kind is kept (0-3650, default 30).'))}
          {numberInput('retention-imports', 'importBatchRetentionDays', t('Import history retention (days)'), t('Finished vessel import batches older than this are deleted; imported vessels are not affected (0-3650, default 90).'))}
          {numberInput('retention-cli-permissions', 'cliPermissionRequestRetentionDays', t('CLI permission request retention (days)'), t('Decided, expired, and cancelled CLI tool permission requests older than this are deleted; pending ones are kept (0-3650, default 90).'))}
          {numberInput('retention-wakes', 'wakeRetentionDays', t('Wake retention (days)'), t('Wakes of standing orders older than this are deleted (0-3650, default 90).'))}
          {numberInput('retention-fires', 'triggerFireRetentionDays', t('Trigger log retention (days)'), t('What arrived at a trigger longer ago than this is deleted (0-3650, default 90).'))}
          {numberInput('retention-inbox', 'inboxItemRetentionDays', t('Incoming item retention (days)'), t('Handled items that came in for an employee are deleted after this (0-3650, default 90).'))}
          {numberInput('retention-deliveries', 'notificationDeliveryRetentionDays', t('Notification log retention (days)'), t('What was sent to a notification address longer ago than this is deleted (0-3650, default 90).'))}
          {numberInput('retention-report-archive', 'reportArchiveAfterDays', t('Archive reports after (days)'), t('Reports and briefs older than this leave the lists (0-3650, default 90).'))}
          {numberInput('retention-report-delete', 'reportDeleteAfterDays', t('Delete reports after (days)'), t('Reports and briefs older than this are deleted (0-3650, default 0).'))}
        </div>
        <div className="settings-actions">
          <button type="button" className="btn-primary btn-sm" onClick={() => void save()} disabled={!valid || saving || !dirty} title={t('Save this section to the Admiral. It applies immediately; other sections are saved separately.')}>
            {saving ? t('Saving...') : t('Save Retention Settings')}
          </button>
          {dirty && <button type="button" className="btn btn-sm" onClick={() => { setDirty(false); setDraft(toDraft(retention)); }} title={t('Throw away the unsaved edits in this section and show the saved values again.')}>{t('Discard changes')}</button>}
          {dirty && <span className="text-dim">{t('Unsaved changes')}</span>}
        </div>
      </fieldset>
    </div>
  );
}
