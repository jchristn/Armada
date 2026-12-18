import { useCallback, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { findEmployees } from 'armada-ai-client';
import type { DirectoryEntry, DirectorySearchQuery, Duty, PageParams } from 'armada-ai-client/types/models';
import DutyBadges from '../components/employees/DutyBadges';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { DUTIES, dutyName } from '../lib/duties';
import { employeeHref } from '../lib/employees';
import { useServerTable } from '../lib/useServerTable';

/**
 * Organization > Directory: find an employee by duty, skill, tag or words. Each match says how it is reached from where
 * the search starts: directly, or through a common manager. Employees use the same directory through find_employees.
 */
export default function Directory() {
  const { t } = useLocale();
  const [draft, setDraft] = useState<DirectorySearchQuery>({});
  const [query, setQuery] = useState<DirectorySearchQuery>({});
  const read = useCallback((page: PageParams) => findEmployees({ ...query, ...page }), [query]);
  const table = useServerTable(read, 'organization-directory', t('The directory could not be searched.'));

  function search(event: FormEvent) {
    event.preventDefault();
    const clean = (value: string | null | undefined) => value?.trim() || null;
    setQuery({ text: clean(draft.text), duty: draft.duty || null, skill: clean(draft.skill), tag: clean(draft.tag) });
  }

  const columns: DataTableColumn<DirectoryEntry>[] = [
    { key: 'name', label: t('Name'), required: true, render: (entry) => <Link to={employeeHref(entry.employeeId)}>{entry.name}</Link> },
    { key: 'title', label: t('Title'), render: (entry) => entry.title ?? <span className="text-dim">-</span> },
    { key: 'duties', label: t('Duties'), render: (entry) => <DutyBadges duties={entry.duties} /> },
    { key: 'skills', label: t('Skills'), render: (entry) => entry.skills.join(', ') || <span className="text-dim">-</span> },
    { key: 'manager', label: t('Manager'), render: (entry) => (entry.managerEmployeeId ? <Link to={employeeHref(entry.managerEmployeeId)}>{entry.managerName ?? entry.managerEmployeeId}</Link> : <span className="text-dim">{t('answers to a person')}</span>) },
    // The way to an employee depends on who asks: it is known for a search that an employee makes, not for a person.
    ...(table.rows.some((entry) => entry.reach?.text) ? [{ key: 'reach', label: t('How to reach it'), headerTitle: t('Whether it can be given work directly, or through the manager two teams share.'), render: (entry: DirectoryEntry) => entry.reach?.text ?? <span className="text-dim">-</span> }] : []),
    { key: 'description', label: t('Description'), defaultHidden: true, cellClassName: 'truncate-cell', render: (entry) => entry.description ?? '' },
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
    </div>
  );
}
