import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, deleteEmployeeTemplate, getEmployeeTemplate } from 'armada-ai-client';
import type { EmployeeTemplate } from 'armada-ai-client/types/models';
import DutyBadges from '../components/employees/DutyBadges';
import HireEmployeeDialog from '../components/organization/HireEmployeeDialog';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import Markdown from '../components/shared/Markdown';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { employeeHref } from '../lib/employees';
import { canDeleteTemplate, TEMPLATE_SOURCE_TEXT } from '../lib/employeeTemplates';

const TEMPLATES = '/organization?tab=templates';

/** One employee template: the job description an employee is hired from. */
export default function EmployeeTemplateDetail() {
  const { t } = useLocale();
  const { id = '' } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const { isAdmin, isTenantAdmin } = useAuth();
  const [template, setTemplate] = useState<EmployeeTemplate | null>(null);
  const [missing, setMissing] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [error, setError] = useState('');
  const [hiring, setHiring] = useState(false);
  const [deleting, setDeleting] = useState(false);

  const load = useCallback(async () => {
    try {
      setLoadError('');
      setTemplate(await getEmployeeTemplate(id));
    } catch (err: unknown) {
      if (err instanceof ApiError && err.status === 404) setMissing(true);
      else setLoadError(apiErrorMessage(err, t('The template could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { void load(); }, [load]);

  async function handleDelete() {
    if (!template) return;
    try {
      await deleteEmployeeTemplate(template.id);
      pushToast('warning', t('Template "{{name}}" removed.', { name: template.title }));
      navigate(TEMPLATES);
    } catch (err: unknown) {
      setDeleting(false);
      setError(apiErrorMessage(err, t('The template could not be removed.')));
    }
  }

  const breadcrumb = [{ label: t('Templates'), to: TEMPLATES }, { label: template?.title ?? id }];
  if (!template) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Template')} />
        {missing ? <EmptyState title={t('Template not found.')} actions={<Link className="btn btn-primary" to={TEMPLATES}>{t('Open Templates')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : loadError ? <ErrorState message={loadError} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const fields: { label: string; value: ReactNode }[] = [
    { label: t('Name'), value: <code>{template.name}</code> },
    { label: t('Duties'), value: <DutyBadges duties={template.duties} /> },
    { label: t('Reports to'), value: template.reportsTo ?? t('None') },
    { label: t('Category'), value: template.category ?? t('None') },
    { label: t('Source'), value: t(TEMPLATE_SOURCE_TEXT[template.source] ?? template.source) },
    { label: t('Prompt Template Name'), value: template.promptTemplateName ?? t('None') },
    { label: t('Suggested skills'), value: template.suggestedSkills.join(', ') || t('None') },
    { label: t('Duties it asks for that Armada does not have yet'), value: template.plannedDuties.join(', ') || t('None') },
  ];
  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={template.title} subtitle={template.description ?? undefined}
        actions={(
          <>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => setHiring(true)} title={t('Hire an employee from this template. You see first what happens.')}>{t('Hire')}</button>
            {(isAdmin || isTenantAdmin) && canDeleteTemplate(template.source) && (
              <button type="button" className="btn btn-danger btn-sm" onClick={() => setDeleting(true)} title={t('Remove this template. Employees hired from it stay as they are.')}>{t('Remove')}</button>
            )}
          </>
        )} />
      <div className="card">
        <div className="detail-grid">
          {fields.map((field) => <div className="detail-field" key={field.label}><span className="detail-label">{field.label}</span><span>{field.value}</span></div>)}
        </div>
      </div>
      <div className="card">
        <h3>{t('Instructions')}</h3>
        {template.instructions ? <Markdown>{template.instructions}</Markdown> : <p className="text-dim">{t('None')}</p>}
      </div>
      {hiring && <HireEmployeeDialog template={template} onClose={() => setHiring(false)} onHired={(result, name) => {
        setHiring(false);
        if (result.outcome !== 'Hired') { pushToast('info', t('The hire waits in Needs You for a person to approve it.')); return; }
        pushToast('success', t('{{name}} is hired.', { name }));
        if (result.employee) navigate(employeeHref(result.employee.id));
      }} />}
      <ConfirmDialog open={deleting} title="Remove template" message={t('Remove "{{name}}"? Employees hired from it stay as they are.', { name: template.title })}
        confirmLabel="Remove" danger onConfirm={() => void handleDelete()} onCancel={() => setDeleting(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
