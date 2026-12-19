import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { enumerateEmployees, findEmployees, getAgentCard } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { DirectoryEntry, DirectorySearchQuery, Duty, Employee, PageParams } from 'armada-ai-client/types/models';
import ExposureDialog from '../components/a2a/ExposureDialog';
import TryItPanel from '../components/a2a/TryItPanel';
import DutyBadges from '../components/employees/DutyBadges';
import ActionMenu from '../components/shared/ActionMenu';
import CopyButton from '../components/shared/CopyButton';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import DialogShell from '../components/shared/DialogShell';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { DUTIES, dutyName } from '../lib/duties';
import { employeeHref } from '../lib/employees';
import { a2aBase, a2aPath, cardUrl, EXPOSURE_TEXT, knownExposure } from '../lib/exposure';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useServerTable } from '../lib/useServerTable';

/**
 * Organization > Directory: find an employee by duty, skill, tag or words. Each match says how it is reached from where
 * the search starts: directly, or through a common manager, and who reaches it from outside Armada. Employees use the same directory through find_employees.
 */
export default function Directory() {
  const { t } = useLocale();
  const [draft, setDraft] = useState<DirectorySearchQuery>({});
  const [query, setQuery] = useState<DirectorySearchQuery>({});
  const read = useCallback((page: PageParams) => findEmployees({ ...query, ...page }), [query]);
  const table = useServerTable(read, 'organization-directory', t('The directory could not be searched.'));

  // The directory does not say who reaches an employee from outside; the employee itself does.
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const [employees, setEmployees] = useState<Record<string, Employee>>({});
  const [exposing, setExposing] = useState<Employee | null>(null);
  const [trying, setTrying] = useState<Employee | null>(null);
  const loadEmployees = useCallback(() => {
    listAll(enumerateEmployees, { excludeRetired: true }).then((page) => setEmployees(Object.fromEntries(page.objects.map((employee) => [employee.id, employee])))).catch(() => undefined);
  }, []);
  useEffect(() => { loadEmployees(); }, [loadEmployees]);
  // Where the server is published is on its cards. One exposed employee tells it for all.
  const [base, setBase] = useState(window.location.origin);
  const exposedId = Object.values(employees).find((employee) => knownExposure(employee.exposure) !== 'None')?.id;
  useEffect(() => {
    if (exposedId) getAgentCard(exposedId).then((detail) => setBase(a2aBase(detail.card.supportedInterfaces[0]?.url) ?? window.location.origin)).catch(() => undefined);
  }, [exposedId]);
  useLiveRefresh(['employee.'], () => { void table.reload(); loadEmployees(); });
  const mayExpose = (employee: Employee) => isAdmin || isTenantAdmin || (!!employee.ownerUserId && employee.ownerUserId === user?.user?.id);

  function search(event: FormEvent) {
    event.preventDefault();
    const clean = (value: string | null | undefined) => value?.trim() || null;
    setQuery({ text: clean(draft.text), duty: draft.duty || null, skill: clean(draft.skill), tag: clean(draft.tag) });
  }

  const columns: DataTableColumn<DirectoryEntry>[] = [
    { key: 'name', label: t('Name'), required: true, render: (entry) => <><Link to={employeeHref(entry.employeeId)}>{entry.name}</Link>{entry.title && entry.title !== entry.name && <div className="text-dim">{entry.title}</div>}</> },
    { key: 'duties', label: t('Duties'), render: (entry) => <DutyBadges duties={entry.duties} /> },
    { key: 'skills', label: t('Skills'), cellClassName: 'truncate-cell', render: (entry) => entry.skills.join(', ') || <span className="text-dim">-</span> },
    { key: 'manager', label: t('Manager'), render: (entry) => (entry.managerEmployeeId ? <Link to={employeeHref(entry.managerEmployeeId)}>{entry.managerName ?? entry.managerEmployeeId}</Link> : <span className="text-dim">{t('answers to a person')}</span>) },
    // The way to an employee depends on who asks: it is known for a search that an employee makes, not for a person.
    ...(table.rows.some((entry) => entry.reach?.text) ? [{ key: 'reach', label: t('How to reach it'), headerTitle: t('Whether it can be given work directly, or through the manager two teams share.'), render: (entry: DirectoryEntry) => entry.reach?.text ?? <span className="text-dim">-</span> }] : []),
    {
      key: 'exposure', label: t('From outside'), headerTitle: t('Who can reach it from outside Armada, over A2A.'),
      render: (entry) => {
        const employee = employees[entry.employeeId];
        if (!employee) return <span className="text-dim">-</span>;
        const exposure = knownExposure(employee.exposure);
        const url = employee.handle ? cardUrl(base, employee.tenantId ?? 'default', employee.handle) : null;
        return (
          <span className="directory-exposure">
            <span className={`tag exposure-${exposure.toLowerCase()}`}>{t(EXPOSURE_TEXT[exposure])}</span>
            {exposure !== 'None' && url && <span className="card-address"><code title={url}>{a2aPath(employee.tenantId ?? 'default', employee.handle ?? '')}</code> <CopyButton text={url} title={t('Copy the address of the card.')} /></span>}
          </span>
        );
      },
    },
    { key: 'description', label: t('Description'), defaultHidden: true, cellClassName: 'truncate-cell', render: (entry) => entry.description ?? '' },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (entry) => {
        const employee = employees[entry.employeeId];
        if (!employee) return null;
        return (
          <span className="row-actions">
            {knownExposure(employee.exposure) !== 'None' && employee.handle && <button type="button" className="btn btn-sm" onClick={() => setTrying(employee)} aria-label={t('Try {{name}}', { name: employee.name })}>{t('Try it')}</button>}
            {mayExpose(employee) && <ActionMenu id={`directory-${employee.id}`} items={[{ label: 'Change exposure', title: 'You see who could reach it before anything changes.', onClick: () => setExposing(employee) }]} />}
          </span>
        );
      },
    },
  ];

  return (
    <div>
      <PageHeader title={t('Directory')} subtitle={t('Find who can do a kind of work, by duty, skill, tag or words.')} />
      <form className="directory-search" onSubmit={search} role="search" aria-label={t('Search the directory')}>
        <label className="form-field">
          <span>{t('Words')}</span>
          <input type="search" value={draft.text ?? ''} onChange={(event) => setDraft({ ...draft, text: event.target.value })} placeholder={t('Name, title or description')} />
        </label>
        <label className="form-field">
          <span>{t('Duty')}</span>
          <select value={draft.duty ?? ''} onChange={(event) => setDraft({ ...draft, duty: (event.target.value || null) as Duty | null })}>
            <option value="">{t('Any duty')}</option>
            {DUTIES.map((duty) => <option key={duty} value={duty}>{dutyName(duty, t)}</option>)}
          </select>
        </label>
        <label className="form-field">
          <span>{t('Skill')}</span>
          <input type="text" value={draft.skill ?? ''} onChange={(event) => setDraft({ ...draft, skill: event.target.value })} placeholder={t('Skill name or ID')} />
        </label>
        <label className="form-field">
          <span>{t('Tag')}</span>
          <input type="text" value={draft.tag ?? ''} onChange={(event) => setDraft({ ...draft, tag: event.target.value })} />
        </label>
        <button type="submit" className="btn btn-primary">{t('Search')}</button>
      </form>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="organization-directory" columns={columns} rows={table.rows} rowKey={(entry) => entry.employeeId} pagination={table.pagination} loading={table.loading}
        onRefresh={table.reload} ariaLabel={t('Directory')} emptyMessage={t('Nobody matches. Try fewer words, or another duty.')} />
      {exposing && <ExposureDialog employee={exposing} onClose={() => setExposing(null)} onChanged={(saved) => {
        setExposing(null);
        setEmployees((current) => ({ ...current, [saved.id]: saved }));
        pushToast('success', t('{{name}} is now: {{exposure}}.', { name: saved.name, exposure: t(EXPOSURE_TEXT[knownExposure(saved.exposure)]) }));
      }} />}
      {trying && <DialogShell open title={t('Try {{name}}', { name: trying.name })} onClose={() => setTrying(null)}><TryItPanel employee={trying} /></DialogShell>}
    </div>
  );
}
