import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { apiErrorMessage, createEmployee, listCaptains, listPromptTemplates, updateEmployee } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Captain, Employee } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { DUTY_EXPLANATION } from '../../lib/duties';
import { employeeCreateBody, employeeForm, employeeFormError, employeeUpdateBody, listWorkingEmployees, ownTeamIds } from '../../lib/employees';
import { canChooseScope, resolveCreateScope, type ScopeViewer } from '../../lib/scoping';
import CaptainPicker from '../shared/CaptainPicker';
import DialogShell from '../shared/DialogShell';
import EmployeePriorityEditor from '../shared/EmployeePriorityEditor';
import ScopeSelect from '../shared/ScopeSelect';
import StageTimeFields from '../shared/StageTimeFields';
import DutyPicker from './DutyPicker';

const NAME_TIP = 'Unique name that missions, pipelines and captains refer to, for example Reviewer or Test Engineer. Required. Missions and stages keep following the employee when it is renamed.';
const BUILT_IN_NAME_TIP = 'A built-in employee cannot be renamed.';
const TITLE_TIP = 'Optional job title, shown beside the name in the org chart, for example Senior Reviewer.';
const DESCRIPTION_TIP = 'Optional note on what this employee is for. Shown in lists and pickers; it is not sent to the captain.';
const MANAGER_TIP = 'The employee this one reports to. None makes it the top of its own tree, and it then answers to a person.';
const TEMPLATE_TIP = 'The prompt template whose text tells the captain how to do this job. Required. Manage templates on the Prompts tab.';
const DEFAULT_CAPTAIN_TIP = 'Captain tried first for this employee\'s missions when Captain priorities is empty; if it is busy, work falls back by tier. None uses normal routing. Ignored once priorities are set.';
const SHARED_TIP = 'Every manager may give work to a shared employee. Only an administrator can share one, and it must be tenant-wide.';
const REASON_TIP = 'Optional. Why you change the definition; it is kept with the revision in the History tab.';

interface EmployeeFormDialogProps {
  open: boolean;
  /** The employee to change, or null to create one. */
  employee: Employee | null;
  onClose: () => void;
  /** Called with the stored employee after a save. */
  onSaved: (employee: Employee) => void;
}

/** Create or change an employee. Saving a change to the definition writes a revision. */
export default function EmployeeFormDialog({ open, employee, onClose, onSaved }: EmployeeFormDialogProps) {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const viewer: ScopeViewer = { isAdmin, isTenantAdmin, tenantId: user?.user?.tenantId, userId: user?.user?.id };
  const [form, setForm] = useState(() => employeeForm(employee, resolveCreateScope(viewer)));
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [templateNames, setTemplateNames] = useState<string[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!open) return;
    let cancelled = false;
    setForm(employeeForm(employee, resolveCreateScope({ isAdmin, isTenantAdmin, tenantId: null, userId: null })));
    setError('');
    setSaving(false);
    Promise.all([listAll(listPromptTemplates), listAll(listCaptains), listWorkingEmployees()])
      .then(([templates, captainPage, others]) => {
        if (cancelled) return;
        setTemplateNames(templates.objects.map((template) => template.name));
        setCaptains(captainPage.objects);
        setEmployees(others);
      })
      .catch((err: unknown) => { if (!cancelled) setError(apiErrorMessage(err, t('Failed to load the choices for this form. Close it and try again.'))); });
    return () => { cancelled = true; };
    // Only opening the dialog fills the form: a background refresh of the record must not undo what is being typed.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, employee?.id]);

  // Nobody reports to itself, to someone below it or to somebody in another tenant. The server refuses that too.
  const managers = useMemo(() => {
    const team = employee ? ownTeamIds(employee.id, employees) : new Set<string>();
    const tenantId = employee?.tenantId ?? viewer.tenantId;
    return employees.filter((candidate) => !team.has(candidate.id) && (!tenantId || candidate.tenantId === tenantId)).sort((a, b) => a.name.localeCompare(b.name));
  }, [employee, employees, viewer.tenantId]);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    const problem = employeeFormError(form);
    if (problem) { setError(t(problem)); return; }
    try {
      setSaving(true);
      setError('');
      onSaved(employee ? await updateEmployee(employee.id, employeeUpdateBody(form, employee)) : await createEmployee(employeeCreateBody(form)));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Save failed.')));
    } finally {
      setSaving(false);
    }
  }

  const chooseScope = canChooseScope(viewer);
  return (
    <DialogShell open={open} title={employee ? t('Edit Employee') : t('Create Employee')} onClose={onClose} size="lg" className="employee-edit-dialog" dismissible={!saving}
      footer={(
        <>
          <button type="submit" form="employee-edit-form" className="btn btn-primary" disabled={saving} title={employee ? t('Save changes to this employee. Missions assigned after saving use the new settings.') : t('Create this employee.')}>{saving ? t('Saving...') : t('Save')}</button>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
        </>
      )}>
      <form id="employee-edit-form" onSubmit={(event) => void handleSubmit(event)}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <div className="employee-edit-layout">
          <div className="employee-edit-settings">
            <label title={t(employee?.isBuiltIn ? BUILT_IN_NAME_TIP : NAME_TIP)}>{t('Name')}<input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} required disabled={employee?.isBuiltIn} /></label>
            <label title={t(TITLE_TIP)}>{t('Job title')}<input value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} /></label>
            <label title={t(DESCRIPTION_TIP)}>{t('Description')}<textarea value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} rows={3} placeholder={t('Optional description of this employee...')} /></label>
            <label title={t(MANAGER_TIP)}>{t('Manager')}
              <select value={form.managerId} onChange={(e) => setForm({ ...form, managerId: e.target.value })}>
                <option value="">{t('None (answers to a person)')}</option>
                {form.managerId && !managers.some((m) => m.id === form.managerId) && <option value={form.managerId}>{form.managerId}</option>}
                {managers.map((manager) => <option key={manager.id} value={manager.id}>{manager.name}</option>)}
              </select>
            </label>
            <label title={t(TEMPLATE_TIP)}>{t('Prompt Template Name')}
              <select value={form.promptTemplateName} onChange={(e) => setForm({ ...form, promptTemplateName: e.target.value })} required>
                <option value="">{t('Select a template...')}</option>
                {form.promptTemplateName && !templateNames.includes(form.promptTemplateName) && <option value={form.promptTemplateName}>{form.promptTemplateName}</option>}
                {templateNames.map((name) => <option key={name} value={name}>{name}</option>)}
              </select>
            </label>
            <label title={t(DEFAULT_CAPTAIN_TIP)}>{t('Default Captain')}
              <CaptainPicker title={t(DEFAULT_CAPTAIN_TIP)} captains={captains} value={form.defaultCaptainId} onChange={(captainId) => setForm({ ...form, defaultCaptainId: captainId })} autoLabel={t('None (default routing)')} />
              <span className="text-dim form-help">{t('Used only when captain priorities is empty.')}</span>
            </label>
            <ScopeSelect viewer={viewer} value={form.scope} onChange={(scope) => setForm({ ...form, scope, shared: form.shared && scope === 'TenantWide' })} />
            {chooseScope && (
              <label className="employee-edit-check" title={t(SHARED_TIP)}>
                <input type="checkbox" checked={form.shared} disabled={form.scope !== 'TenantWide'} onChange={(e) => setForm({ ...form, shared: e.target.checked })} />
                <span>{t('Shared: every manager may give it work')}</span>
              </label>
            )}
            {employee && <label title={t(REASON_TIP)}>{t('Reason for the change')}<input value={form.reason} onChange={(e) => setForm({ ...form, reason: e.target.value })} /></label>}
          </div>
          <DutyPicker ordered value={form.duties} onChange={(duties) => setForm({ ...form, duties })} legend={t('Duties')} help={`${t(DUTY_EXPLANATION)} ${t('Work that names this employee and no duty runs with its default duty.')}`} />
          <EmployeePriorityEditor value={form.routing} onChange={(routing) => setForm({ ...form, routing })} employee={employee?.id} />
          <EmployeePriorityEditor value={form.routing} onChange={(routing) => setForm({ ...form, routing })} list="ladder" employee={employee?.id} />
          <div className="employee-edit-stage-time">
            <h4>{t('Stage time')}</h4>
            <StageTimeFields value={form.stageTime} onChange={(stageTime) => setForm({ ...form, stageTime })} />
          </div>
        </div>
      </form>
    </DialogShell>
  );
}
