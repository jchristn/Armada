import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import {
  createProjectProfile,
  deleteProjectProfile,
  getProjectProfile,
  listFleets,
  listVessels,
  previewEmployeePrompt,
  updateProjectProfile,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import { DUTIES, dutyName } from '../lib/duties';
import { employeeNames, listWorkingEmployees } from '../lib/employees';
import { blankEmployeeOverride, KNOWN_EMPLOYEES, splitList } from '../lib/configuration';
import type { Duty, Employee, Fleet, EmployeeOverride, EmployeePromptPreview, ProjectProfile, Vessel } from 'armada-ai-client/types/models';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import CopyButton from '../components/shared/CopyButton';
import ErrorModal from '../components/shared/ErrorModal';
import JsonViewer from '../components/shared/JsonViewer';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { canEdit as canEditScoped, type ScopeViewer } from '../lib/scoping';
import { useDeleteProgress } from '../lib/useDeleteProgress';




const NAME_TIP = 'Name for this project profile, for example web-app or payments-service. Required.';
const DESCRIPTION_TIP = 'Optional note on what this profile customizes.';
const SCOPE_TIP = 'Which vessels the profile applies to: Global for all, Fleet for one fleet\'s vessels, Vessel for one repository. A vessel uses its Vessel profile first, then Fleet, then Global.';
const FLEET_TIP = 'The fleet whose vessels this profile applies to. Required when Scope is Fleet.';
const VESSEL_TIP = 'The single repository this profile applies to. Required when Scope is Vessel.';
const PIPELINE_TIP = 'ID of the pipeline (ppl_ prefix) missions for these vessels run through, copied from the Pipelines tab. Blank keeps the vessel or fleet default pipeline.';
const WORKFLOW_TIP = 'ID of the workflow profile (wfp_ prefix) whose commands these vessels use for checks, copied from the Workflow Profiles tab. Blank uses normal workflow profile matching.';
const SKILLS_TIP = 'Skills to add to every mission prompt for these vessels, one name or ID per line, for example tdd. Unknown or inactive skills are skipped.';
const DEFAULT_TIP = 'When several active profiles match the same vessel at the same scope, the default one is used. Otherwise the most recently updated wins.';
const ACTIVE_TIP = 'On: Armada can use this profile. Off: it is never chosen, even when a vessel names it.';
const OVERRIDE_DUTY_TIP = 'The duty this override applies to, for an employee that has several. Every duty applies it to all its work.';
const OVERRIDE_EMPLOYEE_TIP = 'Name of the employee to customize, for example Software Engineer or Principal Architect. It must match the employee name exactly.';
const OVERRIDE_TEMPLATE_TIP = 'Prompt template to use for this employee on these vessels instead of its own, for example employee.architect.strict. Blank keeps the employee\'s template.';
const OVERRIDE_ENABLED_TIP = 'On: the override is applied. Off: it is kept here but ignored.';
const OVERRIDE_INSTRUCTIONS_TIP = 'Extra text added to the end of the employee\'s prompt for these vessels, for example Always update the API docs. Optional.';

export default function ProjectProfileDetail() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const viewer: ScopeViewer = { isAdmin, isTenantAdmin, tenantId: user?.user?.tenantId, userId: user?.user?.id };
  const { t, formatDateTime } = useLocale();
  const deletion = useDeleteProgress();
  const { pushToast } = useNotifications();

  const createMode = id === 'new';

  const [profile, setProfile] = useState<ProjectProfile | null>(null);
  const canManage = createMode ? true : (profile ? canEditScoped(viewer, { scope: profile.ownershipScope, tenantId: profile.tenantId, userId: profile.userId }) : (isAdmin || isTenantAdmin));
  const [fleets, setFleets] = useState<Fleet[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [fleetsLoading, setFleetsLoading] = useState(true);
  const [vesselsLoading, setVesselsLoading] = useState(true);
  const [name, setName] = useState('Default Project Profile');
  const [description, setDescription] = useState('');
  const [scope, setScope] = useState<'Global' | 'Fleet' | 'Vessel'>('Global');
  const [fleetId, setFleetId] = useState('');
  const [vesselId, setVesselId] = useState('');
  const [isDefault, setIsDefault] = useState(false);
  const [active, setActive] = useState(true);
  const [defaultPipelineId, setDefaultPipelineId] = useState('');
  const [workflowProfileId, setWorkflowProfileId] = useState('');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [overrides, setOverrides] = useState<EmployeeOverride[]>([]);
  const [skills, setSkills] = useState('');
  const [loading, setLoading] = useState(!createMode);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  // A failed entity load (for example a stale link) renders an error state instead of an empty editor.
  const [loadFailure, setLoadFailure] = useState<{ id: string | undefined; message: string } | null>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [jsonOpen, setJsonOpen] = useState(false);

  const [previewEmployee, setPreviewEmployee] = useState('Principal Architect');
  const [preview, setPreview] = useState<EmployeePromptPreview | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);

  // Without the employees the built-in names are still offered.
  useEffect(() => { listWorkingEmployees().then(setEmployees).catch(() => {}); }, []);

  useEffect(() => {
    void listAll(listFleets).then((r) => setFleets(r.objects || [])).catch(() => {}).finally(() => setFleetsLoading(false));
    void listAll(listVessels).then((r) => setVessels(r.objects || [])).catch(() => {}).finally(() => setVesselsLoading(false));
    if (createMode) return;
    setLoading(true);
    getProjectProfile(id!)
      .then((p) => {
        setProfile(p);
        setName(p.name);
        setDescription(p.description || '');
        setScope(p.scope);
        setFleetId(p.fleetId || '');
        setVesselId(p.vesselId || '');
        setIsDefault(p.isDefault);
        setActive(p.active);
        setDefaultPipelineId(p.defaultPipelineId || '');
        setWorkflowProfileId(p.workflowProfileId || '');
        setOverrides(p.employeeOverrides || []);
        setSkills((p.skills || []).join('\n'));
        setError('');
      })
      .catch((err: unknown) => setLoadFailure({ id, message: err instanceof Error ? err.message : t('Failed to load project profile.') }))
      .finally(() => setLoading(false));
  }, [id, createMode]);

  function buildPayload(): Partial<ProjectProfile> {
    return {
      name,
      description: description || null,
      scope,
      fleetId: scope === 'Fleet' ? (fleetId || null) : null,
      vesselId: scope === 'Vessel' ? (vesselId || null) : null,
      isDefault,
      active,
      defaultPipelineId: defaultPipelineId || null,
      workflowProfileId: workflowProfileId || null,
      employeeOverrides: overrides.map((o) => ({
        employeeName: o.employeeName.trim(),
        duty: o.duty ?? null,
        promptTemplateName: o.promptTemplateName || null,
        additionalInstructions: o.additionalInstructions || null,
        enabled: o.enabled,
      })),
      skills: splitList(skills),
    };
  }

  async function handleSave() {
    setSaving(true);
    try {
      if (createMode) {
        const created = await createProjectProfile(buildPayload());
        pushToast('success', t('Project profile "{{name}}" created.', { name: created.name }));
        navigate(`/project-profiles/${created.id}`);
      } else {
        const updated = await updateProjectProfile(id!, buildPayload());
        setProfile(updated);
        pushToast('success', t('Project profile "{{name}}" saved.', { name: updated.name }));
      }
      setError('');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('Save failed.'));
    } finally {
      setSaving(false);
    }
  }

  async function handleDelete() {
    setConfirmOpen(false);
    if (!(await deletion.run({ kind: 'projectProfile', action: () => deleteProjectProfile(id!), errorMessage: (err) => err instanceof Error ? err.message : t('Delete failed.') }))) return;
    pushToast('warning', t('Project profile deleted.'));
    navigate('/configuration?tab=project-profiles');
  }

  async function loadPreview() {
    if (createMode) return;
    setPreviewLoading(true);
    try {
      const data = await previewEmployeePrompt(id!, previewEmployee);
      setPreview(data);
      setError('');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('Preview failed.'));
    } finally {
      setPreviewLoading(false);
    }
  }

  function updateOverride(index: number, patch: Partial<EmployeeOverride>) {
    setOverrides((current) => current.map((o, i) => (i === index ? { ...o, ...patch } : o)));
  }

  if (loading) return <p className="text-dim">{t('Loading...')}</p>;

  if (!createMode && loadFailure && loadFailure.id === id) {
    return (
      <div>
        <PageHeader breadcrumb={[{ label: t('Project Profiles'), to: '/configuration?tab=project-profiles' }, { label: id || '' }]} title={id || ''} />
        <ErrorState message={loadFailure.message} />
      </div>
    );
  }

  return (
    <div>
      <PageHeader
        breadcrumb={[
          { label: t('Project Profiles'), to: '/configuration?tab=project-profiles' },
          { label: createMode ? t('New Project Profile') : name },
        ]}
        title={createMode ? t('Create Project Profile') : name}
        actions={
          <>
            {!createMode && <StatusBadge status={active ? 'Active' : 'Inactive'} />}
            {!createMode && profile && (
              <button className="btn btn-sm" onClick={() => setJsonOpen(true)} title={t('Show this profile\'s saved record as JSON, as the API returns it. Unsaved edits are not included.')}>{t('View JSON')}</button>
            )}
            {!createMode && canManage && (
              <button className="btn btn-sm btn-danger" onClick={() => setConfirmOpen(true)} title={t('Permanently delete this profile. Vessels using it fall back to their fleet or global profile. You confirm first.')}>{t('Delete')}</button>
            )}
          </>
        }
      />

      <ErrorModal error={error} onClose={() => setError('')} />
      <JsonViewer open={jsonOpen} title={profile?.name || t('Project Profile')} data={profile} onClose={() => setJsonOpen(false)} />
      {deletion.dialog}
      <ConfirmDialog
        open={confirmOpen}
        title={t('Delete Project Profile')}
        message={t('Delete this project profile? This cannot be undone.')}
        onConfirm={handleDelete}
        onCancel={() => setConfirmOpen(false)}
      />

      {!canManage && (
        <div className="alert alert-error" style={{ marginBottom: '1rem' }}>
          {t('You can view this project profile, but only tenant administrators can change it.')}
        </div>
      )}

      {!createMode && profile && (
        <div className="detail-grid" style={{ marginBottom: '1rem' }}>
          <div className="detail-field">
            <span className="detail-label" title={t('Unique project profile ID (ppf_ prefix).')}>{t('ID')}</span>
            <span className="id-display">
              <span className="mono">{profile.id}</span>
              <CopyButton text={profile.id} />
            </span>
          </div>
          <div className="detail-field">
            <span className="detail-label">{t('Created')}</span>
            <span>{formatDateTime(profile.createdUtc)}</span>
          </div>
          <div className="detail-field">
            <span className="detail-label">{t('Last Updated')}</span>
            <span>{formatDateTime(profile.lastUpdateUtc)}</span>
          </div>
          <div className="detail-field">
            <span className="detail-label" title={t('Only active profiles are used. An inactive profile is never chosen, even when a vessel names it.')}>{t('Status')}</span>
            <StatusBadge status={active ? 'Active' : 'Inactive'} />
          </div>
        </div>
      )}

      <div className="card" style={{ padding: '1rem', marginBottom: '1rem' }}>
        <div className="detail-form-grid">
          <label className="form-field" title={t(NAME_TIP)}>
            <span>{t('Name')}</span>
            <input type="text" title={t(NAME_TIP)} value={name} onChange={(e) => setName(e.target.value)} disabled={!canManage} />
          </label>
          <label className="form-field" title={t(DESCRIPTION_TIP)}>
            <span>{t('Description')}</span>
            <input type="text" title={t(DESCRIPTION_TIP)} value={description} onChange={(e) => setDescription(e.target.value)} disabled={!canManage} />
          </label>
          <label className="form-field" title={t(SCOPE_TIP)}>
            <span>{t('Scope')}</span>
            <select title={t(SCOPE_TIP)} value={scope} onChange={(e) => setScope(e.target.value as typeof scope)} disabled={!canManage}>
              <option value="Global">{t('Global')}</option>
              <option value="Fleet">{t('Fleet')}</option>
              <option value="Vessel">{t('Vessel')}</option>
            </select>
          </label>
          {scope === 'Fleet' && (
            <label className="form-field" title={t(FLEET_TIP)}>
              <span>{t('Fleet')}</span>
              <select title={t(FLEET_TIP)} value={fleetId} onChange={(e) => setFleetId(e.target.value)} disabled={!canManage}>
                <option value="">{t('Select a fleet...')}</option>
                {fleets.map((f) => <option key={f.id} value={f.id}>{f.name}</option>)}
                {fleetsLoading && fleetId && !fleets.some((f) => f.id === fleetId) && <option value={fleetId}>{t('Loading...')}</option>}
              </select>
            </label>
          )}
          {scope === 'Vessel' && (
            <label className="form-field" title={t(VESSEL_TIP)}>
              <span>{t('Vessel')}</span>
              <select title={t(VESSEL_TIP)} value={vesselId} onChange={(e) => setVesselId(e.target.value)} disabled={!canManage}>
                <option value="">{t('Select a vessel...')}</option>
                {vessels.map((v) => <option key={v.id} value={v.id}>{v.name}</option>)}
                {vesselsLoading && vesselId && !vessels.some((v) => v.id === vesselId) && <option value={vesselId}>{t('Loading...')}</option>}
              </select>
            </label>
          )}
          <label className="form-field" title={t(PIPELINE_TIP)}>
            <span>{t('Default Pipeline ID')}</span>
            <input type="text" title={t(PIPELINE_TIP)} value={defaultPipelineId} onChange={(e) => setDefaultPipelineId(e.target.value)} placeholder="ppl_..." disabled={!canManage} />
          </label>
          <label className="form-field" title={t(WORKFLOW_TIP)}>
            <span>{t('Workflow Profile ID')}</span>
            <input type="text" title={t(WORKFLOW_TIP)} value={workflowProfileId} onChange={(e) => setWorkflowProfileId(e.target.value)} placeholder="wfp_..." disabled={!canManage} />
          </label>
          <label className="checkbox-row" title={t(DEFAULT_TIP)}>
            <input type="checkbox" title={t(DEFAULT_TIP)} checked={isDefault} onChange={(e) => setIsDefault(e.target.checked)} disabled={!canManage} />
            <span>{t('Default for scope')}</span>
          </label>
          <label className="checkbox-row" title={t(ACTIVE_TIP)}>
            <input type="checkbox" title={t(ACTIVE_TIP)} checked={active} onChange={(e) => setActive(e.target.checked)} disabled={!canManage} />
            <span>{t('Active')}</span>
          </label>
        </div>
      </div>

      <div className="card" style={{ padding: '1rem', marginBottom: '1rem' }}>
        <div className="view-header" style={{ marginBottom: '0.5rem' }}>
          <h3 title={t('Per-project changes to an employee: use a different prompt template and/or add instructions, without changing the shared employee.')}>{t('Employee Overrides')}</h3>
          {canManage && (
            <button className="btn" onClick={() => setOverrides((c) => [...c, blankEmployeeOverride()])} title={t('Add an employee override row.')}>+ {t('Override')}</button>
          )}
        </div>
        <p className="text-dim" style={{ marginTop: 0 }}>
          {t('Swap an employee prompt template and/or append per-project instructions. Applied to this project\'s pipeline employees at dispatch.')}
        </p>
        {overrides.length === 0 ? (
          <p className="text-dim">{t('No employee overrides. Employees use their built-in prompts.')}</p>
        ) : (
          overrides.map((o, index) => (
            <div key={index} className="card" style={{ padding: '0.75rem', marginBottom: '0.5rem' }}>
              <div className="detail-form-grid">
                <label className="form-field" title={t(OVERRIDE_EMPLOYEE_TIP)}>
                  <span>{t('Employee')}</span>
                  <input title={t(OVERRIDE_EMPLOYEE_TIP)} list="known-employees" type="text" value={o.employeeName} onChange={(e) => updateOverride(index, { employeeName: e.target.value, duty: null })} disabled={!canManage} />
                </label>
                <label className="form-field" title={t(OVERRIDE_DUTY_TIP)}>
                  <span>{t('Duty')}</span>
                  <select title={t(OVERRIDE_DUTY_TIP)} value={o.duty ?? ''} onChange={(e) => updateOverride(index, { duty: (e.target.value || null) as Duty | null })} disabled={!canManage}>
                    <option value="">{t('Every duty')}</option>
                    {DUTIES.filter((duty) => duty === o.duty || (employees.find((p) => p.name === o.employeeName)?.duties ?? DUTIES).includes(duty)).map((duty) => <option key={duty} value={duty}>{dutyName(duty, t)}</option>)}
                  </select>
                </label>
                <label className="form-field" title={t(OVERRIDE_TEMPLATE_TIP)}>
                  <span>{t('Prompt Template Name')}</span>
                  <input title={t(OVERRIDE_TEMPLATE_TIP)} type="text" value={o.promptTemplateName || ''} onChange={(e) => updateOverride(index, { promptTemplateName: e.target.value || null })} placeholder="employee.architect" disabled={!canManage} />
                </label>
                <label className="checkbox-row" title={t(OVERRIDE_ENABLED_TIP)}>
                  <input type="checkbox" title={t(OVERRIDE_ENABLED_TIP)} checked={o.enabled} onChange={(e) => updateOverride(index, { enabled: e.target.checked })} disabled={!canManage} />
                  <span>{t('Enabled')}</span>
                </label>
                {canManage && (
                  <button className="btn btn-danger" onClick={() => setOverrides((c) => c.filter((_, i) => i !== index))} title={t('Remove this override. Nothing changes until you save.')}>{t('Remove')}</button>
                )}
              </div>
              <label style={{ display: 'block', marginTop: '0.5rem' }} title={t(OVERRIDE_INSTRUCTIONS_TIP)}>
                <span>{t('Additional Instructions')}</span>
                <textarea title={t(OVERRIDE_INSTRUCTIONS_TIP)} rows={3} value={o.additionalInstructions || ''} onChange={(e) => updateOverride(index, { additionalInstructions: e.target.value || null })} disabled={!canManage} />
              </label>
            </div>
          ))
        )}
        <datalist id="known-employees">
          {(employees.length > 0 ? employeeNames(employees) : KNOWN_EMPLOYEES).map((p) => <option key={p} value={p} />)}
        </datalist>
      </div>

      <div className="card" style={{ padding: '1rem', marginBottom: '1rem' }}>
        <h3 title={t(SKILLS_TIP)}>{t('Skills')}</h3>
        <p className="text-dim" style={{ marginTop: 0 }}>{t('One skill per line. Attached to this project.')}</p>
        <textarea aria-label={t('Skills')} title={t(SKILLS_TIP)} rows={4} value={skills} onChange={(e) => setSkills(e.target.value)} disabled={!canManage} placeholder={'dotnet\ntdd'} />
      </div>

      {!createMode && (
        <div className="card" style={{ padding: '1rem' }}>
          <div className="view-header" style={{ marginBottom: '0.5rem' }}>
            <h3 title={t('Compare an employee\'s normal prompt with the prompt this profile produces for it, using the saved overrides.')}>{t('Employee Prompt Diff')}</h3>
            <div className="view-actions">
              <input list="known-employees" type="text" aria-label={t('Employee')} title={t('Employee name to preview, for example Software Engineer or Principal Architect.')} value={previewEmployee} onChange={(e) => setPreviewEmployee(e.target.value)} />
              <button className="btn" onClick={loadPreview} disabled={previewLoading} title={t('Show the base and effective prompt for this employee. Uses the saved profile, so save your changes first.')}>
                {previewLoading ? t('Loading...') : t('Preview')}
              </button>
            </div>
          </div>
          <p className="text-dim" style={{ marginTop: 0 }}>
            {t('Save the profile first, then preview the base vs. effective employee prompt for the current overrides.')}
          </p>
          {preview && (
            <>
              <p className="text-dim">
                {preview.isOverridden
                  ? t('Overridden: {{base}} to {{eff}}', { base: preview.baseTemplateName, eff: preview.effectiveTemplateName })
                  : t('No override applied for {{employee}}.', { employee: preview.employeeName })}
              </p>
              <div className="detail-form-grid">
                <div>
                  <strong title={t('The employee\'s prompt without this profile\'s override.')}>{t('Base')}</strong>
                  <pre className="code-block" style={{ whiteSpace: 'pre-wrap', maxHeight: '360px', overflow: 'auto' }}>{preview.basePrompt}</pre>
                </div>
                <div>
                  <strong title={t('The prompt the employee gets on vessels using this profile.')}>{t('Effective')}</strong>
                  <pre className="code-block" style={{ whiteSpace: 'pre-wrap', maxHeight: '360px', overflow: 'auto' }}>{preview.effectivePrompt}</pre>
                </div>
              </div>
            </>
          )}
        </div>
      )}

      <div className="inline-actions" style={{ marginTop: '1rem' }}>
        {canManage && (
          <button className="btn btn-primary" onClick={handleSave} disabled={saving} title={createMode ? t('Create this project profile.') : t('Save changes. Missions dispatched after saving use the new settings.')}>
            {saving ? t('Saving...') : createMode ? t('Create Project Profile') : t('Save Changes')}
          </button>
        )}
        <button className="btn" onClick={() => navigate('/configuration?tab=project-profiles')} title={t('Return to the project profile list. Unsaved changes are discarded.')}>{t('Back')}</button>
      </div>
    </div>
  );
}
