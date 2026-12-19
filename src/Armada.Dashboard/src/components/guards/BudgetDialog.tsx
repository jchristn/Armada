import { useEffect, useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, setBudget } from 'armada-ai-client';
import type { BudgetAction, BudgetMeasure, BudgetPeriod, BudgetScope, Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { BUDGET_ACTION_TEXT, BUDGET_MEASURE_TEXT, BUDGET_PERIOD_TEXT, BUDGET_SCOPE_TEXT, budgetDraftProblem, budgetPeriods, budgetRequest, emptyBudgetDraft, type BudgetDraft } from '../../lib/budgets';
import { listWorkingEmployees } from '../../lib/employees';
import { loginIdentity } from '../../lib/runtimeLogins';
import { useRuntimeLoginOptions } from '../../lib/useRuntimeLoginOptions';
import DialogShell from '../shared/DialogShell';

/** Set a budget. Every figure comes from the person: nothing is suggested. */
export default function BudgetDialog({ initial, onClose, onSaved }: { initial?: BudgetDraft; onClose: () => void; onSaved: () => void }) {
  const { t } = useLocale();
  const id = useId();
  const [draft, setDraft] = useState<BudgetDraft>(initial ?? emptyBudgetDraft());
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const { logins } = useRuntimeLoginOptions();
  useEffect(() => { listWorkingEmployees().then(setEmployees).catch(() => undefined); }, []);
  const change = (part: Partial<BudgetDraft>) => setDraft((current) => ({ ...current, ...part }));
  const problem = budgetDraftProblem(draft);
  // The server keeps one budget for each of these, so changing them would set another one.
  const fixed = !!initial;

  async function save(event: FormEvent) {
    event.preventDefault();
    if (problem || busy) return;
    setBusy(true);
    setError('');
    try {
      await setBudget(budgetRequest(draft));
      onSaved();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The budget was not saved.')));
      setBusy(false);
    }
  }

  function select<T extends string>(key: string, label: string, value: T, texts: Record<T, string>, onChange: (value: T) => void, values: readonly T[] = Object.keys(texts) as T[], locked = fixed) {
    return (
      <div className="form-group">
        <label htmlFor={`${id}-${key}`}>{label}</label>
        <select id={`${id}-${key}`} value={value} disabled={locked} onChange={(event) => onChange(event.target.value as T)}>{values.map((option) => <option key={option} value={option}>{t(texts[option])}</option>)}</select>
      </div>
    );
  }

  return (
    <DialogShell open title={initial ? t('Change this budget') : t('Set a budget')} subtitle={t('Armada counts what is used and acts when the amount is reached.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form={id} className="btn btn-primary" disabled={busy || !!problem}>{busy ? t('Saving...') : t('Save')}</button>
        </>
      )}>
      <form id={id} className="dialog-stack" onSubmit={(event) => void save(event)}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        {select<BudgetScope>('scope', t('What it is for'), draft.scope, BUDGET_SCOPE_TEXT, (scope) => change({ scope, scopeId: '' }))}
        {(draft.scope === 'Employee' || draft.scope === 'Subtree') && (
          <div className="form-group"><label htmlFor={`${id}-employee`}>{t('Employee')}</label>
            <select id={`${id}-employee`} value={draft.scopeId} required disabled={fixed} onChange={(event) => change({ scopeId: event.target.value })}>
              <option value="">{t('Choose an employee')}</option>
              {employees.map((employee) => <option key={employee.id} value={employee.id}>{employee.name}</option>)}
            </select>
          </div>
        )}
        {draft.scope === 'Lineage' && <div className="form-group"><label htmlFor={`${id}-lineage`}>{t('Id of the lineage')}</label><input id={`${id}-lineage`} className="mono" required disabled={fixed} value={draft.scopeId} onChange={(event) => change({ scopeId: event.target.value })} /></div>}
        {select<BudgetMeasure>('measure', t('What is counted'), draft.measure, BUDGET_MEASURE_TEXT, (measure) => change({ measure, period: budgetPeriods(measure).includes(draft.period) ? draft.period : budgetPeriods(measure)[0] }))}
        {draft.measure === 'Cost' && <p className="text-dim">{t('Cost is an estimate from list prices. A subscription is billed differently.')}</p>}
        {draft.measure === 'Allowance' && (
          <div className="form-group"><label htmlFor={`${id}-login`}>{t('Login')}</label>
            <select id={`${id}-login`} value={draft.loginId} required disabled={fixed} onChange={(event) => change({ loginId: event.target.value })}>
              <option value="">{t('Choose a login')}</option>
              {logins.map((login) => <option key={login.id} value={login.id}>{loginIdentity(login)}</option>)}
            </select>
          </div>
        )}
        {select<BudgetPeriod>('period', t('How long it counts'), draft.period, BUDGET_PERIOD_TEXT, (period) => change({ period }), budgetPeriods(draft.measure))}
        <div className="form-group"><label htmlFor={`${id}-limit`}>{draft.measure === 'Cost' ? t('Amount in US dollars') : draft.measure === 'Allowance' ? t('Percent of the login') : t('Number of tokens')}</label><input id={`${id}-limit`} type="number" min={0} step="any" required value={draft.limit} onChange={(event) => change({ limit: event.target.value })} /></div>
        {select<BudgetAction>('action', t('When it is reached'), draft.action, BUDGET_ACTION_TEXT, (action) => change({ action }))}
        <div className="form-group"><label htmlFor={`${id}-reason`}>{t('Note (optional)')}</label><input id={`${id}-reason`} value={draft.reason} maxLength={500} onChange={(event) => change({ reason: event.target.value })} /></div>
      </form>
    </DialogShell>
  );
}
