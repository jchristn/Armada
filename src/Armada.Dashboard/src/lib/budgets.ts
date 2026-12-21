import type { Budget, BudgetAction, BudgetMeasure, BudgetPeriod, BudgetRequest, BudgetScope } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/** Budgets in everyday words, as English catalog keys. Armada sets none and no client suggests a figure. No React, no DOM. */

export const BUDGETS_PATH = '/server?tab=security&part=guards&view=budgets';

export const BUDGET_SCOPE_TEXT: Record<BudgetScope, string> = {
  Tenant: 'Everything in this tenant', Subtree: 'An employee and its team', Employee: 'One employee', Lineage: 'One piece of work and what it started',
};
export const BUDGET_MEASURE_TEXT: Record<BudgetMeasure, string> = { Tokens: 'Tokens', Cost: 'Cost in US dollars', Allowance: 'Share of a login, in percent' };
export const BUDGET_PERIOD_TEXT: Record<BudgetPeriod, string> = { FiveHours: 'In five hours', Day: 'In a day', Week: 'In a week', Month: 'In a month', Total: 'In all' };
export const BUDGET_ACTION_TEXT: Record<BudgetAction, string> = { Warn: 'Tell me, and go on', Freeze: 'Freeze the work until I release it' };

/** The periods a measure can have: a share of a login follows the vendor's own windows. */
export function budgetPeriods(measure: BudgetMeasure): readonly BudgetPeriod[] {
  return measure === 'Allowance' ? ['FiveHours', 'Week'] : ['Day', 'Week', 'Month', 'Total'];
}

/** An amount in the unit of its measure. */
export function budgetAmount(locale: string, measure: BudgetMeasure, value: number): string {
  if (measure === 'Cost') return value.toLocaleString(locale, { style: 'currency', currency: 'USD', maximumFractionDigits: 2 });
  if (measure === 'Allowance') return `${value.toLocaleString(locale, { maximumFractionDigits: 1 })}%`;
  return value.toLocaleString(locale, { maximumFractionDigits: 0 });
}

/** How much is used of it, "about" when it is an estimate, or that it cannot be measured. */
export function budgetUsedText(t: Translate, locale: string, budget: Pick<Budget, 'measure' | 'limit' | 'status'>): string {
  const { status } = budget;
  if (!status || status.used == null) return t('Not known yet');
  const values = { used: budgetAmount(locale, budget.measure, status.used), limit: budgetAmount(locale, budget.measure, status.limit) };
  return status.estimated ? t('about {{used}} of {{limit}}', values) : t('{{used}} of {{limit}}', values);
}

/** The form of a new budget: nothing is filled in that a person has to choose, the amount least of all. */
export interface BudgetDraft { scope: BudgetScope; scopeId: string; measure: BudgetMeasure; loginId: string; period: BudgetPeriod; limit: string; action: BudgetAction; reason: string }

export function emptyBudgetDraft(): BudgetDraft {
  return { scope: 'Tenant', scopeId: '', measure: 'Tokens', loginId: '', period: 'Day', limit: '', action: 'Warn', reason: '' };
}

/** What is still missing, as a catalog key, or null when it can be sent. */
export function budgetDraftProblem(draft: BudgetDraft): string | null {
  if (draft.scope !== 'Tenant' && !draft.scopeId.trim()) return 'Choose what it is for.';
  if (draft.measure === 'Allowance' && !draft.loginId) return 'Choose the login.';
  const limit = Number(draft.limit);
  if (!draft.limit.trim() || !Number.isFinite(limit) || limit <= 0) return 'Enter an amount above zero.';
  return draft.measure === 'Allowance' && limit > 100 ? 'A share of a login is at most 100 percent.' : null;
}

export function budgetRequest(draft: BudgetDraft): BudgetRequest {
  return {
    scope: draft.scope, scopeId: draft.scope === 'Tenant' ? null : draft.scopeId.trim(), measure: draft.measure, loginId: draft.measure === 'Allowance' ? draft.loginId : null,
    period: draft.period, limit: Number(draft.limit), action: draft.action, reason: draft.reason.trim() || null,
  };
}
