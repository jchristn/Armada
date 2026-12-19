import { useState, type FormEvent } from 'react';
import { apiErrorMessage, setEmployeeEnvelope } from 'armada-ai-client';
import type { CaptainTier, Duty, Employee, EmployeeEnvelopeView } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { dutyName } from '../../lib/duties';
import { ENVELOPE_CAPABILITY_TEXT, envelopeDraft, envelopeDraftError, envelopeRequest, hasMeasuredLimit, type EnvelopeDraft, type EnvelopeRow } from '../../lib/envelopes';
import { TIERS } from '../../lib/modelProfiles';
import DialogShell from '../shared/DialogShell';
import '../plans/Plans.css';

interface EnvelopeFormDialogProps {
  employee: Employee;
  /** The limit to change, or null for a new one. */
  row: EnvelopeRow | null;
  /** What the row is for, in words. */
  scope: string;
  onClose: () => void;
  onSaved: (view: EmployeeEnvelopeView) => void;
}

/** How large a task an employee may get, for one kind of work. An empty field sets no limit. */
export default function EnvelopeFormDialog({ employee, row, scope, onClose, onSaved }: EnvelopeFormDialogProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<EnvelopeDraft>(() => {
    if (row?.configured) return envelopeDraft(row.configured);
    const measured = row?.measured && hasMeasuredLimit(row.measured) ? row.measured : null;
    const text = (value: number | null | undefined) => (value == null ? '' : String(value));
    return { ...envelopeDraft(), duty: row?.duty ?? (row ? '' : employee.duties[0] ?? ''), tier: row?.tier ?? '', files: text(measured?.maxFiles), steps: text(measured?.maxSteps), contextTokens: text(measured?.maxContextTokens) };
  });
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const problem = envelopeDraftError(draft);
  const change = (part: Partial<EnvelopeDraft>) => setDraft((current) => ({ ...current, ...part }));

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    try {
      setBusy(true);
      setError('');
      onSaved(await setEmployeeEnvelope(employee.id, envelopeRequest(draft, row?.configured?.captainTarget)));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The task size could not be saved.')));
      setBusy(false);
    }
  }

  const field = (key: 'files' | 'steps' | 'contextTokens', label: string) => (
    <label className="form-field"><span>{label}</span><input type="text" inputMode="numeric" value={draft[key]} onChange={(event) => change({ [key]: event.target.value })} disabled={busy} placeholder={t('No limit')} /></label>
  );
  return (
    <DialogShell open title={t('How large a task can {{name}} get?', { name: employee.name })} subtitle={row ? scope : undefined} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          {problem && <span className="text-dim">{t(problem)}</span>}
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="envelope-form" className="btn btn-primary" disabled={!!problem || busy}>{busy ? t('Saving...') : t('Save')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="envelope-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        {!row && (
          <div className="limit-fields">
            <label className="form-field"><span>{t('Duty')}</span>
              <select value={draft.duty} onChange={(event) => change({ duty: event.target.value as Duty | '' })} disabled={busy}><option value="">{t('Every duty')}</option>{employee.duties.map((duty) => <option key={duty} value={duty}>{dutyName(duty, t)}</option>)}</select>
            </label>
            <label className="form-field"><span>{t('Captain tier')}</span>
              <select value={draft.tier} onChange={(event) => change({ tier: event.target.value as CaptainTier | '' })} disabled={busy}><option value="">{t('Every tier')}</option>{TIERS.map((tier) => <option key={tier} value={tier}>{t(tier)}</option>)}</select>
            </label>
          </div>
        )}
        <div className="limit-fields">
          {field('files', t('Files changed, at most'))}
          {field('steps', t('Steps, at most'))}
          {field('contextTokens', t('Tokens of context, at most'))}
        </div>
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('The captain must')}</legend>
          {Object.entries(ENVELOPE_CAPABILITY_TEXT).map(([name, text]) => (
            <label key={name} className="checkbox-row"><input type="checkbox" checked={draft.capabilities.includes(name)} onChange={(event) => change({ capabilities: event.target.checked ? [...draft.capabilities, name] : draft.capabilities.filter((entry) => entry !== name) })} /> {t(text)}</label>
          ))}
        </fieldset>
        <label className="form-field"><span>{t('Why (optional)')}</span><input type="text" value={draft.reason} onChange={(event) => change({ reason: event.target.value })} disabled={busy} maxLength={500} /></label>
      </form>
    </DialogShell>
  );
}
