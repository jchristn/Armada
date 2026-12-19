import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, clearBudget, enumerateBudgets } from 'armada-ai-client';
import type { Budget, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { BUDGET_ACTION_TEXT, BUDGET_MEASURE_TEXT, BUDGET_PERIOD_TEXT, BUDGET_SCOPE_TEXT, budgetAmount, budgetUsedText, type BudgetDraft } from '../../lib/budgets';
import { FREEZES_PATH } from '../../lib/freezes';
import { lineageHref } from '../../lib/lineages';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import EmployeeRef from '../employees/EmployeeRef';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { EmptyState, ErrorState } from '../shared/StateBlocks';
import BudgetDialog from './BudgetDialog';
import GuardMeter from './GuardMeter';

/** The budgets that people set, with how much of each is used. Empty until somebody sets one, and no figure is suggested. */
export default function Budgets() {
  const { t, locale } = useLocale();
  const { pushToast } = useNotifications();
  const [editing, setEditing] = useState<BudgetDraft | 'new' | null>(null);
  const [clearing, setClearing] = useState<Budget | null>(null);
  const [error, setError] = useState('');
  const read = useCallback((page: PageParams) => enumerateBudgets(page), []);
  const table = useServerTable(read, 'budgets', t('The budgets could not be read.'));
  useLiveRefresh(['budget.', 'guard.', 'freeze.'], () => { void table.reload(); });
  const employeeName = useEmployeeNames(table.rows.map((row) => (row.scope === 'Employee' || row.scope === 'Subtree' ? row.scopeId : null)));
  const userName = useUserNames();

  async function clear() {
    const budget = clearing;
    setClearing(null);
    if (!budget) return;
    try {
      const cleared = await clearBudget(budget.id);
      pushToast('success', cleared.status?.freezeId ? t('The budget is gone. The freeze it placed stays until you release it.') : t('The budget is gone.'));
      void table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The budget was not removed.')));
    }
  }

  const draftOf = (budget: Budget): BudgetDraft => ({ scope: budget.scope, scopeId: budget.scopeId ?? '', measure: budget.measure, loginId: budget.loginId ?? '', period: budget.period, limit: String(budget.limit), action: budget.action, reason: budget.reason ?? '' });
  const setButton = <button type="button" className="btn btn-sm btn-primary" onClick={() => setEditing('new')}>{t('Set a budget')}</button>;

  const columns: DataTableColumn<Budget>[] = [
    {
      key: 'scope', label: t('For'), required: true,
      render: (row) => <>{t(BUDGET_SCOPE_TEXT[row.scope])}{row.scopeId && <div>{row.scope === 'Lineage' ? <Link to={lineageHref(row.scopeId)}>{t('Open it')}</Link> : <EmployeeRef name={employeeName(row.scopeId) ?? row.scopeId} id={row.scopeId} />}</div>}</>,
    },
    { key: 'limit', label: t('Budget'), required: true, render: (row) => <><strong>{budgetAmount(locale, row.measure, row.limit)}</strong><div className="text-dim">{t(BUDGET_MEASURE_TEXT[row.measure])}, {t(BUDGET_PERIOD_TEXT[row.period])}</div></> },
    {
      key: 'used', label: t('Used'), cellTitle: (row) => row.status?.note ?? '',
      render: (row) => <div className="guard-meter"><span>{budgetUsedText(t, locale, row)}</span>{row.status?.used != null && <GuardMeter limit={{ used: row.status.used, limit: row.status.limit, enabled: true }} label={t('Used')} />}</div>,
    },
    { key: 'action', label: t('When it is reached'), render: (row) => <>{t(BUDGET_ACTION_TEXT[row.action])}{row.status?.freezeId && <div><Link to={FREEZES_PATH}>{t('Frozen now')}</Link></div>}</> },
    { key: 'who', label: t('Set by'), defaultHidden: true, render: (row) => userName(row.setByUserId) ?? '-' },
    { key: 'reason', label: t('Note'), defaultHidden: true, render: (row) => row.reason ?? '-' },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row) => <span className="row-actions"><button type="button" className="btn btn-sm" onClick={() => setEditing(draftOf(row))}>{t('Edit')}</button><button type="button" className="btn btn-sm btn-danger" onClick={() => setClearing(row)}>{t('Remove')}</button></span>,
    },
  ];

  const empty = !table.loading && !table.error && table.rows.length === 0;
  return (
    <>
      {(table.error || error) && <ErrorState message={table.error || error} onRetry={() => { setError(''); void table.reload(); }} />}
      <DataTable
        tableKey="budgets" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Budgets')}
        toolbarExtra={empty ? undefined : setButton}
        placeholder={empty ? <EmptyState title={t('No budget is set')} actions={setButton}>{t('Armada needs none. If you want to be told, or to have work stop, at an amount of your own, set one here.')}</EmptyState> : undefined}
      />
      {editing && <BudgetDialog initial={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} onSaved={() => { setEditing(null); pushToast('success', t('The budget is saved.')); void table.reload(); }} />}
      <ConfirmDialog open={!!clearing} title={t('Remove this budget?')} message={t('Nothing is counted against it any more. A freeze it placed stays until you release it.')} confirmLabel={t('Remove')} danger onCancel={() => setClearing(null)} onConfirm={() => void clear()} />
    </>
  );
}
