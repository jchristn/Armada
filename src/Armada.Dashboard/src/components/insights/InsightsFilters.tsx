import { useEffect, useState } from 'react';
import { listCaptains, listRuntimeLogins, listVessels } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DUTIES, dutyName } from '../../lib/duties';
import { INSIGHT_FILTERS, INSIGHT_RANGES, type InsightFilter } from '../../lib/insights';

interface Choice { id: string; name: string }

interface InsightsFiltersProps {
  values: Partial<Record<InsightFilter | 'range', string | null>>;
  onChange: (changes: Partial<Record<InsightFilter | 'range', string | null>>) => void;
  employees: readonly Employee[];
  /** Work with no executive: only an administrator sees it. */
  direct: boolean;
}

const WHOSE: readonly InsightFilter[] = ['executiveId', 'subtreeId', 'employeeId'];
const MORE: readonly { filter: InsightFilter; label: string; all: string }[] = [
  { filter: 'vesselId', label: 'Vessel', all: 'Every vessel' }, { filter: 'duty', label: 'Duty', all: 'Every duty' }, { filter: 'captainId', label: 'Captain', all: 'Every captain' }, { filter: 'loginId', label: 'Login', all: 'Every login' },
];

/** The range and the filters of Insights. They are the address of the page, so a link keeps them. */
export default function InsightsFilters({ values, onChange, employees, direct }: InsightsFiltersProps) {
  const { t } = useLocale();
  const used = MORE.filter((item) => values[item.filter]).length;
  const [open, setOpen] = useState(used > 0);
  const [choices, setChoices] = useState<Partial<Record<InsightFilter, Choice[]>>>({});
  useEffect(() => {
    if (!open) return undefined;
    let current = true;
    const put = (filter: InsightFilter) => (page: { objects: Choice[] }) => { if (current) setChoices((held) => ({ ...held, [filter]: page.objects })); };
    listAll(listVessels).then(put('vesselId')).catch(() => undefined);
    listAll(listCaptains).then(put('captainId')).catch(() => undefined);
    listAll(listRuntimeLogins).then(put('loginId')).catch(() => undefined);
    return () => { current = false; };
  }, [open]);

  const whose = WHOSE.find((filter) => values[filter]);
  const chosen = whose ? `${whose}:${values[whose]}` : '';
  const managers = new Set(employees.map((employee) => employee.parentEmployeeId).filter(Boolean));
  const roots = employees.filter((employee) => !employee.parentEmployeeId && managers.has(employee.id));
  const teams = employees.filter((employee) => employee.parentEmployeeId && managers.has(employee.id));
  const group = (label: string, filter: InsightFilter, list: readonly Choice[]) => (list.length === 0 ? null : <optgroup label={label}>{list.map((item) => <option key={item.id} value={`${filter}:${item.id}`}>{item.name}</option>)}</optgroup>);
  const known = !chosen || chosen === 'executiveId:direct' || employees.some((employee) => employee.id === values[whose!]);

  return (
    <div className="insight-filters">
      <label>{t('Time')}<select value={values.range ?? ''} onChange={(event) => onChange({ range: event.target.value })}>{INSIGHT_RANGES.map((item) => <option key={item.key} value={item.key}>{t(item.label)}</option>)}</select></label>
      <label>{t('Whose work')}
        <select
          value={chosen} onChange={(event) => {
            const [filter, id] = event.target.value.split(/:(.*)/s);
            onChange({ ...Object.fromEntries(WHOSE.map((item) => [item, null])), ...(id ? { [filter]: id } : {}) });
          }}
        >
          <option value="">{t('Everybody')}</option>
          {!known && <option value={chosen}>{values[whose!]}</option>}
          {group(t('Organizations'), 'executiveId', [...roots, ...(direct ? [{ id: 'direct', name: t('Direct') }] : [])])}
          {group(t('Teams'), 'subtreeId', teams)}
          {group(t('Employees'), 'employeeId', employees)}
        </select>
      </label>
      {open ? MORE.map((item) => {
        const list = item.filter === 'duty' ? DUTIES.map((duty) => ({ id: duty, name: dutyName(duty, t) })) : choices[item.filter] ?? [];
        const value = values[item.filter] ?? '';
        return (
          <label key={item.filter}>{t(item.label)}
            <select value={value} onChange={(event) => onChange({ [item.filter]: event.target.value || null })}>
              <option value="">{t(item.all)}</option>
              {value && !list.some((choice) => choice.id === value) && <option value={value}>{value}</option>}
              {list.map((choice) => <option key={choice.id} value={choice.id}>{choice.name}</option>)}
            </select>
          </label>
        );
      }) : <button type="button" className="btn btn-sm" onClick={() => setOpen(true)} title={t('Filter by vessel, duty, captain or login.')}>{t('More filters')}</button>}
      {INSIGHT_FILTERS.some((filter) => values[filter]) && <button type="button" className="btn btn-sm" onClick={() => onChange(Object.fromEntries(INSIGHT_FILTERS.map((filter) => [filter, null])))}>{t('Clear filters')}</button>}
    </div>
  );
}
