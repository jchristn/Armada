import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateEmployeeTemplates } from 'armada-ai-client';
import type { EmployeeTemplate, PageParams } from 'armada-ai-client/types/models';
import DutyBadges from '../components/employees/DutyBadges';
import TemplateImportDialog from '../components/organization/TemplateImportDialog';
import TemplateLibraryDialog from '../components/organization/TemplateLibraryDialog';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { employeeTemplateHref, TEMPLATE_SOURCE_TEXT } from '../lib/employeeTemplates';
import { useServerTable } from '../lib/useServerTable';

/**
 * Organization > Templates: job descriptions to hire from. The built-in employees are templates from the start; the
 * library of roles that ships with Armada is behind Add From Library, and a role file can be imported.
 */
export default function EmployeeTemplates() {
  const { t } = useLocale();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const { isAdmin, isTenantAdmin } = useAuth();
  const read = useCallback((page: PageParams) => enumerateEmployeeTemplates({ ...page, order: 'CreatedAscending' }), []);
  const table = useServerTable(read, 'employee-templates', t('The templates could not be read.'));
  const [library, setLibrary] = useState(false);
  const [importing, setImporting] = useState(false);
  const mayChange = isAdmin || isTenantAdmin;

  const added = (template: EmployeeTemplate) => {
    pushToast('success', t('Template "{{name}}" added.', { name: template.title }));
    void table.reload();
  };

  const columns: DataTableColumn<EmployeeTemplate>[] = [
    { key: 'title', label: t('Title'), required: true, render: (template) => <Link to={employeeTemplateHref(template.id)}>{template.title}</Link> },
    { key: 'name', label: t('Name'), cellClassName: 'mono text-dim', render: (template) => template.name },
    { key: 'duties', label: t('Duties'), render: (template) => <DutyBadges duties={template.duties} /> },
    { key: 'reports', label: t('Reports to'), render: (template) => template.reportsTo ?? <span className="text-dim">-</span> },
    { key: 'source', label: t('Source'), render: (template) => t(TEMPLATE_SOURCE_TEXT[template.source] ?? template.source) },
  ];

  return (
    <div>
      <PageHeader title={t('Templates')} subtitle={t('Job descriptions to hire from: title, duties, instructions and the role each usually reports to.')}
        actions={mayChange && (
          <>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => setLibrary(true)} title={t('Choose roles from the library that ships with Armada.')}>{t('Add from library')}</button>
            <button type="button" className="btn btn-sm" onClick={() => setImporting(true)} title={t('Add a template from a markdown role file.')}>{t('Import a role file')}</button>
          </>
        )} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="employee-templates" columns={columns} rows={table.rows} rowKey={(template) => template.id} pagination={table.pagination} loading={table.loading}
        onRowClick={(template) => navigate(employeeTemplateHref(template.id))} onRefresh={table.reload} ariaLabel={t('Templates')}
        emptyMessage={t('No templates yet. Add roles from the library.')} />
      {library && <TemplateLibraryDialog onClose={() => setLibrary(false)} onAdded={added} />}
      {importing && <TemplateImportDialog onClose={() => setImporting(false)} onImported={(template) => { setImporting(false); added(template); }} />}
    </div>
  );
}
