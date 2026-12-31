import type { RunApprovalOptions } from 'armada-ai-client/types/models';
import RunApprovalFields, { runApprovalsValid } from '../components/shared/RunApprovalFields';
import { useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { Link } from 'react-router-dom';
import { listVessels, listPipelines, listCaptains, createVoyage, getVesselReadiness } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import { listWorkingEmployees } from '../lib/employees';
import type { Vessel, Pipeline, SelectedPlaybook, VesselReadinessResult, Captain, Employee, MissionMode, PlanFitReport, WorkspaceKind } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import PlaybookSelector from '../components/shared/PlaybookSelector';
import ReadinessPanel from '../components/shared/ReadinessPanel';
import DispatchPreview from '../components/blackbox/DispatchWarnings';
import { dispatchWarningCount, dispatchWarningsFrom } from '../lib/dispatchPreview';
import PageHeader from '../components/shared/PageHeader';
import CaptainPicker from '../components/shared/CaptainPicker';
import FallbackTierSelect from '../components/shared/FallbackTierSelect';
import CaptainTargetPicker from '../components/targets/CaptainTargetPicker';
import { buildCaptainTarget, emptyTargetDraft, targetDraftError, type CaptainTargetDraft } from '../lib/captainTarget';
import { refusedPlanReport } from '../lib/planReview';
import WorkspaceKindChoice from '../components/dispatch/WorkspaceKindChoice';
import FreeDispatchForm from '../components/dispatch/FreeDispatchForm';
import PlanSlices from '../components/plans/PlanSlices';
import { sortByName } from '../lib/sortByName';
import {
  buildDispatchVoyageRequest,
  dispatchPrefillNotice,
  effectiveStepEmployees,
  hasDispatchPrefill,
  parseDispatchPriority,
  pipelineStepEmployees,
  seedStepAssignments,
  type DispatchPrefillState,
  type StepAssignment,
} from '../lib/dispatchRequest';

// Same text as the VoyageCreate mode field, so the translation is shared.
const DISPATCH_MODE_HELP = 'Implementation changes code. Audit and Research are read-only: the captain writes a report, and an empty diff counts as success. Every step of the mission uses this mode.';

export default function Dispatch() {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const navigate = useNavigate();
  const location = useLocation();

  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [listsLoading, setListsLoading] = useState(true);
  const [pipelines, setPipelines] = useState<Pipeline[]>([]);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [selectedPipeline, setSelectedPipeline] = useState('');
  const [stepAssignments, setStepAssignments] = useState<Record<string, StepAssignment>>({});
  const [voyageTitle, setVoyageTitle] = useState('');
  const [targetDraft, setTargetDraft] = useState<CaptainTargetDraft>(emptyTargetDraft());
  const [targetTried, setTargetTried] = useState(false);

  const [kind, setKind] = useState<WorkspaceKind>('Dock');
  const [composed, setComposed] = useState<DispatchPrefillState['composedPipeline']>(undefined);
  const [refused, setRefused] = useState<PlanFitReport | null>(null);
  const [vesselId, setVesselId] = useState('');
  const [objectiveId, setObjectiveId] = useState('');
  const [prompt, setPrompt] = useState('');
  const [priority, setPriority] = useState(100);
  const [mode, setMode] = useState<MissionMode>('Implementation');
  const [approvalOptions, setApprovalOptions] = useState<RunApprovalOptions | null>(null);
  const [selectedPlaybooks, setSelectedPlaybooks] = useState<SelectedPlaybook[]>([]);
  const [dispatching, setDispatching] = useState(false);
  const [result, setResult] = useState<{ ok: boolean; message: string } | null>(null);
  const [readiness, setReadiness] = useState<VesselReadinessResult | null>(null);
  const [loadingReadiness, setLoadingReadiness] = useState(false);
  const prefillAppliedRef = useRef(false);

  useEffect(() => {
    Promise.all([
      listAll(listVessels).catch(() => null),
      listAll(listPipelines).catch(() => null),
      listAll(listCaptains).catch(() => null),
      listWorkingEmployees().catch(() => null),
    ]).then(([vRes, pRes, cRes, prRes]) => {
      if (vRes) setVessels(sortByName(vRes.objects));
      if (pRes) setPipelines(pRes.objects);
      if (cRes) setCaptains(cRes.objects);
      if (prRes) setEmployees(prRes);
    }).finally(() => setListsLoading(false));
  }, []);

  // The distinct employees (steps) of the selected pipeline, in stage order, de-duplicated.
  const usesComposed = !!composed && selectedPipeline === composed.name;
  const selectedPipelineObj = usesComposed ? composed : pipelines.find((p) => p.name === selectedPipeline) ?? null;
  const stepEmployees: string[] = pipelineStepEmployees(selectedPipelineObj);

  // With a specific pipeline, offer a captain per step. With "Inherit" (no explicit pipeline) the resolved
  // stages are not known at dispatch time, so offer a single wildcard ("*") picker that applies to every
  // step -- letting an operator pin a captain (e.g. an API-endpoint captain) regardless of pipeline.
  const effectiveEmployees: string[] = effectiveStepEmployees(stepEmployees);

  // Seed each step's preferred captain from that employee's default whenever the pipeline (or employees) change.
  useEffect(() => {
    setStepAssignments((current) => seedStepAssignments(current, effectiveEmployees, employees));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedPipeline, employees]);

  useEffect(() => {
    if (prefillAppliedRef.current) return;

    const prefill = location.state as DispatchPrefillState | null;
    if (!prefill || !hasDispatchPrefill(prefill)) return;

    if (prefill.vesselId) setVesselId(prefill.vesselId);
    if (prefill.pipelineName) setSelectedPipeline(prefill.pipelineName);
    if (prefill.composedPipeline) { setComposed(prefill.composedPipeline); setSelectedPipeline(prefill.composedPipeline.name); }
    if (prefill.prompt) setPrompt(prefill.prompt);
    if (prefill.selectedPlaybooks?.length) setSelectedPlaybooks(prefill.selectedPlaybooks);
    if (prefill.voyageTitle) setVoyageTitle(prefill.voyageTitle);
    if (prefill.objectiveId) setObjectiveId(prefill.objectiveId);

    prefillAppliedRef.current = true;
  }, [location.state]);

  useEffect(() => {
    if (!vesselId) {
      setReadiness(null);
      setLoadingReadiness(false);
      return;
    }

    let cancelled = false;
    setLoadingReadiness(true);
    getVesselReadiness(vesselId)
      .then((value) => {
        if (!cancelled) setReadiness(value);
      })
      .catch(() => {
        if (!cancelled) setReadiness(null);
      })
      .finally(() => {
        if (!cancelled) setLoadingReadiness(false);
      });

    return () => {
      cancelled = true;
    };
  }, [vesselId]);

  const handleDispatch = async () => {
    if (!prompt.trim()) return;
    if (!runApprovalsValid(approvalOptions)) {
      setResult({ ok: false, message: t('Approval timeout must be a whole number between 10 and 3600 seconds.') });
      return;
    }
    if (!vesselId) {
      setResult({ ok: false, message: t('Please select a vessel.') });
      return;
    }
    const targetError = targetDraftError(targetDraft);
    if (targetError) {
      setTargetTried(true);
      setResult({ ok: false, message: t(targetError) });
      return;
    }

    const isMultiStage = selectedPipelineObj != null && selectedPipelineObj.stages.length > 1;

    setDispatching(true);
    setResult(null);
    setRefused(null);
    try {
      const request = buildDispatchVoyageRequest({
        vesselId,
        prompt,
        priority,
        voyageTitle,
        objectiveId,
        pipeline: selectedPipeline,
        pipelineId: usesComposed ? composed?.id : undefined,
        selectedPlaybooks,
        stepAssignments,
        multiTaskTitle: t('Multi-task voyage'),
        mode,
        captainTarget: buildCaptainTarget(targetDraft),
      });
      const missions = request.missions;
      const voyage = await createVoyage({ ...request, ...(approvalOptions ? { approvalOptions } : {}) });
      const missionCount = isMultiStage
        ? t('{{count}} pipeline stages', { count: selectedPipelineObj!.stages.length })
        : t('{{count}} mission(s)', { count: missions.length });
      const warnings = dispatchWarningsFrom(voyage);
      const successMessage = warnings
        ? t('Dispatched voyage with {{missionCount}}, with {{count}} warning(s)', { missionCount, count: dispatchWarningCount(warnings) })
        : t('Dispatched voyage with {{missionCount}}', { missionCount });
      setResult({ ok: true, message: successMessage });
      pushToast('success', successMessage);
      setVoyageTitle('');
      setPrompt('');
      setTimeout(() => {
        navigate(`/voyages/${voyage.id}`, { state: { dispatchWarnings: warnings } });
      }, 1500);
    } catch (e: unknown) {
      setRefused(refusedPlanReport(e));
      const msg = e instanceof Error ? e.message : t('Unknown error');
      setResult({ ok: false, message: t('Failed: {{message}}', { message: msg }) });
    } finally {
      setDispatching(false);
    }
  };

  return (
    <div>
      <PageHeader
        title={t('Dispatch')}
        subtitle={kind === 'Dock' ? t('Describe the work you want Armada to dispatch through the selected vessel and pipeline.') : t('Describe the work. It needs no vessel, and nothing has to land.')}
      />

      <div className="card" style={{ marginBottom: '1rem' }}>
        <div className="dispatch-form">
          {dispatchPrefillNotice(location.state as DispatchPrefillState | null) && (
            <div className="alert" style={{ marginBottom: '1rem' }}>
              {t(dispatchPrefillNotice(location.state as DispatchPrefillState | null) ?? '')}
              {objectiveId && (
                <button type="button" className="btn btn-sm" style={{ marginInlineStart: '0.75rem' }} onClick={() => navigate(`/backlog/${objectiveId}`)} title={t('Open the backlog item this dispatch was started from. The voyage you create is linked to it.')}>
                  {t('Open Backlog Item')}
                </button>
              )}
            </div>
          )}

          <WorkspaceKindChoice value={kind} onChange={(next) => { setKind(next); setResult(null); setRefused(null); }} disabled={dispatching} />

          {kind !== 'Dock' ? <FreeDispatchForm key={kind} kind={kind} employees={employees} captains={captains} prompt={prompt} onPrompt={setPrompt} title={voyageTitle} onTitle={setVoyageTitle} /> : (
          <>
          {vesselId && (
            <ReadinessPanel
              title={t('Vessel Readiness')}
              readiness={readiness}
              loading={loadingReadiness}
              emptyMessage={t('Select a vessel to inspect readiness.')}
              compact
            />
          )}

          {/* Row 1: Vessel + Pipeline + Priority + Optional Voyage Title */}
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '0 1.5rem' }}>
            <div className="form-group">
              <div className="form-label-row">
                <label title={t('Repository the work runs in. The request becomes a voyage on this vessel, and its missions get their own branches there. Required.')}>{t('Vessel')}</label>
                <Link to="/vessels" className="form-label-link" title={t('Open Vessels to add, import or configure the repositories offered here.')}>{t('Manage vessels')}</Link>
              </div>
              <select aria-label={t('Vessel')}
                title={t('Repository the work runs in. The request becomes a voyage on this vessel, and its missions get their own branches there. Required.')}
                value={vesselId}
                onChange={(e) => setVesselId(e.target.value)}
                required
              >
                <option value="">{listsLoading ? t('Loading...') : t('Select a vessel...')}</option>
                {vessels.map((v) => (
                  <option key={v.id} value={v.id}>
                    {v.name}
                  </option>
                ))}
              </select>
            </div>
            <div className="form-group">
              <div className="form-label-row">
                <label title={t('Sequence of employee stages the work runs through, such as Principal Architect then Software Engineer then Code Reviewer. Inherit uses the vessel\'s pipeline, then the fleet\'s, then Software Engineer only.')}>{t('Pipeline')}</label>
                <Link to="/configuration?tab=pipelines" className="form-label-link" title={t('Open Pipelines to create or edit the stage sequences offered here.')}>{t('Manage pipelines')}</Link>
              </div>
              <select aria-label={t('Pipeline')}
                title={t('Sequence of employee stages the work runs through, such as Principal Architect then Software Engineer then Code Reviewer. Inherit uses the vessel\'s pipeline, then the fleet\'s, then Software Engineer only.')}
                value={selectedPipeline}
                onChange={(e) => setSelectedPipeline(e.target.value)}
              >
                <option value="">{t('Inherit (vessel, then fleet, then WorkerOnly)')}</option>
                {composed && <option value={composed.name}>{t('The one you just put together')} ({composed.stages.map((s) => s.employeeName).join(' -> ')})</option>}
                {pipelines.map((p) => (
                  <option key={p.id} value={p.name}>
                    {p.name} ({p.stages.map((s) => s.employeeName).join(' -> ')})
                  </option>
                ))}
              </select>
            </div>
            <div className="form-group">
              <label title={t('Dispatch order from 0 to 1000. Lower numbers are assigned to a captain first; the default is 100.')}>{t('Priority')}</label>
              <input aria-label={t('Priority')}
                type="number"
                value={priority}
                onChange={(e) => setPriority(parseDispatchPriority(e.target.value))}
                min={0}
                max={1000}
                title={t('Dispatch order from 0 to 1000. Lower numbers are assigned to a captain first; the default is 100.')}
              />
            </div>
            <div className="form-group">
              <label title={t(DISPATCH_MODE_HELP)}>{t('Mode')}</label>
              <select aria-label={t('Mode')} title={t(DISPATCH_MODE_HELP)} value={mode} onChange={(e) => setMode(e.target.value as MissionMode)}>
                <option value="Implementation">{t('Implementation')}</option>
                <option value="Audit">{t('Audit (read-only)')}</option>
                <option value="Research">{t('Research (read-only)')}</option>
              </select>
            </div>
            <div className="form-group">
              <label title={t('Name for the voyage this creates. Leave blank to use the first 80 characters of the description.')}>{t('Voyage Title')}</label>
              <input aria-label={t('Voyage Title')}
                title={t('Name for the voyage this creates. Leave blank to use the first 80 characters of the description.')}
                value={voyageTitle}
                onChange={(e) => setVoyageTitle(e.target.value)}
                placeholder={t('Optional override for the voyage title')}
              />
            </div>
          </div>

          {/* Prompt */}
          <div className="form-group">
            <label title={t('What you want done, in plain language. This becomes the mission\'s instructions, so include where to look and how to tell it is finished. Required.')}>{t('Description')}</label>
            <textarea aria-label={t('Description')}
              title={t('What you want done, in plain language. This becomes the mission\'s instructions, so include where to look and how to tell it is finished. Required.')}
              value={prompt}
              onChange={(e) => setPrompt(e.target.value)}
              rows={12}
              placeholder={t(`Describe what you need done.

Armada will dispatch this request as a voyage on the selected vessel.`)}
            />
          </div>
          <DispatchPreview vesselId={vesselId} title={prompt.trim().substring(0, 80)} description={prompt} routing={{ mode, pipeline: selectedPipeline || null }} enabled={!dispatching} />

          <RunApprovalFields value={approvalOptions} onChange={setApprovalOptions} />
          <PlaybookSelector value={selectedPlaybooks} onChange={setSelectedPlaybooks} disabled={dispatching} />

          <div className="form-group dispatch-target-section">
            <div className="form-label-row">
              <label title={t('Choose who runs this work: a captain, any captain on a login, any captain of a runtime, or the one whose login has the most allowance left. Automatic keeps the usual routing.')}>{t('Who runs it')}</label>
              <Link to="/captains?tab=logins" className="form-label-link" title={t('Open the Logins tab to see every account captains run as and how much allowance each has left.')}>{t('Manage logins')}</Link>
            </div>
            <CaptainTargetPicker
              idPrefix="dispatch"
              value={targetDraft}
              onChange={setTargetDraft}
              captains={captains}
              employee={stepEmployees[0]}
              vesselId={vesselId || undefined}
              disabled={dispatching}
              showValidation={targetTried}
            />
            {targetDraft.mode !== 'auto' && (
              <p className="text-dim" style={{ fontSize: '0.8rem', margin: '0.4rem 0 0' }}>
                {t('This choice runs the first step. Later steps use their captain below, their stage target or the usual routing.')}
              </p>
            )}
          </div>

          {effectiveEmployees.length > 0 && (
            <div className="form-group">
              <div className="form-label-row">
                <label title={t('Optional: pick which captain should run each pipeline step. Blank leaves the choice to normal routing by employee and tier.')}>{t('Captain Assignments')}</label>
                <span style={{ display: 'inline-flex', gap: '0.75rem' }}>
                  <Link to="/captains" className="form-label-link" title={t('Open Captains to add captains or change their runtime, model and limits.')}>{t('Manage captains')}</Link>
                  <Link to="/organization?tab=employees" className="form-label-link" title={t('Open Employees to change the default captain and fallback tier each employee uses.')}>{t('Manage employee defaults')}</Link>
                </span>
              </div>
              <p className="text-dim" style={{ fontSize: '0.8rem', margin: '0 0 0.5rem' }}>
                {stepEmployees.length > 0
                  ? t('A captain chosen for a step overrides the employee\'s captain priorities. When it is busy, the step falls back to another idle captain at or above the fallback tier (Auto: the chosen captain\'s own tier).')
                  : t('No specific pipeline selected. A captain chosen here runs every step and overrides the employee\'s captain priorities; when it is busy, another idle captain at or above the fallback tier (Auto: its own tier) is used. Leave on Auto for normal routing.')}
              </p>
              <div className="card" style={{ padding: '0.5rem 0.85rem' }}>
                <div className="captain-assignment-row" style={{ fontSize: '0.72rem', fontWeight: 700, textTransform: 'uppercase', letterSpacing: '0.04em', color: 'var(--text-dim)' }}>
                  <span title={t('Pipeline step, named by the employee that runs it.')}>{t('Step')}</span>
                  <span title={t('Captain to use for this step; choosing one overrides the employee\'s captain priorities. Auto uses normal routing.')}>{t('Preferred Captain')}</span>
                  <span title={t('When the chosen captain is busy, the step uses another idle captain at this tier or higher. Auto means the chosen captain\'s own tier.')}>{t('Fallback Tier')}</span>
                </div>
                {effectiveEmployees.map((employee) => {
                  const assignment = stepAssignments[employee] ?? { captainId: null, fallbackTier: null };
                  return (
                    <div className="captain-assignment-row" key={employee}>
                      <span>{employee === '*' ? t('All steps') : employee}</span>
                      <div>
                        <CaptainPicker
                          captains={captains}
                          value={assignment.captainId}
                          onChange={(captainId) => setStepAssignments((cur) => ({ ...cur, [employee]: { ...assignment, captainId, strictCaptain: captainId ? assignment.strictCaptain : false } }))}
                          disabled={dispatching}
                          ariaLabel={t('Preferred captain for {{employee}}', { employee })}
                          title={t('Captain to use for this step; choosing one overrides the employee\'s captain priorities. Auto uses normal routing.')}
                        />
                        {assignment.captainId ? <label title={t('Wait when busy; do not substitute another captain or move to a stronger one.')} style={{ display: 'flex', alignItems: 'center', gap: 6, marginTop: 6, fontSize: 12 }}>
                          <input type="checkbox" checked={!!assignment.strictCaptain} disabled={dispatching}
                            onChange={(event) => setStepAssignments((cur) => ({ ...cur, [employee]: { ...assignment, strictCaptain: event.target.checked } }))} />
                          {t('Wait for selected captain')}
                        </label> : null}
                      </div>
                      <FallbackTierSelect
                        value={assignment.fallbackTier}
                        onChange={(fallbackTier) => setStepAssignments((cur) => ({ ...cur, [employee]: { ...assignment, fallbackTier } }))}
                        disabled={dispatching || !!assignment.strictCaptain}
                        ariaLabel={t('Fallback tier for {{employee}}', { employee })}
                        title={t('When the chosen captain is busy, the step uses another idle captain at this tier or higher. Auto means the chosen captain\'s own tier.')}
                      />
                    </div>
                  );
                })}
              </div>
            </div>
          )}

          <div className="form-actions">
            <button
              type="button"
              className="btn-primary"
              disabled={dispatching || !vesselId || !prompt.trim()}
              onClick={handleDispatch}
              title={!vesselId || !prompt.trim() ? t('Choose a vessel and write a description first.') : t('Create a voyage from this request and queue its missions for idle captains on the selected vessel.')}
            >
              {dispatching ? t('Dispatching...') : t('Dispatch')}
            </button>
          </div>

          {result && (
            <div className={`alert ${result.ok ? 'alert-success' : 'alert-error'}`}>
              {result.message}
            </div>
          )}
          {refused && <PlanSlices report={refused} captainName={(captainId) => captains.find((captain) => captain.id === captainId)?.name} />}
          </>
          )}
        </div>
      </div>
    </div>
  );
}
