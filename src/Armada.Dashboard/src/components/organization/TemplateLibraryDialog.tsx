import { useCallback, useState } from 'react';
import { apiErrorMessage, enumerateEmployeeTemplateLibrary, importEmployeeTemplate } from 'armada-ai-client';
import type { EmployeeTemplate, EmployeeTemplateLibraryEntry, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useServerTable } from '../../lib/useServerTable';
import DutyBadges from '../employees/DutyBadges';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';

/**
 * The library of roles that ships with Armada, in the order a whole company is hired in. Add From Library copies a role
 * into the tenant's templates; nobody is hired until a person or a manager hires from it.
 */
export default function TemplateLibraryDialog({ onClose, onAdded }: { onClose: () => void; onAdded: (template: EmployeeTemplate) => void }) {
  const { t } = useLocale();
  const read = useCallback((page: PageParams) => enumerateEmployeeTemplateLibrary(page), []);
  const table = useServerTable(read, 'employee-template-library', t('The library could not be read.'), 50);
  const [adding, setAdding] = useState<string | null>(null);
  const [error, setError] = useState('');

  async function add(entry: EmployeeTemplateLibraryEntry) {
    try {
      setAdding(entry.name);
      setError('');
      const template = await importEmployeeTemplate({ libraryName: entry.name });
      onAdded(template);
      void table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The role could not be added.')));
    } finally {
      setAdding(null);
    }
  }

  const columns: DataTableColumn<EmployeeTemplateLibraryEntry>[] = [
    { key: 'order', label: t('Order'), headerTitle: t('The order a whole company is hired in.'), cellClassName: 'text-dim', render: (entry) => entry.order },
    { key: 'title', label: t('Role'), required: true, render: (entry) => <><strong>{entry.title}</strong>{entry.description && <div className="text-dim">{entry.description}</div>}</> },
    { key: 'duties', label: t('Duties'), render: (entry) => <DutyBadges duties={entry.duties} /> },
    { key: 'reports', label: t('Reports to'), render: (entry) => entry.reportsTo ?? <span className="text-dim">-</span> },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (entry) => (entry.added
        ? <span className="text-dim">{t('Added')}</span>
        : <button type="button" className="btn btn-sm" disabled={adding !== null} onClick={() => void add(entry)} aria-label={t('Add {{role}}', { role: entry.title })}>{adding === entry.name ? t('Adding...') : t('Add')}</button>),
    },
  ];

  return (
    <DialogShell open size="xl" title={t('Add from library')} onClose={onClose}
      subtitle={t('Roles that ship with Armada. Adding one makes it a template here; it hires nobody.')}
      footer={<button type="button" className="btn" onClick={onClose}>{t('Close')}</button>}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="employee-template-library" columns={columns} rows={table.rows} rowKey={(entry) => entry.name} pagination={table.pagination} loading={table.loading} ariaLabel={t('Library')} />
    </DialogShell>
  );
}
