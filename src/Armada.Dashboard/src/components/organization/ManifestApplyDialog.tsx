import { useId, useState, type ChangeEvent } from 'react';
import { apiErrorMessage, applyManifest, previewManifest } from 'armada-ai-client';
import type { ManifestApply, ManifestApplyStatus, ManifestChecklistItem, ManifestPlan, ManifestStep, ManifestStepKind, ManifestStepOutcome } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';

/** What each step of a manifest does (English, translate with t()). */
const STEP_KIND_TEXT: Record<ManifestStepKind, string> = {
  Create: 'Create',
  Change: 'Change',
  Move: 'Move',
  Retire: 'Retire',
  GrantAuthority: 'Grant authority',
  CreateTemplate: 'Create template',
  ChangeTemplate: 'Change template',
  SetSkills: 'Set skills',
  SetCard: 'Set Agent Card',
  ConnectTeams: 'Connect teams',
  SetStandingOrder: 'Set standing order',
  SetEnvelope: 'Set envelope',
};

/** What became of a step (English, translate with t()). */
const STEP_OUTCOME_TEXT: Record<ManifestStepOutcome, string> = {
  Planned: 'Planned',
  Applied: 'Applied',
  Requested: 'Sent as a request',
  Refused: 'Refused',
  Failed: 'Failed',
  Reverted: 'Reverted',
  NotReverted: 'Not reverted',
};

/** How an apply ended (English, translate with t()). */
const APPLY_STATUS_TEXT: Record<ManifestApplyStatus, string> = {
  Applied: 'every step applied',
  PartlyApplied: 'some steps applied',
  Reverted: 'reverted',
  PartlyReverted: 'partly reverted',
};

function Steps({ steps }: { steps: readonly ManifestStep[] }) {
  const { t } = useLocale();
  if (steps.length === 0) return <p className="text-dim">{t('Nothing would change: the organization is as the manifest describes it.')}</p>;
  return (
    <ol className="manifest-steps" aria-label={t('What would change')}>
      {steps.map((step) => (
        <li key={step.order} className={`manifest-step is-${step.outcome.toLowerCase()}`}>
          <strong>{t(STEP_KIND_TEXT[step.kind] ?? step.kind)}</strong> {step.employeeName}
          <span className="text-dim"> {t('line {{line}}', { line: step.line })}</span>
          {step.outcome !== 'Planned' && <span className="tag"> {t(STEP_OUTCOME_TEXT[step.outcome] ?? step.outcome)}</span>}
          {step.message && <div className="text-dim">{step.message}</div>}
          {step.changes.length > 0 && (
            <ul className="manifest-changes">
              {step.changes.map((change) => (
                <li key={change.field}>
                  <code>{change.field}</code>: <del>{change.before ?? t('None')}</del> {'\u2192'} <ins>{change.after ?? t('None')}</ins>
                </li>
              ))}
            </ul>
          )}
        </li>
      ))}
    </ol>
  );
}

function Checklist({ items }: { items: readonly ManifestChecklistItem[] }) {
  const { t } = useLocale();
  if (items.length === 0) return null;
  return (
    <>
      <h4>{t('What the organization still needs from a person')}</h4>
      <ol className="manifest-checklist">
        {items.map((item) => (
          <li key={item.order}>
            {item.text}{item.employees.length > 0 && <span className="text-dim"> ({item.employees.join(', ')})</span>}
            {item.command && <div><code>{item.command}</code></div>}
          </li>
        ))}
      </ol>
    </>
  );
}

/**
 * Apply an organization manifest. The dry run comes first and shows each step with its line and what it changes; only
 * the manifest that was previewed can be applied. Authority in a manifest is a request: granting it needs the box ticked
 * and, the server may ask, a password.
 */
export default function ManifestApplyDialog({ onClose, onApplied }: { onClose: () => void; onApplied: (apply: ManifestApply) => void }) {
  const { t } = useLocale();
  const textId = useId();
  const [text, setText] = useState('');
  const [reason, setReason] = useState('');
  const [grant, setGrant] = useState(false);
  const [plan, setPlan] = useState<ManifestPlan | null>(null);
  const [planned, setPlanned] = useState('');
  const [applied, setApplied] = useState<ManifestApply | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  function edit(value: string) {
    setText(value);
    setPlan(null);
  }

  async function readFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    if (file) edit(await file.text());
  }

  async function preview() {
    try {
      setBusy(true);
      setError('');
      const result = await previewManifest({ manifest: text, reason: reason.trim() || null, grantAuthority: grant });
      setPlan(result);
      setPlanned(text);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The manifest could not be checked.')));
    } finally {
      setBusy(false);
    }
  }

  async function apply() {
    try {
      setBusy(true);
      setError('');
      setApplied(await applyManifest({ manifest: planned, reason: reason.trim() || null, grantAuthority: grant }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The manifest could not be applied.')));
    } finally {
      setBusy(false);
    }
  }

  const canApply = !!plan && plan.valid && planned === text && !busy;
  return (
    <DialogShell open size="lg" title={t('Apply a manifest')} onClose={applied ? () => onApplied(applied) : onClose} dismissible={!busy}
      subtitle={t('Paste a manifest or choose its file, then check what it would do. Nothing changes until you apply it, and an apply can be reverted.')}
      footer={applied
        ? <button type="button" className="btn btn-primary" onClick={() => onApplied(applied)}>{t('Done')}</button>
        : (
          <>
            <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
            <button type="button" className="btn" onClick={() => void preview()} disabled={!text.trim() || busy} title={t('Check the manifest and list what it would change. Changes nothing.')}>{t('Preview')}</button>
            <button type="button" className="btn btn-primary" onClick={() => void apply()} disabled={!canApply} title={t('Make the changes the preview shows.')}>{busy ? t('Applying...') : t('Apply')}</button>
          </>
        )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {applied ? (
        <div aria-live="polite">
          <p>{t('Applied: {{status}}.', { status: t(APPLY_STATUS_TEXT[applied.status] ?? applied.status) })}</p>
          <Steps steps={applied.steps} />
          <Checklist items={applied.checklist} />
        </div>
      ) : (
        <div className="form-stack">
          <label className="form-field" htmlFor={textId}>
            <span>{t('Manifest')}</span>
            <textarea id={textId} rows={10} className="mono" value={text} onChange={(event) => edit(event.target.value)} disabled={busy} placeholder="apiVersion: ..." />
          </label>
          <label className="form-field">
            <span>{t('Or choose a file')}</span>
            <input type="file" accept=".yaml,.yml,text/yaml" onChange={(event) => void readFile(event)} disabled={busy} />
          </label>
          <label className="form-field">
            <span>{t('Reason (optional)')}</span>
            <input type="text" value={reason} onChange={(event) => setReason(event.target.value)} disabled={busy} />
          </label>
          <label className="checkbox-row" title={t('Without this, the authority a manifest asks for is listed in the checklist and not granted.')}>
            <input type="checkbox" checked={grant} onChange={(event) => { setGrant(event.target.checked); setPlan(null); }} disabled={busy} /> {t('Grant the authority it asks for')}
          </label>
          <div aria-live="polite">
            {plan && !plan.valid && (
              <div className="alert alert-error" role="alert">
                <strong>{t('The manifest is not valid:')}</strong>
                <ul>{plan.errors.map((problem) => <li key={`${problem.line}:${problem.column}:${problem.path}`}>{t('Line {{line}}: {{message}}', { line: problem.line, message: problem.message })}</li>)}</ul>
              </div>
            )}
            {plan?.valid && (
              <>
                <h4>{t('What would change')}</h4>
                {plan.widensAuthority && <p className="alert alert-warning" role="note">{t('This manifest gives more authority than exists now. Only a person may apply that.')}</p>}
                <Steps steps={plan.steps} />
                <Checklist items={plan.checklist} />
              </>
            )}
          </div>
        </div>
      )}
    </DialogShell>
  );
}
