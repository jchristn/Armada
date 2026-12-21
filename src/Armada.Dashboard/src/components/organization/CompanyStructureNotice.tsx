import { useEffect, useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { adoptCompanyStructure, apiErrorMessage, previewCompanyStructure } from 'armada-ai-client';
import type { CompanyReorganizationPlan, CompanyReorganizationStep } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';

type Translate = (text: string, values?: Record<string, string | number>) => string;

/** One step of the reorganization as a sentence in the reader's language. */
export function describeCompanyStep(step: CompanyReorganizationStep, t: Translate): string {
  const name = step.employeeName;
  const newName = step.newName ?? '';
  const manager = step.managerName ?? '';
  switch (step.kind) {
    case 'Rename':
      return manager ? t('{{name}} becomes {{newName}} and reports to {{manager}}.', { name, newName, manager }) : t('{{name}} becomes {{newName}}.', { name, newName });
    case 'Hire':
      return t('{{name}} is added and reports to {{manager}}.', { name, manager });
    case 'KeepName':
      return manager ? t('{{name}} keeps its name and reports to {{manager}}.', { name, manager }) : t('{{name}} keeps its name.', { name });
    default:
      return t('{{name}} reports to {{manager}}.', { name, manager });
  }
}

/**
 * Offers to move the built-in employees of an earlier 2.0 organization into the company structure, with everything that
 * would change. Shows nothing when the structure is in place, to a person who may not change it, or when it cannot be read.
 */
export default function CompanyStructureNotice({ onApplied }: { onApplied: () => void }) {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const [plan, setPlan] = useState<CompanyReorganizationPlan | null>(null);
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const headingId = useId();
  const listId = useId();
  const mayChange = isAdmin || isTenantAdmin;

  useEffect(() => {
    if (!mayChange) return undefined;
    const controller = new AbortController();
    previewCompanyStructure({ signal: controller.signal })
      .then((result) => { if (!controller.signal.aborted) setPlan(result); })
      // An Admiral that does not offer it, or a failed read, leaves the page as it is.
      .catch(() => undefined);
    return () => controller.abort();
  }, [mayChange]);

  async function apply() {
    try {
      setBusy(true);
      setError('');
      setPlan(await adoptCompanyStructure());
      onApplied();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The organization could not be reorganized.')));
    } finally {
      setBusy(false);
    }
  }

  if (!mayChange || !plan) return null;
  if (plan.applied) {
    const failed = plan.steps.filter((step) => step.error);
    return (
      <section className="card" aria-live="polite" aria-labelledby={headingId}>
        <h3 id={headingId}>{t('Company structure')}</h3>
        <p>{failed.length === 0 ? t('Your organization now has the company structure.') : t('Your organization was reorganized, except for:')}</p>
        {failed.length > 0 && <ul>{failed.map((step) => <li key={step.roleKey}>{describeCompanyStep(step, t)} <span className="text-dim">{step.error}</span></li>)}</ul>}
      </section>
    );
  }

  if (plan.inPlace) return null;
  return (
    <section className="card" aria-labelledby={headingId}>
      <h3 id={headingId}>{t('Company structure')}</h3>
      <p>{t('Armada organizes its built-in employees as a company: a CEO, VP Engineering with an Engineering Manager, and VP Product. Yours can move there in place: they keep their instructions, captains, limits and history, and their old names keep working.')}</p>
      {plan.declined && <p className="text-dim">{t('You declined this in Needs You, so Armada will not ask again. You can still do it here.')}</p>}
      {plan.proposalStatus === 'Pending' && <p className="text-dim"><Link to="/inbox">{t('It also waits for your answer in Needs You.')}</Link></p>}
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {open && <ul id={listId} className="company-steps" aria-label={t('What would change')}>{plan.steps.map((step) => <li key={step.roleKey}>{describeCompanyStep(step, t)}</li>)}</ul>}
      <div className="form-actions company-steps-actions">
        <button type="button" className="btn" aria-expanded={open} aria-controls={listId} onClick={() => setOpen(!open)} disabled={busy}>
          {open ? t('Hide the changes') : t('Show the changes')}
        </button>
        <button type="button" className="btn btn-primary" onClick={() => void apply()} disabled={!open || busy} title={t('Look at the changes first, then make them.')}>
          {busy ? t('Applying...') : t('Reorganize')}
        </button>
      </div>
    </section>
  );
}
