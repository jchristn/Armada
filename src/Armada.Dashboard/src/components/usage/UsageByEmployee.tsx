import { useCallback, useEffect, useState } from 'react';
import type { Employee, InsightsQuery } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { listWorkingEmployees } from '../../lib/employees';
import { insightRowHref, insightRowName } from '../../lib/insights';
import type { TokenUsageRangeValue } from '../../lib/tokenUsage';
import { useInsightDefinitions, useInsights } from '../../lib/useInsights';
import BarRows from '../insights/BarRows';
import ChartCard from '../insights/ChartCard';
import { useBucketLabel } from '../insights/chartParts';

const DRAWN = 12;

/** The range of whole days that covers the page's window. Employees are counted by the day. */
export const EMPLOYEE_RANGE: Record<TokenUsageRangeValue, string> = { hour: '7d', day: '7d', week: '7d', month: '30d', quarter: '12w', year: '52w' };

/** The tokens of each employee, and of each manager with everybody below. */
export default function UsageByEmployee({ range, captainId, narrowed, turn }: { range: TokenUsageRangeValue; captainId: string; /** The page is limited to a model or a Harbor, which these numbers do not know. */ narrowed: boolean; turn: number }) {
  const { t } = useLocale();
  const words = useInsightDefinitions();
  const day = useBucketLabel();
  const [employees, setEmployees] = useState<Employee[]>([]);
  useEffect(() => { listWorkingEmployees().then(setEmployees).catch(() => undefined); }, []);
  const nameOf = useCallback((id: string) => employees.find((employee) => employee.id === id)?.name ?? null, [employees]);
  const query: InsightsQuery = { range: EMPLOYEE_RANGE[range], ...(captainId ? { captainId } : {}) };
  const read = useInsights('Cost', query, turn);
  const period = read.report?.period;
  return (
    <section aria-label={t('Tokens by employee')}>
      {period && <p className="text-dim insight-period">{t('Employees are counted by whole days: {{from}} to {{to}}.', { from: day(period.from), to: day(period.to) })}{narrowed && <> {t('The model and Harbor filters do not change these two.')}</>}</p>}
      <div className="insight-grid">
        {(['tokensByEmployee', 'tokensByTeam'] as const).map((chart) => (
          <ChartCard key={chart} chart={chart} read={read} query={query} words={words} rowLabel={t(chart === 'tokensByEmployee' ? 'Employee' : 'Manager')} nameOf={nameOf} hidden={['unpricedTokens']} drawable={(table) => table.rows.some((row) => (row.values.tokens?.value ?? 0) > 0)}>
            {(table, label) => {
              const used = table.rows.filter((row) => (row.values.tokens?.value ?? 0) > 0).sort((a, b) => b.values.tokens.value! - a.values.tokens.value!);
              return (
                <>
                  <BarRows label={label} rows={used.slice(0, DRAWN).map((row) => ({ key: row.key, label: insightRowName(t, table, row), to: insightRowHref(table.id, row.key), value: row.values.tokens }))} />
                  {used.length > DRAWN && <p className="text-dim insight-note">{t('The first {{count}} are drawn. The table has everybody.', { count: DRAWN })}</p>}
                </>
              );
            }}
          </ChartCard>
        ))}
      </div>
    </section>
  );
}
