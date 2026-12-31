import Breadcrumbs from '../components/shared/Breadcrumbs';
import type { RunApprovalOptions } from 'armada-ai-client/types/models';
import RunApprovalFields from '../components/shared/RunApprovalFields';
import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { listVessels, listPipelines, listCaptains, createVoyage } from 'armada-ai-client';
import DispatchPreview from '../components/blackbox/DispatchWarnings';
import { dispatchWarningsFrom } from '../lib/dispatchPreview';
import { listAll } from 'armada-ai-client/paging';
import { DutySelect, EmployeeSelect } from '../components/employees/EmployeeSelect';
import { DUTY_EXPLANATION } from '../lib/duties';
import { listWorkingEmployees } from '../lib/employees';
import type { Captain, Employee, Vessel, Pipeline, SelectedPlaybook } from 'armada-ai-client/types/models';
import ErrorModal from '../components/shared/ErrorModal';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import PlaybookSelector from '../components/shared/PlaybookSelector';
import { sortByName } from '../lib/sortByName';
import { findLandingMode, getVoyageLandingModes } from '../lib/vesselForm';
import { buildVoyageCreateRequest, newVoyageMissionRow, parseOwnedPaths, removeVoyageMissionRow, validateVoyageForm, voyageWideAssignments, type VoyageMissionRow } from '../lib/voyageForm';
import CaptainTargetPicker from '../components/targets/CaptainTargetPicker';
import { emptyTargetDraft, targetDraftError, type CaptainTargetDraft } from '../lib/captainTarget';

const EMPLOYEE_HELP = 'Employee for this mission. When every mission names one and no pipeline is chosen, each runs as one step with its employee; a one-step pipeline takes it; a multi-step pipeline picks its own employees and ignores it.';
const MODE_HELP = 'Implementation changes code. Audit and Research are read-only: the captain writes a report, and an empty diff counts as success. Every step of the mission uses this mode.';

export default function VoyageCreate() {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const landingModes = getVoyageLandingModes(t);
  const navigate = useNavigate();
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [pipelines, setPipelines] = useState<Pipeline[]>([]);
  const [selectedPipeline, setSelectedPipeline] = useState('');
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [voyageTarget, setVoyageTarget] = useState<CaptainTargetDraft>(emptyTargetDraft());
  const [targetTried, setTargetTried] = useState(false);
  const [employees, setEmployees] = useState<Employee[]>([]);

  // Form state
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [vesselId, setVesselId] = useState('');
  const [landingMode, setLandingMode] = useState('');
  const [approvalOptions, setApprovalOptions] = useState<RunApprovalOptions | null>(null);
  const [selectedPlaybooks, setSelectedPlaybooks] = useState<SelectedPlaybook[]>([]);

  // Mission rows
  const [missions, setMissions] = useState<VoyageMissionRow[]>([newVoyageMissionRow()]);

  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    listAll(listVessels).then(r => setVessels(sortByName(r.objects))).catch(() => {});
    listAll(listPipelines).then(r => setPipelines(r.objects || [])).catch(() => {});
    listAll(listCaptains).then(r => setCaptains(sortByName(r.objects))).catch(() => {});
    listWorkingEmployees().then(all => setEmployees(sortByName(all))).catch(() => {});
  }, []);

  function addMission() {
    setMissions(m => [...m, newVoyageMissionRow()]);
  }

  function removeMission(index: number) {
    setMissions(m => removeVoyageMissionRow(m, index));
  }

  // A child's row shows which mission it builds on, by number and title.
  const rowLabel = (row: VoyageMissionRow, index: number) => t('Mission {{index}}', { index: index + 1 }) + (row.title.trim() ? ': ' + row.title.trim() : '');

  function updateMissionTarget(index: number, draft: CaptainTargetDraft | undefined) {
    setMissions(m => m.map((row, i) => i === index ? { ...row, targetDraft: draft } : row));
  }

  function updateMission(index: number, field: keyof VoyageMissionRow, value: string | number) {
    setMissions(m => m.map((row, i) => i === index ? { ...row, [field]: value } : row));
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError('');

    const form = { title, description, vesselId, pipeline: selectedPipeline, landingMode, selectedPlaybooks, missions };
    const problem = validateVoyageForm(form) ?? targetDraftError(voyageTarget);
    if (problem) { setTargetTried(true); setError(t(problem)); return; }

    setSubmitting(true);
    try {
      // The voyage-wide choice runs every step of every mission (the Dispatch page's "all steps" assignment).
      const captainAssignments = voyageWideAssignments(voyageTarget);
      const voyage = await createVoyage({ ...buildVoyageCreateRequest(form), ...(approvalOptions ? { approvalOptions } : {}), ...(captainAssignments ? { captainAssignments } : {}) });

      pushToast('success', t('Voyage "{{title}}" created.', { title: title.trim() }));
      navigate(`/voyages/${voyage.id}`, { state: { dispatchWarnings: dispatchWarningsFrom(voyage) } });
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('Failed to create voyage.'));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div>
      {/* Breadcrumb */}
      <Breadcrumbs items={[
        { label: t('Voyages'), to: '/missions?tab=voyages' },
        { label: t('Create Voyage') },
      ]} />

      <h2 style={{ marginBottom: 20 }}>{t('Create Voyage')}</h2>

      <ErrorModal error={error} onClose={() => setError('')} />

      <form onSubmit={handleSubmit}>
        {/* Voyage metadata */}
        <div className="card" style={{ marginBottom: 16, padding: 20 }}>
          <h3 style={{ fontSize: 14, fontWeight: 600, color: 'var(--text-dim)', textTransform: 'uppercase', letterSpacing: 0.5, marginBottom: 16 }}>{t('Voyage Details')}</h3>

          <label style={{ display: 'block', marginBottom: 14 }}>
            <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Name for the voyage, shown in lists and on the dashboard. Required. Example: Q3 auth cleanup.')}>{t('Title')}</span>
            <input value={title} onChange={e => setTitle(e.target.value)} required title={t('Name for the voyage, shown in lists and on the dashboard. Required. Example: Q3 auth cleanup.')}
              placeholder={t('Name for this batch of missions')} style={{ marginTop: 4 }} />
          </label>

          <label style={{ display: 'block', marginBottom: 14 }}>
            <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Optional notes about the voyage as a whole. Captains do not see this; each mission\'s own description is its instructions.')}>{t('Description')}</span>
            <textarea value={description} onChange={e => setDescription(e.target.value)} rows={3} title={t('Optional notes about the voyage as a whole. Captains do not see this; each mission\'s own description is its instructions.')}
              placeholder={t('Optional description for the voyage...')} style={{ marginTop: 4 }} />
          </label>

          <label style={{ display: 'block', marginBottom: 14 }}>
            <span style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
              <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Repository every mission in this voyage works in. Each mission gets its own branch and worktree there. Required.')}>{t('Vessel')}</span>
              <Link to="/vessels" className="form-label-link" title={t('Open Vessels to add, import or configure the repositories offered here.')}>{t('Manage vessels')}</Link>
            </span>
            <select value={vesselId} onChange={e => setVesselId(e.target.value)} required title={t('Repository every mission in this voyage works in. Each mission gets its own branch and worktree there. Required.')} style={{ marginTop: 4 }}>
              <option value="">{t('Select a vessel...')}</option>
              {vessels.map(v => <option key={v.id} value={v.id}>{v.name} ({v.id})</option>)}
            </select>
          </label>

          <label style={{ display: 'block', marginBottom: 14 }}>
            <span style={{ display: 'flex', justifyContent: 'space-between', gap: 8 }}>
              <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Sequence of employee stages each mission runs through, such as Principal Architect then Software Engineer then Code Reviewer. Inherit uses the vessel\'s pipeline, then the fleet\'s, then Software Engineer only.')}>{t('Pipeline')}</span>
              <Link to="/configuration?tab=pipelines" className="form-label-link" title={t('Open Pipelines to create or edit the stage sequences offered here.')}>{t('Manage pipelines')}</Link>
            </span>
            <select value={selectedPipeline} onChange={e => setSelectedPipeline(e.target.value)} title={t('Sequence of employee stages each mission runs through, such as Principal Architect then Software Engineer then Code Reviewer. Inherit uses the vessel\'s pipeline, then the fleet\'s, then Software Engineer only.')} style={{ marginTop: 4 }}>
              <option value="">{t('Inherit (vessel, then fleet, then WorkerOnly)')}</option>
              {pipelines.map(p => (
                <option key={p.id} value={p.name}>
                  {p.name} ({p.stages.map(s => s.employeeName).join(' -> ')})
                </option>
              ))}
            </select>
          </label>

          <div style={{ marginBottom: 14 }}>
            <span style={{ display: 'flex', justifyContent: 'space-between', gap: 8, marginBottom: 6 }}>
              <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Who runs every step of every mission in this voyage. It overrides the employees\' captain priorities. Automatic leaves the choice to normal routing by employee and tier.')}>{t('Who runs it')}</span>
              <Link to="/captains" className="form-label-link" title={t('Open Captains to add captains or change their runtime, model and limits.')}>{t('Manage captains')}</Link>
            </span>
            <CaptainTargetPicker idPrefix="voyage" value={voyageTarget} onChange={setVoyageTarget} captains={captains} vesselId={vesselId || undefined} disabled={submitting} showValidation={targetTried} />
          </div>

          <label style={{ display: 'block', marginBottom: 14 }}>
            <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-dim)' }} title={t('How finished missions in this voyage land. Default uses the vessel\'s landing mode, or the server default when the vessel has none.')}>{t('Landing Mode')}</span>
            <select value={landingMode} onChange={e => setLandingMode(e.target.value)} title={t('How finished missions in this voyage land. Default uses the vessel\'s landing mode, or the server default when the vessel has none.')} style={{ marginTop: 4 }}>
              {landingModes.map(m => <option key={m.value || 'default'} value={m.value}>{m.label}</option>)}
            </select>
            <small className="text-dim">{findLandingMode(landingModes, landingMode).description}</small>
          </label>
        </div>

        <RunApprovalFields value={approvalOptions} onChange={setApprovalOptions} disabled={submitting} />
        <PlaybookSelector value={selectedPlaybooks} onChange={setSelectedPlaybooks} disabled={submitting} />

        {/* Mission rows */}
        <div style={{ marginBottom: 16 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
            <h3 style={{ fontSize: 14, fontWeight: 600, color: 'var(--text-dim)', textTransform: 'uppercase', letterSpacing: 0.5 }}>
              {t('Missions')} ({missions.length})
            </h3>
            <button type="button" className="btn-sm" onClick={addMission} title={t('Add another mission to this voyage. Each mission runs on its own branch and can be picked up by a different captain.')}>+ {t('Add Mission')}</button>
          </div>

          {missions.map((m, i) => (
            <div key={i} className="card" style={{ marginBottom: 10, padding: 16 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                <strong style={{ fontSize: 13 }}>{t('Mission {{index}}', { index: i + 1 })}</strong>
                {missions.length > 1 && (
                  <button type="button" className="btn-sm btn-danger" onClick={() => removeMission(i)} style={{ fontSize: 11 }} title={t('Remove this mission from the voyage before it is created.')}>{t('Remove')}</button>
                )}
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: '1fr auto', gap: 12, marginBottom: 8 }}>
                <label style={{ display: 'block' }}>
                  <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Short name for this mission, shown in lists. Required. Example: Add retry to the webhook sender.')}>{t('Title')}</span>
                  <input value={m.title} onChange={e => updateMission(i, 'title', e.target.value)} title={t('Short name for this mission, shown in lists. Required. Example: Add retry to the webhook sender.')}
                    required placeholder={t('What needs to be done?')} style={{ marginTop: 2, fontSize: 13 }} />
                </label>
                <label style={{ display: 'block', width: 80 }}>
                  <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Dispatch order from 0 to 1000. Lower numbers are assigned to a captain first; the default is 100.')}>{t('Priority')}</span>
                  <input type="number" value={m.priority} onChange={e => updateMission(i, 'priority', Number(e.target.value))} title={t('Dispatch order from 0 to 1000. Lower numbers are assigned to a captain first; the default is 100.')}
                    min={0} max={1000} style={{ marginTop: 2, fontSize: 13 }} />
                </label>
              </div>

              <label style={{ display: 'block' }}>
                <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-dim)' }} title={t('Instructions the captain works from: what to change, where, and how to know it is done. Markdown is fine.')}>{t('Description')}</span>
                <textarea value={m.description} onChange={e => updateMission(i, 'description', e.target.value)} title={t('Instructions the captain works from: what to change, where, and how to know it is done. Markdown is fine.')}
                  rows={2} placeholder={t('Detailed instructions for the AI captain...')} style={{ marginTop: 2, fontSize: 13 }} />
              </label>
              <div className="voyage-mission-hierarchy">
                {i > 0 && (
                  <label>
                    <span title={t('Pick an earlier mission when this one needs its code. It starts after that mission finishes and works from its result. Leave blank to run in parallel.')}>{t('Builds on')}</span>
                    <select value={m.parentKey || ''} onChange={e => { updateMission(i, 'parentKey', e.target.value); if (!e.target.value) updateMission(i, 'branchStrategy', ''); }}
                      title={t('Pick an earlier mission when this one needs its code. It starts after that mission finishes and works from its result. Leave blank to run in parallel.')}>
                      <option value="">{t('Nothing (runs in parallel)')}</option>
                      {missions.slice(0, i).map((row, j) => <option key={row.key || j} value={row.key}>{rowLabel(row, j)}</option>)}
                    </select>
                  </label>
                )}
                {m.parentKey && (
                  <label>
                    <span title={t('Whether this mission continues its parent\'s branch or starts a new branch from it. Default: the first child continues, later ones fork.')}>{t('Branch')}</span>
                    <select value={m.branchStrategy || ''} onChange={e => updateMission(i, 'branchStrategy', e.target.value)}
                      title={t('Whether this mission continues its parent\'s branch or starts a new branch from it. Default: the first child continues, later ones fork.')}>
                      <option value="">{t('Default (first child continues, later ones fork)')}</option>
                      <option value="ContinueParent">{t('Continue the parent\'s branch')}</option>
                      <option value="ForkFromParent">{t('Fork from the parent\'s branch')}</option>
                    </select>
                  </label>
                )}
                <label>
                  <span title={t(EMPLOYEE_HELP)}>{t('Employee')}</span>
                  <EmployeeSelect employees={employees} value={m.employee || ''} emptyLabel={t('From the pipeline')} title={t(EMPLOYEE_HELP)}
                    onChange={name => setMissions(rows => rows.map((row, at) => at === i ? { ...row, employee: name, duty: null } : row))} />
                </label>
                {m.employee && (
                  <label>
                    <span title={t(DUTY_EXPLANATION)}>{t('Duty')}</span>
                    <DutySelect employee={employees.find(p => p.name === m.employee)} value={m.duty ?? null}
                      onChange={duty => setMissions(rows => rows.map((row, at) => at === i ? { ...row, duty } : row))} />
                  </label>
                )}
                <label>
                  <span title={t(MODE_HELP)}>{t('Mode')}</span>
                  <select value={m.mode || ''} onChange={e => updateMission(i, 'mode', e.target.value)} title={t(MODE_HELP)}>
                    <option value="">{t('Implementation (changes code)')}</option>
                    <option value="Audit">{t('Audit (read-only report)')}</option>
                    <option value="Research">{t('Research (read-only report)')}</option>
                  </select>
                </label>
                <label className="voyage-mission-owned">
                  <span title={t('Files or directories this mission may change, comma-separated (a trailing / means a directory). Missions that run at the same time should not share files.')}>{t('Owned paths (optional)')}</span>
                  <input value={m.ownedPaths || ''} onChange={e => updateMission(i, 'ownedPaths', e.target.value)} placeholder={t('src/Billing/, docs/billing.md')}
                    title={t('Files or directories this mission may change, comma-separated (a trailing / means a directory). Missions that run at the same time should not share files.')} />
                </label>
              </div>
              <div className="voyage-mission-target">
                {m.targetDraft ? (
                  <>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: 4 }}>
                      <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-dim)' }}>{t('Who runs this mission')}</span>
                      <button type="button" className="btn-sm" onClick={() => updateMissionTarget(i, undefined)} title={t('Remove this mission\'s own choice so it follows the voyage choice above.')}>{t('Use the voyage choice')}</button>
                    </div>
                    <CaptainTargetPicker idPrefix={`voyage-mission-${i}`} compact value={m.targetDraft} onChange={(draft) => updateMissionTarget(i, draft)}
                      captains={captains} employee={m.employee || undefined} vesselId={vesselId || undefined} disabled={submitting} showValidation={targetTried} />
                  </>
                ) : (
                  <button type="button" className="btn-sm" onClick={() => updateMissionTarget(i, emptyTargetDraft('captain'))} title={t('Choose who runs the first step of this mission instead of the voyage choice above.')}>{t('Choose who runs this mission')}</button>
                )}
              </div>
              <DispatchPreview compact vesselId={vesselId} title={m.title} description={m.description} routing={{ mode: m.mode || null, ownedPaths: parseOwnedPaths(m.ownedPaths), employee: m.employee || null, duty: m.employee ? m.duty : null, pipeline: selectedPipeline || null }} enabled={!submitting} />
            </div>
          ))}

          {missions.length === 0 && (
            <p className="text-muted" style={{ padding: 20, textAlign: 'center' }}>
              {t('No missions added. Click "+ Add Mission" to add one.')}
            </p>
          )}
        </div>

        {/* Submit */}
        <div style={{ display: 'flex', gap: 10, justifyContent: 'flex-end' }}>
          <button type="button" onClick={() => navigate('/missions?tab=voyages')} className="btn" title={t('Leave without creating the voyage. Anything you entered is discarded.')}>
            {t('Cancel')}
          </button>
          <button type="submit" className="btn-primary" disabled={submitting} title={t('Create the voyage and its missions. The missions are dispatched to idle captains on the chosen vessel right away.')}>
            {submitting ? t('Creating...') : t('Create Voyage')}
          </button>
        </div>
      </form>
    </div>
  );
}
