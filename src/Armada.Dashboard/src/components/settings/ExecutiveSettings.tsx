import { useEffect, useState } from 'react';
import { updateSettings } from 'armada-ai-client';
import type { ExecutiveSettingsData } from 'armada-ai-client/types/models';
import EmployeePriorityEditor from '../shared/EmployeePriorityEditor';
import { useLocale } from '../../context/LocaleContext';
import { employeeRoutingForm, validateEmployeePriorities } from '../../lib/employeePriorities';
import {
  ASK_RANGES,
  askDraftFrom,
  askSettingsPayload,
  validateAskDraft,
  type AskDraft,
  type AskNumberField,
  type AskToggleField,
} from '../../lib/settingsRanges';

interface ExecutiveSettingsProps {
  /** The server's Ask group; undefined on servers older than it (the defaults are shown). */
  executives: ExecutiveSettingsData | null | undefined;
  /** The server's warning that no captain matches the list, or null. */
  captainsWarning?: string | null;
  /** Disable editing (remote proxy mode or insufficient permission). */
  locked: boolean;
  /** Called with the full settings payload the server returned after a save. */
  onSaved: (updated: Record<string, unknown>) => void;
  /** Toast helper from the host page. */
  notify: (severity: 'success' | 'error', message: string) => void;
}

export { ASK_DEFAULTS, ASK_RANGES, validateAskDraft } from '../../lib/settingsRanges';

/**
 * Settings page section with the defaults of every executive's conversations (`Ask`): result reports, milestone narration, history window,
 * proposal expiry, work tracking interval, timeouts, and the captains that answer when nobody else names one. Keeps a local draft so the page's auto-refresh never
 * overwrites unsaved edits, validates each field, and saves the whole section.
 */
export default function ExecutiveSettings({ executives, captainsWarning, locked, onSaved, notify }: ExecutiveSettingsProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<AskDraft>(() => askDraftFrom(executives));
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => { if (!dirty) setDraft(askDraftFrom(executives)); }, [executives, dirty]);

  const errors = validateAskDraft(draft);
  const captainsError = validateEmployeePriorities(draft.captainPriorities);
  const valid = Object.keys(errors).length === 0 && !captainsError;

  async function save() {
    if (!valid) return;
    setSaving(true);
    try {
      const updated = await updateSettings({ executives: askSettingsPayload(draft) });
      setDirty(false);
      onSaved(updated as Record<string, unknown>);
      notify('success', t('Executive settings saved and applied.'));
    } catch (e: unknown) {
      notify('error', t('Failed: {{message}}', { message: e instanceof Error ? e.message : t('Unknown error') }));
    } finally {
      setSaving(false);
    }
  }

  function setNumber(field: AskNumberField, value: string) {
    setDraft((d) => ({ ...d, [field]: value }));
    setDirty(true);
  }

  function setToggle(field: AskToggleField, value: boolean) {
    setDraft((d) => ({ ...d, [field]: value }));
    setDirty(true);
  }

  function numberInput(id: string, field: AskNumberField, label: string, help: string) {
    const error = errors[field];
    const range = ASK_RANGES[field];
    return (
      <div className="form-group">
        <label htmlFor={id} title={help}>{label}</label>
        <input id={id} title={help} type="number" min={range.min} max={range.max} value={draft[field]} onChange={(e) => setNumber(field, e.target.value)} aria-invalid={Boolean(error)} aria-describedby={`${id}-help`} />
        <span id={`${id}-help`} className={error ? 'field-error' : 'text-dim form-help'}>
          {error ? t('Must be a whole number from {{min}} to {{max}}.', { min: range.min.toLocaleString(), max: range.max.toLocaleString() }) : help}
        </span>
      </div>
    );
  }

  function toggle(id: string, field: AskToggleField, label: string, help: string) {
    return (
      <div className="form-group">
        <label className="settings-checkbox" htmlFor={id} title={help}>
          <input id={id} title={help} type="checkbox" checked={draft[field]} onChange={(e) => setToggle(field, e.target.checked)} aria-describedby={`${id}-help`} />
          {' '}{label}
        </label>
        <span id={`${id}-help`} className="text-dim form-help">{help}</span>
      </div>
    );
  }

  return (
    <div className="settings-section" style={{ marginTop: '1.5rem' }}>
      <h3>{t('Executives')}</h3>
      <p className="text-muted" style={{ marginBottom: '0.75rem' }}>
        {t('How conversations with executives follow and report on the work they start. These apply to every executive. Changes apply immediately.')}
      </p>
      <fieldset disabled={locked} className="settings-fieldset">
        <div className="settings-grid">
          {toggle('ask-report-results', 'reportResultsOnCompletion', t('Report results when work finishes'), t('When work started from a conversation finishes, its captain posts a short report of the outcome. The final progress update always includes the outcome.'))}
          {toggle('ask-narrate-milestones', 'narrateMilestones', t('Narrate milestones'), t('The captain writes progress updates in its own words when it is idle; otherwise a plain sentence is posted.'))}
          {numberInput('ask-history-turns', 'historyTurns', t('Conversation history (messages)'), t('Recent messages replayed to the captain each turn; older history is represented by the thread summary (2-200, default 20).'))}
          {numberInput('ask-tracker-interval', 'trackerIntervalSeconds', t('Work tracking interval (seconds)'), t('Seconds between checks of tracked work; changes are also picked up immediately (2-300, default 5).'))}
          {numberInput('ask-narration-timeout', 'narrationTimeoutSeconds', t('Narration timeout (seconds)'), t('Longest a milestone narration may take before the plain sentence is used instead (10-600, default 60).'))}
          {numberInput('ask-turn-timeout', 'turnTimeoutMinutes', t('Turn timeout (minutes)'), t('Longest a captain turn may run before it is stopped and marked failed (1-120, default 15).'))}
        </div>
        <EmployeePriorityEditor scope="server" value={{ ...employeeRoutingForm(), captainPriorities: draft.captainPriorities, priorityExhaustion: draft.priorityExhaustion }}
          onChange={({ captainPriorities, priorityExhaustion }) => { setDraft((d) => ({ ...d, captainPriorities, priorityExhaustion })); setDirty(true); }} />
        {captainsError && <p role="alert" className="field-error">{t(captainsError)}</p>}
        {captainsWarning && !dirty && <p role="status" className="text-warning">{t('No active captain matches this list, so conversations and disputes wait. Add a captain that matches, or change the list.')}</p>}
        <div className="settings-actions">
          <button type="button" className="btn-primary btn-sm" onClick={() => void save()} disabled={!valid || saving || !dirty} title={t('Save this section to the Admiral. It applies immediately; other sections are saved separately.')}>
            {saving ? t('Saving...') : t('Save Executive Settings')}
          </button>
          {dirty && <button type="button" className="btn btn-sm" onClick={() => { setDirty(false); setDraft(askDraftFrom(executives)); }} title={t('Throw away the unsaved edits in this section and show the saved values again.')}>{t('Discard changes')}</button>}
          {dirty && <span className="text-dim">{t('Unsaved changes')}</span>}
        </div>
      </fieldset>
    </div>
  );
}
