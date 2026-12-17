import { useCallback, useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  createCaptain,
  createFleet,
  createVessel,
  dispatchMission,
  getVesselReadiness,
  getMission,
  listCaptains,
  listEnvironments,
  listFleets,
  listVessels,
  listWorkflowProfiles,
} from '@armada/client';
import { listAll } from '@armada/client/paging';
import MuxRuntimeFields from './captains/MuxRuntimeFields';
import CaptainLoginField from './logins/CaptainLoginField';
import { useRuntimeLoginOptions } from '../lib/useRuntimeLoginOptions';
import { captainModelPlaceholder, captainModelTooltip } from '../lib/captainForm';
import { buildMuxRuntimeOptionsJson, EMPTY_MUX_CAPTAIN_FORM, isMuxRuntime, type MuxCaptainFormFields } from '../lib/mux';
import { SETUP_LANDING_MODES, setupLandingModeHint, setupLandingWorkingDirectoryError } from '../lib/setupLanding';
import { idShort, isMultiSlotRuntime, MAX_SETUP_PARALLELISM, planSetupCaptains, normalizeMissionResponse, relevantWorkflowProfiles, SETTLED_MISSION_STATUSES, SETUP_STEPS, SETUP_TOOLTIPS, upsertById } from '../lib/setupWizard';
import type { Captain, DeploymentEnvironment, Fleet, Mission, Vessel, VesselReadinessResult, WorkflowProfile } from '@armada/client/types/models';
import { useLocale } from '../context/LocaleContext';
import MissionFailureDetails, { FAILED_MISSION_STATUSES } from './shared/MissionFailureDetails';
import CopyButton from './shared/CopyButton';
import LoadingValue from './shared/LoadingValue';
import { PLANNING_PATH } from '../lib/navTargets';

const STORAGE_KEY = 'armada_setup_completed';

export function isSetupComplete(): boolean {
  try {
    return localStorage.getItem(STORAGE_KEY) === 'true';
  } catch {
    return false;
  }
}

export function markSetupComplete(): void {
  try {
    localStorage.setItem(STORAGE_KEY, 'true');
  } catch {
    // storage unavailable
  }
}

/**
 * Clear the "setup complete" flag. Used when the deployment is found to be empty (e.g. after a
 * factory-reset), so a browser that finished setup against a previous deployment does not permanently
 * suppress the wizard on the fresh one.
 */
export function clearSetupComplete(): void {
  try {
    localStorage.removeItem(STORAGE_KEY);
  } catch {
    // storage unavailable
  }
}

export interface SetupWizardProps {
  onClose: () => void;
  onHighlightChange?: (paths: string[]) => void;
}

type ResourceMode = 'existing' | 'new';
type ResultKind = 'success' | 'error' | 'info';

interface StepResult {
  kind: ResultKind;
  message: string;
}

interface FleetForm {
  name: string;
  description: string;
}

interface VesselForm {
  name: string;
  repoUrl: string;
  defaultBranch: string;
  workingDirectory: string;
  projectContext: string;
  styleGuide: string;
  landingMode: string;
  enableModelContext: boolean;
  maxParallelVoyages: number;
  maxParallelMissionsPerVoyage: number;
}

interface CaptainForm extends MuxCaptainFormFields {
  name: string;
  runtime: string;
  /** How many missions should run at once: CLI runtimes get that many captains, endpoint runtimes that many slots. */
  parallelism: number;
  model: string;
  tier: string;
  systemInstructions: string;
  /** Runtime login every created captain runs as (1.6.0); empty is the host default login. */
  loginId: string;
}

interface DispatchForm {
  title: string;
  description: string;
  priority: number;
}

const steps = SETUP_STEPS;
const tooltips = SETUP_TOOLTIPS;

function normalizeError(error: unknown): string {
  return error instanceof Error ? error.message : 'Request failed.';
}

function WizardExplanation({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="wizard-explanation">
      <h3>{title}</h3>
      <div className="wizard-explanation-body">{children}</div>
    </div>
  );
}

function ResultPanel({ result }: { result: StepResult | null }) {
  if (!result) return null;
  return <div className={`wizard-result wizard-result-${result.kind}`}>{result.message}</div>;
}

function SummaryItem({ label, value, hint }: { label: string; value: ReactNode; hint?: string }) {
  return (
    <div className="wizard-summary-item" title={hint}>
      <span>{label}</span>
      <strong>{value}</strong>
    </div>
  );
}

export default function SetupWizard({ onClose, onHighlightChange }: SetupWizardProps) {
  const navigate = useNavigate();
  const { t } = useLocale();
  const [current, setCurrent] = useState(0);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<StepResult | null>(null);

  const [fleets, setFleets] = useState<Fleet[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [captains, setCaptains] = useState<Captain[]>([]);

  const [fleetMode, setFleetMode] = useState<ResourceMode>('new');
  const [vesselMode, setVesselMode] = useState<ResourceMode>('new');
  const [captainMode, setCaptainMode] = useState<ResourceMode>('new');

  const [selectedFleetId, setSelectedFleetId] = useState('');
  const [selectedVesselId, setSelectedVesselId] = useState('');
  const [selectedCaptainId, setSelectedCaptainId] = useState('');

  const [fleetForm, setFleetForm] = useState<FleetForm>(() => ({
    name: t('Armada Starter Fleet'),
    description: t('Created from the setup wizard.'),
  }));
  const [vesselForm, setVesselForm] = useState<VesselForm>(() => ({
    name: '',
    repoUrl: '',
    defaultBranch: 'main',
    workingDirectory: '',
    projectContext: '',
    styleGuide: '',
    landingMode: 'None',
    enableModelContext: true,
    maxParallelVoyages: 1,
    maxParallelMissionsPerVoyage: 4,
  }));
  // Logins are optional in setup: the field appears only when the operator already has some (Host default otherwise).
  const loginOptions = useRuntimeLoginOptions();
  const [captainForm, setCaptainForm] = useState<CaptainForm>(() => ({
    name: t('Setup Captain'),
    runtime: 'ClaudeCode',
    parallelism: 1,
    model: '',
    tier: 'Standard',
    loginId: '',
    systemInstructions: t('For setup missions, prefer read-only repository inspection unless the mission explicitly asks for code changes.'),
    ...EMPTY_MUX_CAPTAIN_FORM,
  }));
  const [dispatchForm, setDispatchForm] = useState<DispatchForm>(() => ({
    title: t('Repository onboarding survey'),
    description: t('Inspect this repository and report a concise onboarding summary. Do not modify files. Identify the project type, important directories, build/test commands, and one safe follow-up task.'),
    priority: 100,
  }));

  const [activeFleetId, setActiveFleetId] = useState('');
  const [activeVesselId, setActiveVesselId] = useState('');
  const [activeCaptainId, setActiveCaptainId] = useState('');
  const [dispatchedMission, setDispatchedMission] = useState<Mission | null>(null);
  const [dispatchWarning, setDispatchWarning] = useState('');
  const [readiness, setReadiness] = useState<VesselReadinessResult | null>(null);
  const [matchingProfiles, setMatchingProfiles] = useState<WorkflowProfile[]>([]);
  const [matchingEnvironments, setMatchingEnvironments] = useState<DeploymentEnvironment[]>([]);
  const [nextSetupLoading, setNextSetupLoading] = useState(false);
  const [nextSetupLoaded, setNextSetupLoaded] = useState(false);

  const activeFleet = useMemo(
    () => fleets.find((fleet) => fleet.id === activeFleetId) ?? null,
    [fleets, activeFleetId],
  );
  const activeVessel = useMemo(
    () => vessels.find((vessel) => vessel.id === activeVesselId) ?? null,
    [vessels, activeVesselId],
  );
  const activeCaptain = useMemo(
    () => captains.find((captain) => captain.id === activeCaptainId) ?? null,
    [captains, activeCaptainId],
  );
  const idleCaptains = useMemo(
    () => captains.filter((captain) => String(captain.state || '').toLowerCase() === 'idle'),
    [captains],
  );

  const selectedFleet = useMemo(
    () => fleets.find((fleet) => fleet.id === selectedFleetId) ?? null,
    [fleets, selectedFleetId],
  );
  const selectedVessel = useMemo(
    () => vessels.find((vessel) => vessel.id === selectedVesselId) ?? null,
    [vessels, selectedVesselId],
  );
  const selectedCaptain = useMemo(
    () => idleCaptains.find((captain) => captain.id === selectedCaptainId) ?? null,
    [idleCaptains, selectedCaptainId],
  );
  const nextChecklistItem = useMemo(
    () => (readiness?.setupChecklist || []).find((item) => !item.isSatisfied) || null,
    [readiness],
  );

  const workflowProfileCount = matchingProfiles.length;
  const environmentCount = matchingEnvironments.length;
  // The final step's counts are unknown until their first load finishes (the load starts after the step renders).
  const nextSetupPending = nextSetupLoading || (Boolean(activeVesselId) && !nextSetupLoaded);
  const handoffFleetId = activeFleetId || activeVessel?.fleetId || '';
  const handoffBacklogPath = useMemo(() => {
    const params = new URLSearchParams();
    if (handoffFleetId) params.set('fleetId', handoffFleetId);
    if (activeVesselId) params.set('vesselId', activeVesselId);
    const search = params.toString();
    return search ? `/dispatch?tab=backlog&${search}` : '/dispatch?tab=backlog';
  }, [activeVesselId, handoffFleetId]);
  const handoffPlanningState = useMemo(() => {
    if (!activeVesselId) return null;
    return {
      fromSetupWizard: true,
      fleetId: handoffFleetId || undefined,
      vesselId: activeVesselId,
      title: t('Repository onboarding follow-up'),
      initialPrompt: t('Use the onboarding findings for this vessel to produce a safe first execution plan. Summarize the setup gaps, pick one small follow-up task, and outline how Armada should approach it.'),
    };
  }, [activeVesselId, handoffFleetId, t]);

  const loadResources = useCallback(async () => {
    try {
      setLoading(true);
      const [fleetResult, vesselResult, captainResult] = await Promise.all([
        listAll(listFleets),
        listAll(listVessels),
        listAll(listCaptains),
      ]);

      setFleets(fleetResult.objects);
      setVessels(vesselResult.objects);
      setCaptains(captainResult.objects);

      if (fleetResult.objects.length > 0) {
        setFleetMode('existing');
        setSelectedFleetId((currentId) => currentId || fleetResult.objects[0].id);
      }
      if (vesselResult.objects.length > 0) {
        setVesselMode('existing');
        setSelectedVesselId((currentId) => currentId || vesselResult.objects[0].id);
      }
      const idleCaptainOptions = captainResult.objects.filter((captain) => String(captain.state || '').toLowerCase() === 'idle');
      if (idleCaptainOptions.length > 0) {
        setCaptainMode('existing');
        setSelectedCaptainId((currentId) => currentId || idleCaptainOptions[0].id);
      }
    } catch (error) {
      setResult({ kind: 'error', message: t('Unable to load existing Armada resources: {{message}}', { message: normalizeError(error) }) });
    } finally {
      setLoading(false);
    }
  }, [t]);

  useEffect(() => {
    loadResources();
  }, [loadResources]);

  useEffect(() => {
    // Highlights map to consolidated nav destinations: Fleets/Workspace fold
    // into Vessels, Backlog into Dispatch, config pages into Configuration, and
    // Environments/Checks into Delivery.
    const highlightsByStep: Record<number, string[]> = {
      1: ['/vessels'],
      2: ['/vessels'],
      3: ['/captains'],
      4: ['/dispatch'],
      5: ['/vessels', '/dispatch', '/configuration', '/delivery'],
    };

    onHighlightChange?.(highlightsByStep[current] || []);
    return () => onHighlightChange?.([]);
  }, [current, onHighlightChange]);

  const finish = useCallback(() => {
    markSetupComplete();
    onHighlightChange?.([]);
    onClose();
    // Exiting the wizard (finish, skip, or close) lands the operator on Missions.
    navigate('/missions');
  }, [navigate, onClose, onHighlightChange]);

  const finishAndNavigate = useCallback((to: string, options?: { state?: unknown; replace?: boolean }) => {
    markSetupComplete();
    onHighlightChange?.([]);
    onClose();
    navigate(to, options);
  }, [navigate, onClose, onHighlightChange]);

  const goTo = useCallback((index: number) => {
    setCurrent(index);
    setResult(null);
  }, []);

  useEffect(() => {
    if (current !== steps.length - 1 || !activeVesselId) return;

    let mounted = true;
    async function loadNextSetupState() {
      try {
        setNextSetupLoading(true);
        const [loadedReadiness, profileResult, environmentResult] = await Promise.all([
          getVesselReadiness(activeVesselId),
          listAll(listWorkflowProfiles),
          listAll(listEnvironments, { vesselId: activeVesselId }),
        ]);

        if (!mounted) return;

        const relevantProfiles = relevantWorkflowProfiles(profileResult.objects || [], activeFleetId, activeVesselId);

        setReadiness(loadedReadiness);
        setMatchingProfiles(relevantProfiles);
        setMatchingEnvironments(environmentResult.objects || []);
      } catch {
        if (!mounted) return;
        setReadiness(null);
        setMatchingProfiles([]);
        setMatchingEnvironments([]);
      } finally {
        if (mounted) {
          setNextSetupLoading(false);
          setNextSetupLoaded(true);
        }
      }
    }

    loadNextSetupState();
    return () => { mounted = false; };
  }, [activeFleetId, activeVesselId, current]);

  // On the handoff step, follow the dispatched mission until it settles so the operator sees it land
  // without pressing Refresh.
  const dispatchedMissionId = dispatchedMission?.id || '';
  const dispatchedMissionStatus = String(dispatchedMission?.status || '');
  useEffect(() => {
    if (current !== steps.length - 1 || !dispatchedMissionId) return;
    if (SETTLED_MISSION_STATUSES.has(dispatchedMissionStatus)) return;
    const timer = window.setInterval(async () => {
      try {
        const mission = await getMission(dispatchedMissionId);
        setDispatchedMission(mission);
      } catch {
        // transient; the next tick or the Refresh button retries
      }
    }, 5000);
    return () => window.clearInterval(timer);
  }, [current, dispatchedMissionId, dispatchedMissionStatus]);

  const handleFleetSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setResult(null);

    if (fleetMode === 'existing') {
      if (!selectedFleet) {
        setResult({ kind: 'error', message: t('Choose a fleet before continuing.') });
        return;
      }
      setActiveFleetId(selectedFleet.id);
      setResult({ kind: 'success', message: t('Using {{entity}} "{{name}}".', { entity: t('Fleet').toLowerCase(), name: selectedFleet.name }) });
      goTo(2);
      return;
    }

    if (!fleetForm.name.trim()) {
      setResult({ kind: 'error', message: t('Fleet name is required.') });
      return;
    }

    try {
      setBusy(true);
      const fleet = await createFleet({
        name: fleetForm.name.trim(),
        description: fleetForm.description.trim() || null,
      });
      setFleets((items) => upsertById(items, fleet));
      setSelectedFleetId(fleet.id);
      setActiveFleetId(fleet.id);
      setFleetMode('existing');
      setResult({ kind: 'success', message: t('Created {{entity}} "{{name}}".', { entity: t('Fleet').toLowerCase(), name: fleet.name }) });
      goTo(2);
    } catch (error) {
      setResult({ kind: 'error', message: t('{{entity}} creation failed: {{message}}', { entity: t('Fleet'), message: normalizeError(error) }) });
    } finally {
      setBusy(false);
    }
  };

  const handleVesselSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setResult(null);

    if (vesselMode === 'existing') {
      if (!selectedVessel) {
        setResult({ kind: 'error', message: t('Choose a vessel before continuing.') });
        return;
      }
      setActiveVesselId(selectedVessel.id);
      if (selectedVessel.fleetId) setActiveFleetId(selectedVessel.fleetId);
      setResult({ kind: 'success', message: t('Using {{entity}} "{{name}}".', { entity: t('Vessel').toLowerCase(), name: selectedVessel.name }) });
      goTo(3);
      return;
    }

    if (!vesselForm.name.trim()) {
      setResult({ kind: 'error', message: t('Vessel name is required.') });
      return;
    }
    if (!vesselForm.repoUrl.trim()) {
      setResult({ kind: 'error', message: t('Repository URL is required.') });
      return;
    }
    const landingError = setupLandingWorkingDirectoryError(vesselForm.landingMode, vesselForm.workingDirectory);
    if (landingError) {
      setResult({ kind: 'error', message: t(landingError) });
      return;
    }

    try {
      setBusy(true);
      const payload: Partial<Vessel> = {
        name: vesselForm.name.trim(),
        repoUrl: vesselForm.repoUrl.trim(),
        defaultBranch: vesselForm.defaultBranch.trim() || 'main',
        enableModelContext: vesselForm.enableModelContext,
        maxParallelVoyages: vesselForm.maxParallelVoyages,
        maxParallelMissionsPerVoyage: vesselForm.maxParallelMissionsPerVoyage,
      };
      if (activeFleetId) payload.fleetId = activeFleetId;
      if (vesselForm.workingDirectory.trim()) payload.workingDirectory = vesselForm.workingDirectory.trim();
      if (vesselForm.projectContext.trim()) payload.projectContext = vesselForm.projectContext.trim();
      if (vesselForm.styleGuide.trim()) payload.styleGuide = vesselForm.styleGuide.trim();
      if (vesselForm.landingMode) payload.landingMode = vesselForm.landingMode;

      const vessel = await createVessel(payload);
      setVessels((items) => upsertById(items, vessel));
      setSelectedVesselId(vessel.id);
      setActiveVesselId(vessel.id);
      setVesselMode('existing');
      setResult({ kind: 'success', message: t('Registered vessel "{{name}}".', { name: vessel.name }) });
      goTo(3);
    } catch (error) {
      setResult({ kind: 'error', message: t('Vessel registration failed: {{message}}', { message: normalizeError(error) }) });
    } finally {
      setBusy(false);
    }
  };

  const handleCaptainSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setResult(null);

    if (captainMode === 'existing') {
      if (!selectedCaptain) {
        setResult({ kind: 'error', message: t('Choose a captain before continuing.') });
        return;
      }
      setActiveCaptainId(selectedCaptain.id);
      setResult({ kind: 'success', message: t('Using {{entity}} "{{name}}".', { entity: t('Captain').toLowerCase(), name: selectedCaptain.name }) });
      goTo(4);
      return;
    }

    if (!captainForm.name.trim()) {
      setResult({ kind: 'error', message: t('Captain name is required.') });
      return;
    }
    if (!captainForm.runtime) {
      setResult({ kind: 'error', message: t('Choose a captain runtime.') });
      return;
    }
    if (isMuxRuntime(captainForm.runtime) && !captainForm.muxEndpoint.trim()) {
      setResult({ kind: 'error', message: t('Mux captains require a named Mux endpoint.') });
      return;
    }

    try {
      setBusy(true);
      const planned = planSetupCaptains(captainForm.name, captainForm.runtime, captainForm.parallelism);
      const created = [];
      for (const plan of planned) {
        const captain = await createCaptain({
          name: plan.name,
          runtime: captainForm.runtime,
          model: captainForm.model.trim() || null,
          tier: captainForm.tier || null,
          systemInstructions: captainForm.systemInstructions.trim() || null,
          runtimeOptionsJson: buildMuxRuntimeOptionsJson(captainForm.runtime, captainForm),
          maxConcurrency: plan.maxConcurrency,
          ...(captainForm.loginId ? { loginId: captainForm.loginId } : {}),
        });
        created.push(captain);
        setCaptains((items) => upsertById(items, captain));
      }
      const first = created[0];
      setSelectedCaptainId(first.id);
      setActiveCaptainId(first.id);
      setCaptainMode('existing');
      setResult({ kind: 'success', message: created.length > 1
        ? t('Created {{count}} captains, "{{first}}" to "{{last}}".', { count: created.length, first: first.name, last: created[created.length - 1].name })
        : t('Created {{entity}} "{{name}}".', { entity: t('Captain').toLowerCase(), name: first.name }) });
      goTo(4);
    } catch (error) {
      setResult({ kind: 'error', message: t('{{entity}} creation failed: {{message}}', { entity: t('Captain'), message: normalizeError(error) }) });
    } finally {
      setBusy(false);
    }
  };

  const handleDispatchSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setResult(null);
    setDispatchWarning('');

    if (!activeVessel) {
      setResult({ kind: 'error', message: t('Choose or create a vessel before dispatching.') });
      return;
    }
    if (!activeCaptain) {
      setResult({ kind: 'error', message: t('Choose or create a captain before dispatching.') });
      return;
    }
    if (!dispatchForm.title.trim() || !dispatchForm.description.trim()) {
      setResult({ kind: 'error', message: t('Mission title and description are required.') });
      return;
    }

    try {
      setBusy(true);
      const response = await dispatchMission({
        vesselId: activeVessel.id,
        title: dispatchForm.title.trim(),
        description: dispatchForm.description.trim(),
        priority: dispatchForm.priority,
      });
      const normalized = normalizeMissionResponse(response, t('usageSelection.missionWaiting'));
      if (!normalized.mission) {
        setResult({ kind: 'error', message: t('Dispatch succeeded but no mission was returned.') });
        return;
      }

      setDispatchedMission(normalized.mission);
      setDispatchWarning(normalized.warning || '');
      setResult({ kind: normalized.warning ? 'info' : 'success', message: normalized.warning || t('Dispatched mission "{{title}}".', { title: normalized.mission.title }) });
      goTo(5);
    } catch (error) {
      setResult({ kind: 'error', message: t('Dispatch failed: {{message}}', { message: normalizeError(error) }) });
    } finally {
      setBusy(false);
    }
  };

  const refreshMission = async () => {
    if (!dispatchedMission) return;
    try {
      setBusy(true);
      const mission = await getMission(dispatchedMission.id);
      setDispatchedMission(mission);
      setResult({ kind: 'success', message: t('Mission status refreshed: {{status}}.', { status: t(mission.status) }) });
    } catch (error) {
      setResult({ kind: 'error', message: t('Mission refresh failed: {{message}}', { message: normalizeError(error) }) });
    } finally {
      setBusy(false);
    }
  };

  const canAdvance = (() => {
    if (current === 0) return !loading;
    if (current === 1) return Boolean(activeFleet);
    if (current === 2) return Boolean(activeVessel);
    if (current === 3) return Boolean(activeCaptain);
    if (current === 4) return Boolean(dispatchedMission);
    return true;
  })();

  const renderWelcome = () => (
    <>
      <h2 className="wizard-step-heading">{t('Set up Armada by dispatching one first mission')}</h2>
      <WizardExplanation title={t('What this wizard will do')}>
        <div className="wizard-start-list">
          <div>
            <strong>{t('Pick a fleet')}</strong>
            <span>{t('Create or reuse the repository group Armada should organize work under.')}</span>
          </div>
          <div>
            <strong>{t('Register a vessel')}</strong>
            <span>{t('Provide the target git repository and optional project context, without leaving the wizard.')}</span>
          </div>
          <div>
            <strong>{t('Prepare captain capacity')}</strong>
            <span>{t('Create or reuse an AI runtime so Armada has a captain available for assignment.')}</span>
          </div>
          <div>
            <strong>{t('Dispatch directly')}</strong>
            <span>{t('Send a read-only onboarding mission through the dispatch endpoint and monitor the returned mission.')}</span>
          </div>
          <div>
            <strong>{t('Hand off into onboarding')}</strong>
            <span>{t('From there, continue in Vessel Onboarding, Backlog, Planning, Workspace, Workflow Profiles, Environments, and Checks.')}</span>
          </div>
        </div>
      </WizardExplanation>
      <p className="wizard-text">
        {t('The default mission is intentionally low-risk: it asks the captain to inspect and summarize the repository without modifying files. The wizard stops once Armada can dispatch safely, then hands you into the richer onboarding and delivery surfaces.')}
      </p>
    </>
  );

  const renderFleetStep = () => (
    <form onSubmit={handleFleetSubmit} className="wizard-step-form">
      <h2 className="wizard-step-heading">{t('Choose the fleet for this setup')}</h2>
      <p className="wizard-text">
        {t('Fleets group related repositories. Use an existing fleet if Armada is already configured, or create a starter fleet now.')}
      </p>

      <div className="wizard-mode-toggle">
        <button type="button" className={`btn btn-sm${fleetMode === 'existing' ? ' btn-primary' : ''}`} disabled={fleets.length === 0} onClick={() => setFleetMode('existing')} title={fleets.length === 0 ? t('No fleets exist yet, so create one.') : t('Pick a fleet that already exists instead of creating one.')}>
          {t('Use Existing')}
        </button>
        <button type="button" className={`btn btn-sm${fleetMode === 'new' ? ' btn-primary' : ''}`} onClick={() => setFleetMode('new')} title={t('Create a new fleet with the name and description below.')}>
          {t('Create New')}
        </button>
      </div>

      {fleetMode === 'existing' ? (
        <div className="form-group">
          <label title={t(tooltips.fleetSelect)}>{t('Fleet')}</label>
          <select aria-label={t(tooltips.fleetSelect)}
            title={t(tooltips.fleetSelect)}
            value={selectedFleetId}
            onChange={(event) => setSelectedFleetId(event.target.value)}
            disabled={fleets.length === 0}
          >
            {fleets.length === 0 && <option value="">{t('No fleets found')}</option>}
            {fleets.map((fleet) => (
              <option key={fleet.id} value={fleet.id}>
                {fleet.name}
              </option>
            ))}
          </select>
        </div>
      ) : (
        <div className="wizard-form-grid">
          <div className="form-group">
            <label title={t(tooltips.fleetName)}>{t('Fleet Name')}</label>
            <input aria-label={t(tooltips.fleetName)}
              title={t(tooltips.fleetName)}
              value={fleetForm.name}
              onChange={(event) => setFleetForm({ ...fleetForm, name: event.target.value })}
              required
            />
          </div>
          <div className="form-group">
            <label title={t(tooltips.fleetDescription)}>{t('Description')}</label>
            <input aria-label={t(tooltips.fleetDescription)}
              title={t(tooltips.fleetDescription)}
              value={fleetForm.description}
              onChange={(event) => setFleetForm({ ...fleetForm, description: event.target.value })}
            />
          </div>
        </div>
      )}

      <div className="wizard-inline-actions">
        <button type="submit" className="btn btn-primary" disabled={busy || loading} title={fleetMode === 'existing' ? t('Use the selected fleet and go on to the vessel step.') : t('Create the fleet now and go on to the vessel step.')}>
          {busy ? t('Saving...') : fleetMode === 'existing' ? t('Use Fleet') : t('Create Fleet')}
        </button>
      </div>
    </form>
  );

  const renderVesselStep = () => (
    <form onSubmit={handleVesselSubmit} className="wizard-step-form">
      <h2 className="wizard-step-heading">{t('Register the vessel Armada will dispatch to')}</h2>
      <p className="wizard-text">
        {t('A vessel is a git repository. The setup mission will run against the vessel you choose here.')}
      </p>

      <div className="wizard-context-strip" title={t('The fleet chosen in the previous step. A new vessel is added to it.')}>
        <span>{t('Fleet')}</span>
        <strong>{activeFleet?.name ?? t('No fleet selected')}</strong>
      </div>

      <div className="wizard-mode-toggle">
        <button type="button" className={`btn btn-sm${vesselMode === 'existing' ? ' btn-primary' : ''}`} disabled={vessels.length === 0} onClick={() => setVesselMode('existing')} title={vessels.length === 0 ? t('No vessels are registered yet, so register one.') : t('Pick a repository that is already registered instead of adding one.')}>
          {t('Use Existing')}
        </button>
        <button type="button" className={`btn btn-sm${vesselMode === 'new' ? ' btn-primary' : ''}`} onClick={() => setVesselMode('new')} title={t('Register a new repository with the details below.')}>
          {t('Create New')}
        </button>
      </div>

      {vesselMode === 'existing' ? (
        <div className="form-group">
          <label title={t(tooltips.vesselSelect)}>{t('Vessel')}</label>
          <select aria-label={t(tooltips.vesselSelect)}
            title={t(tooltips.vesselSelect)}
            value={selectedVesselId}
            onChange={(event) => setSelectedVesselId(event.target.value)}
            disabled={vessels.length === 0}
          >
            {vessels.length === 0 && <option value="">{t('No vessels found')}</option>}
            {vessels.map((vessel) => (
              <option key={vessel.id} value={vessel.id}>
                {vessel.name} ({vessel.defaultBranch || 'main'})
              </option>
            ))}
          </select>
        </div>
      ) : (
        <>
          <div className="wizard-form-grid">
            <div className="form-group">
              <label title={t(tooltips.vesselName)}>{t('Vessel Name')}</label>
              <input aria-label={t(tooltips.vesselName)}
                title={t(tooltips.vesselName)}
                value={vesselForm.name}
                onChange={(event) => setVesselForm({ ...vesselForm, name: event.target.value })}
                required
                placeholder={t('e.g., Armada')}
              />
            </div>
            <div className="form-group">
              <label title={t(tooltips.defaultBranch)}>{t('Default Branch')}</label>
              <input aria-label={t(tooltips.defaultBranch)}
                title={t(tooltips.defaultBranch)}
                value={vesselForm.defaultBranch}
                onChange={(event) => setVesselForm({ ...vesselForm, defaultBranch: event.target.value })}
                placeholder={t('main')}
              />
            </div>
          </div>
          <div className="form-group">
            <label title={t(tooltips.repoUrl)}>{t('Repository URL')}</label>
            <input aria-label={t(tooltips.repoUrl)}
              title={t(tooltips.repoUrl)}
              value={vesselForm.repoUrl}
              onChange={(event) => setVesselForm({ ...vesselForm, repoUrl: event.target.value })}
              required
              placeholder={t('https://github.com/org/repo.git or /path/to/repo')}
            />
          </div>
          <div className="wizard-form-grid">
            <div className="form-group">
              <label title={t(tooltips.workingDirectory)}>{t('Working Directory')}</label>
              <input aria-label={t(tooltips.workingDirectory)}
                title={t(tooltips.workingDirectory)}
                value={vesselForm.workingDirectory}
                onChange={(event) => setVesselForm({ ...vesselForm, workingDirectory: event.target.value })}
                placeholder={t('Optional local checkout path')}
              />
            </div>
            <div className="form-group">
              <label title={t(tooltips.landingMode)}>{t('Landing Mode')}</label>
              <select aria-label={t(tooltips.landingMode)}
                title={t(tooltips.landingMode)}
                value={vesselForm.landingMode}
                onChange={(event) => setVesselForm({ ...vesselForm, landingMode: event.target.value })}
              >
                {SETUP_LANDING_MODES.map((m) => <option key={m.value || 'default'} value={m.value}>{t(m.label)}</option>)}
              </select>
              <small className="text-dim">{t(setupLandingModeHint(vesselForm.landingMode))}</small>
            </div>
          </div>
          <div className="wizard-form-grid">
            <label className="wizard-checkbox" title={t(tooltips.enableModelContext)}>
              <input
                title={t(tooltips.enableModelContext)}
                type="checkbox"
                checked={vesselForm.enableModelContext}
                onChange={(event) => setVesselForm({ ...vesselForm, enableModelContext: event.target.checked })}
              />
              {t('Enable model context accumulation')}
            </label>
            <label>{t('Parallel voyages')}
              <input aria-label={t('Parallel voyages')} type="number" min="0" max="1000" value={vesselForm.maxParallelVoyages} onChange={event => setVesselForm({ ...vesselForm, maxParallelVoyages: Number(event.target.value) < 0 ? 1 : Math.min(1000, Math.trunc(Number(event.target.value) || 0)) })} />
            </label>
            <label>{t('Parallel missions per voyage')}
              <input aria-label={t('Parallel missions per voyage')} type="number" min="0" max="1000" value={vesselForm.maxParallelMissionsPerVoyage} onChange={event => setVesselForm({ ...vesselForm, maxParallelMissionsPerVoyage: Number(event.target.value) < 0 ? 1 : Math.min(1000, Math.trunc(Number(event.target.value) || 0)) })} />
            </label>
          </div>
          <div className="wizard-form-grid">
            <div className="form-group">
              <label title={t(tooltips.projectContext)}>{t('Project Context')}</label>
              <textarea aria-label={t(tooltips.projectContext)}
                title={t(tooltips.projectContext)}
                rows={4}
                value={vesselForm.projectContext}
                onChange={(event) => setVesselForm({ ...vesselForm, projectContext: event.target.value })}
                placeholder={t('Optional architecture, build, or repository notes for captains.')}
              />
            </div>
            <div className="form-group">
              <label title={t(tooltips.styleGuide)}>{t('Style Guide')}</label>
              <textarea aria-label={t(tooltips.styleGuide)}
                title={t(tooltips.styleGuide)}
                rows={4}
                value={vesselForm.styleGuide}
                onChange={(event) => setVesselForm({ ...vesselForm, styleGuide: event.target.value })}
                placeholder={t('Optional conventions captains should follow.')}
              />
            </div>
          </div>
        </>
      )}

      <div className="wizard-inline-actions">
        <button type="submit" className="btn btn-primary" disabled={busy || loading} title={vesselMode === 'existing' ? t('Use the selected vessel and go on to the captain step.') : t('Register the vessel now; the Admiral then clones the repository. Goes on to the captain step.')}>
          {busy ? t('Saving...') : vesselMode === 'existing' ? t('Use Vessel') : t('Register Vessel')}
        </button>
      </div>
    </form>
  );

  const renderCaptainStep = () => (
    <form onSubmit={handleCaptainSubmit} className="wizard-step-form">
      <h2 className="wizard-step-heading">{t('Prepare a captain for dispatch')}</h2>
      <p className="wizard-text">
        {t('A captain is an AI runtime registered with Armada. Direct dispatch assigns work to an available captain, so this step ensures the pool has capacity.')}
      </p>

      <div className="wizard-context-strip" title={t('The vessel chosen in the previous step. The first mission runs against it.')}>
        <span>{t('Vessel')}</span>
        <strong>{activeVessel?.name ?? t('No vessel selected')}</strong>
      </div>

      <div className="wizard-mode-toggle">
        <button type="button" className={`btn btn-sm${captainMode === 'existing' ? ' btn-primary' : ''}`} disabled={idleCaptains.length === 0} onClick={() => setCaptainMode('existing')} title={idleCaptains.length === 0 ? t('No captain is idle right now, so create one.') : t('Pick a captain that exists and is idle instead of creating one.')}>
          {t('Use Existing Idle')}
        </button>
        <button type="button" className={`btn btn-sm${captainMode === 'new' ? ' btn-primary' : ''}`} onClick={() => setCaptainMode('new')} title={t('Register a new captain with the runtime and settings below.')}>
          {t('Create New')}
        </button>
      </div>

      {captainMode === 'existing' ? (
        <div className="form-group">
          <label title={t(tooltips.captainSelect)}>{t('Captain')}</label>
          <select aria-label={t(tooltips.captainSelect)}
            title={t(tooltips.captainSelect)}
            value={selectedCaptainId}
            onChange={(event) => setSelectedCaptainId(event.target.value)}
            disabled={idleCaptains.length === 0}
          >
            {idleCaptains.length === 0 && <option value="">{t('No idle captains found')}</option>}
            {idleCaptains.map((captain) => (
              <option key={captain.id} value={captain.id}>
                {captain.name} ({captain.runtime}, {captain.state})
              </option>
            ))}
          </select>
        </div>
      ) : (
        <>
          <div className="wizard-form-grid">
            <div className="form-group">
              <label title={t(tooltips.captainName)}>{t('Captain Name')}</label>
              <input aria-label={t(tooltips.captainName)}
                title={t(tooltips.captainName)}
                value={captainForm.name}
                onChange={(event) => setCaptainForm({ ...captainForm, name: event.target.value })}
                required
              />
            </div>
            <div className="form-group">
              <label title={t(tooltips.runtime)}>{t('Runtime')}</label>
              <select aria-label={t(tooltips.runtime)}
                title={t(tooltips.runtime)}
                value={captainForm.runtime}
                onChange={(event) => setCaptainForm({ ...captainForm, runtime: event.target.value, loginId: event.target.value === captainForm.runtime ? captainForm.loginId : '' })}
                required
              >
                <option value="">{t('Select runtime...')}</option>
                <option value="ClaudeCode">Claude Code</option>
                <option value="Codex">Codex</option>
                <option value="Gemini">Gemini</option>
                <option value="Cursor">Cursor</option>
                <option value="Mux">Mux</option>
              </select>
            </div>
          </div>
          {loginOptions.logins.length > 0 && (
            <div className="form-group">
              <CaptainLoginField
                id="wizard-captain-login"
                runtime={captainForm.runtime}
                value={captainForm.loginId}
                onChange={(loginId) => setCaptainForm({ ...captainForm, loginId })}
                logins={loginOptions.logins}
                harbors={loginOptions.harbors}
                loading={loginOptions.loading}
              />
            </div>
          )}
          <div className="form-group">
            <label title={t(captainModelTooltip(captainForm.runtime))}>{t('Model')}</label>
            <input aria-label={t('Model')}
              title={t(captainModelTooltip(captainForm.runtime))}
              value={captainForm.model}
              onChange={(event) => setCaptainForm({ ...captainForm, model: event.target.value })}
              placeholder={t(captainModelPlaceholder(captainForm.runtime))}
            />
          </div>
          <div className="form-group">
            <label htmlFor="wizard-parallelism" title={t('How many missions this setup should run at the same time. Each running mission uses one captain slot.')}>{t('How many missions should run at once?')}</label>
            <input id="wizard-parallelism" type="number" min={1} max={MAX_SETUP_PARALLELISM}
              title={t('How many missions this setup should run at the same time. Each running mission uses one captain slot.')}
              value={captainForm.parallelism}
              onChange={(event) => setCaptainForm({ ...captainForm, parallelism: Number(event.target.value) })}
            />
            <small className="text-dim">
              {isMultiSlotRuntime(captainForm.runtime)
                ? t('One captain is created that runs up to {{count}} missions at once.', { count: planSetupCaptains('x', captainForm.runtime, captainForm.parallelism)[0].maxConcurrency })
                : planSetupCaptains('x', captainForm.runtime, captainForm.parallelism).length > 1
                  ? t('CLI runtimes run one mission each, so {{count}} captains are created.', { count: planSetupCaptains('x', captainForm.runtime, captainForm.parallelism).length })
                  : t('CLI runtimes run one mission each; one captain is created.')}
              {activeVessel && (activeVessel.maxParallelMissionsPerVoyage ?? 0) > 0 && captainForm.parallelism > (activeVessel.maxParallelMissionsPerVoyage ?? 0)
                ? ' ' + t('The vessel runs at most {{limit}} missions of a voyage at once.', { limit: activeVessel.maxParallelMissionsPerVoyage })
                : ''}
            </small>
          </div>
          <div className="form-group">
            <label title={t('Capability tier for routing. Cheaper tiers handle routine work; stronger tiers handle complex work and serve as fallback when a preferred captain is busy.')}>{t('Capability Tier')}</label>
            <select aria-label={t('Capability Tier')}
              title={t('Capability tier for routing. Cheaper tiers handle routine work; stronger tiers handle complex work and serve as fallback when a preferred captain is busy.')}
              value={captainForm.tier}
              onChange={(event) => setCaptainForm({ ...captainForm, tier: event.target.value })}
            >
              <option value="">{t('Not set')}</option>
              <option value="Economy">{t('Economy')}</option>
              <option value="Standard">{t('Standard')}</option>
              <option value="Premium">{t('Premium')}</option>
            </select>
          </div>
          <div className="form-group">
            <label title={t(tooltips.systemInstructions)}>{t('System Instructions')}</label>
            <textarea aria-label={t(tooltips.systemInstructions)}
              title={t(tooltips.systemInstructions)}
              rows={4}
              value={captainForm.systemInstructions}
              onChange={(event) => setCaptainForm({ ...captainForm, systemInstructions: event.target.value })}
            />
          </div>
          <MuxRuntimeFields
            runtime={captainForm.runtime}
            form={captainForm}
            onChange={(patch) => setCaptainForm((current) => ({ ...current, ...patch }))}
            t={t}
            compact
          />
        </>
      )}

      <div className="wizard-inline-actions">
        <button type="submit" className="btn btn-primary" disabled={busy || loading} title={captainMode === 'existing' ? t('Use the selected captain and go on to dispatch.') : t('Create the captain now and go on to dispatch. It starts idle and waits for work.')}>
          {busy ? t('Saving...') : captainMode === 'existing' ? t('Use Captain')
            : planSetupCaptains(captainForm.name || 'x', captainForm.runtime, captainForm.parallelism).length > 1
              ? t('Create {{count}} Captains', { count: planSetupCaptains(captainForm.name || 'x', captainForm.runtime, captainForm.parallelism).length })
              : t('Create Captain')}
        </button>
      </div>
    </form>
  );

  const renderDispatchStep = () => (
    <form onSubmit={handleDispatchSubmit} className="wizard-step-form">
      <h2 className="wizard-step-heading">{t('Dispatch the first mission')}</h2>
      <p className="wizard-text">
        {t('This uses Armada\'s direct mission dispatch path. It does not create a voyage from the setup wizard.')}
      </p>

      <div className="wizard-summary-grid">
        <SummaryItem label={t('Fleet')} value={activeFleet?.name ?? '-'} />
        <SummaryItem label={t('Vessel')} value={activeVessel?.name ?? '-'} />
        <SummaryItem label={t('Available Captain')} value={activeCaptain?.name ?? '-'} hint={t('The captain chosen in the previous step. Armada assigns the mission to an available captain, usually this one.')} />
      </div>

      <div className="form-group">
        <label title={t(tooltips.missionTitle)}>{t('Mission Title')}</label>
        <input aria-label={t(tooltips.missionTitle)}
          title={t(tooltips.missionTitle)}
          value={dispatchForm.title}
          onChange={(event) => setDispatchForm({ ...dispatchForm, title: event.target.value })}
          required
        />
      </div>
      <div className="form-group">
        <label title={t(tooltips.missionDescription)}>{t('Mission Description')}</label>
        <textarea aria-label={t(tooltips.missionDescription)}
          title={t(tooltips.missionDescription)}
          rows={7}
          value={dispatchForm.description}
          onChange={(event) => setDispatchForm({ ...dispatchForm, description: event.target.value })}
          required
        />
      </div>
      <div className="form-group">
        <label title={t(tooltips.priority)}>{t('Priority')}</label>
        <input aria-label={t(tooltips.priority)}
          title={t(tooltips.priority)}
          type="number"
          value={dispatchForm.priority}
          min={0}
          max={1000}
          onChange={(event) => {
            const next = parseInt(event.target.value, 10);
            setDispatchForm({ ...dispatchForm, priority: Number.isNaN(next) ? 100 : next });
          }}
        />
      </div>

      <div className="wizard-inline-actions">
        <button type="submit" className="btn btn-primary" disabled={busy || !activeVessel || !activeCaptain} title={t('Create the mission now. An idle captain picks it up and works in its own git worktree; if none is free, it waits in the queue.')}>
          {busy ? t('Dispatching...') : t('Dispatch Mission')}
        </button>
      </div>
    </form>
  );

  const renderMonitorStep = () => (
    <>
      <h2 className="wizard-step-heading">{t('Mission dispatched, handoff ready')}</h2>
      <p className="wizard-text">
        {t('Armada can dispatch safely now. Use the handoff actions below to move this vessel into onboarding, backlog, planning, workspace, workflow-profile, environment, and first-check setup.')}
      </p>

      {dispatchWarning && <div className="wizard-result wizard-result-info">{dispatchWarning}</div>}

      {dispatchedMission ? (
        <div className="wizard-summary-grid wizard-summary-grid-wide">
          <SummaryItem label={t('Mission')} value={dispatchedMission.title} />
          <SummaryItem label={t('Mission ID')} hint={t('Unique ID of the mission (msn_...), used by the CLI, API and MCP tools.')} value={<span style={{ display: 'inline-flex', alignItems: 'center', gap: '0.35rem' }}><code>{dispatchedMission.id}</code><CopyButton text={dispatchedMission.id} /></span>} />
          <SummaryItem label={t('Status')} value={t(dispatchedMission.status)} hint={t('Mission status as of the last refresh. Use Refresh Mission Status to update it; it stops changing once the mission completes or fails.')} />
          <SummaryItem label={t('Captain ID')} hint={t('First characters of the ID of the captain working on the mission; a dash means none is assigned yet.')} value={<code>{idShort(dispatchedMission.captainId)}</code>} />
          <SummaryItem label={t('Vessel ID')} hint={t('First characters of the ID of the vessel the mission runs against.')} value={<code>{idShort(dispatchedMission.vesselId)}</code>} />
          <SummaryItem label={t('Branch')} value={dispatchedMission.branchName || '-'} hint={t('Git branch the captain works on for this mission; a dash means it is not created yet.')} />
        </div>
      ) : (
        <p className="text-dim">{t('No mission has been dispatched yet.')}</p>
      )}

      {dispatchedMission && FAILED_MISSION_STATUSES.has(String(dispatchedMission.status)) && (
        <MissionFailureDetails
          mission={dispatchedMission}
          onOpenMission={(missionId) => finishAndNavigate(`/missions/${missionId}`)}
        />
      )}

      <div className="wizard-summary-grid" style={{ marginTop: '1rem' }}>
        <SummaryItem label={t('Readiness')} hint={t('Setup checklist items this vessel satisfies, out of the total. Open Vessel Onboarding to see and fix the rest.')} value={<LoadingValue loading={nextSetupPending}>{readiness ? `${readiness.setupChecklistSatisfiedCount}/${readiness.setupChecklistTotalCount}` : '-'}</LoadingValue>} />
        <SummaryItem label={t('Blocking Issues')} hint={t('Readiness errors that would stop missions or checks on this vessel, such as a missing working directory or toolchain.')} value={<LoadingValue loading={nextSetupPending}>{readiness ? readiness.errorCount : '-'}</LoadingValue>} />
        <SummaryItem label={t('Workflow Profiles')} hint={t('Workflow profiles that apply to this vessel (global, its fleet\'s, or its own). They tell Armada how to build, test and deploy it.')} value={<LoadingValue loading={nextSetupPending}>{workflowProfileCount}</LoadingValue>} />
        <SummaryItem label={t('Environments')} hint={t('Deployment environments defined for this vessel, such as Development or Production.')} value={<LoadingValue loading={nextSetupPending}>{environmentCount}</LoadingValue>} />
      </div>

      {nextChecklistItem && (
        <div className="wizard-explanation" style={{ marginTop: '1rem' }}>
          <h3>{t('Next Recommended Step')}</h3>
          <div className="wizard-explanation-body">
            <strong>{nextChecklistItem.title}</strong>
            <div className="text-dim" style={{ marginTop: '0.35rem' }}>{nextChecklistItem.message}</div>
          </div>
        </div>
      )}

      <div className="wizard-start-list" style={{ marginTop: '1rem' }}>
        <div>
          <strong>{t('Vessel Onboarding')}</strong>
          <span>{t('Review the readiness checklist, fix blocking issues, and follow the recommended onboarding actions for this vessel.')}</span>
        </div>
        <div>
          <strong>{t('Backlog')}</strong>
          <span>{t('Capture the follow-up work uncovered by the onboarding mission and keep it attached to this vessel.')}</span>
        </div>
        <div>
          <strong>{t('Planning')}</strong>
          <span>{t('Turn one of those follow-up tasks into a captain-backed execution plan before you dispatch code-changing work.')}</span>
        </div>
        <div>
          <strong>{t('Workspace')}</strong>
          <span>{t('Inspect the repository directly, review the onboarding findings, and continue setup or debugging without leaving Armada.')}</span>
        </div>
        <div>
          <strong>{t('Workflow Profiles')}</strong>
          <span>{t('Teach Armada how this repository builds, tests, deploys, rolls back, and verifies itself.')}</span>
        </div>
        <div>
          <strong>{t('Environments')}</strong>
          <span>{t('Capture at least one named rollout target with approval, verification, and monitoring metadata.')}</span>
        </div>
        <div>
          <strong>{t('Checks')}</strong>
          <span>{t('Run the first structured check once readiness and profile setup are in place.')}</span>
        </div>
        <div>
          <strong>{t('Playbooks')}</strong>
          <span>{t('Optional: capture reusable dispatch and planning guidance if your team wants consistent execution patterns.')}</span>
        </div>
      </div>

      <div className="wizard-inline-actions">
        <button type="button" className="btn" onClick={refreshMission} disabled={busy || !dispatchedMission} title={t('Fetch the mission\'s latest status, captain and branch from the Admiral.')}>
          {busy ? t('Refreshing...') : t('Refresh Mission Status')}
        </button>
        {dispatchedMission && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate(`/missions/${dispatchedMission.id}`)}
            title={t('Close the wizard and open this mission\'s detail page, with its log and diff.')}
          >
            {t('Open Mission')}
          </button>
        )}
        {activeVessel && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate(`/vessels/${activeVessel.id}/onboarding`)}
            title={t('Close the wizard and open this vessel\'s readiness checklist and onboarding actions.')}
          >
            {t('Open Vessel Onboarding')}
          </button>
        )}
        {activeVessel && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate(handoffBacklogPath)}
            title={t('Close the wizard and open the backlog filtered to this vessel, to capture follow-up work.')}
          >
            {t('Open Backlog')}
          </button>
        )}
        {activeVessel && handoffPlanningState && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate(PLANNING_PATH, { state: handoffPlanningState })}
            title={t('Close the wizard and start a planning session with a captain for this vessel.')}
          >
            {t('Open Planning')}
          </button>
        )}
        {activeVessel && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate(`/workspace/${activeVessel.id}`)}
            title={t('Close the wizard and browse this vessel\'s files in its checkout.')}
          >
            {t('Open Workspace')}
          </button>
        )}
        {activeVessel && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate(
              workflowProfileCount > 0
                ? '/configuration?tab=workflow-profiles'
                : `/workflow-profiles/new?scope=Vessel&vesselId=${encodeURIComponent(activeVessel.id)}`,
            )}
            title={workflowProfileCount > 0 ? t('Close the wizard and open the workflow profiles list.') : t('Close the wizard and create a workflow profile for this vessel: its build, test, deploy and rollback commands.')}
          >
            {workflowProfileCount > 0 ? t('Open Workflow Profiles') : t('Create Workflow Profile')}
          </button>
        )}
        {activeVessel && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate(
              environmentCount > 0
                ? '/delivery?tab=environments'
                : `/environments/new?vesselId=${encodeURIComponent(activeVessel.id)}&kind=Development`,
            )}
            title={environmentCount > 0 ? t('Close the wizard and open the environments list.') : t('Close the wizard and create a Development environment for this vessel.')}
          >
            {environmentCount > 0 ? t('Open Environments') : t('Create Environment')}
          </button>
        )}
        {activeVessel && (
          <button
            type="button"
            className="btn"
            onClick={() => finishAndNavigate('/delivery?tab=checks', {
              state: {
                prefill: {
                  vesselId: activeVessel.id,
                  branchName: activeVessel.defaultBranch || '',
                },
              },
            })}
            title={t('Close the wizard and open Checks, prefilled to run a build or test check on this vessel\'s default branch.')}
          >
            {t('Run First Check')}
          </button>
        )}
        <button
          type="button"
          className="btn"
          onClick={() => finishAndNavigate('/configuration?tab=playbooks')}
          title={t('Close the wizard and open Playbooks, reusable guidance you can attach to dispatches.')}
        >
          {t('Open Playbooks')}
        </button>
        <button type="button" className="btn btn-primary" onClick={finish} title={t('Close the wizard and go to Missions. The wizard will not open again in this browser unless the server is empty.')}>
          {t('Finish Setup')}
        </button>
      </div>
    </>
  );

  const content = (() => {
    if (current === 0) return renderWelcome();
    if (current === 1) return renderFleetStep();
    if (current === 2) return renderVesselStep();
    if (current === 3) return renderCaptainStep();
    if (current === 4) return renderDispatchStep();
    return renderMonitorStep();
  })();

  return (
    <div className="wizard-overlay">
      <div className="wizard-container wizard-container-objective">
        <button type="button" className="wizard-close" onClick={finish} title={t('Close the wizard and go to Missions. Anything already created stays; reopen it from the Dashboard.')} aria-label={t('Close setup wizard')}>
          &times;
        </button>

        <div className="wizard-body">
          <div className="wizard-header">
            <div>
              <div className="wizard-kicker">{t('Setup Wizard')}</div>
              <h1>{t('Launch Armada With One Mission')}</h1>
            </div>
            <div className="wizard-step-count" title={t('Where you are in the six setup steps. Each step saves as you go, so closing early keeps what you created.')}>
              {t('Step {{current}} of {{total}}', { current: current + 1, total: steps.length })}
            </div>
          </div>

          <div className="wizard-progress" aria-label={t('Setup progress')}>
            {steps.map((step, index) => (
              <div key={step.title} title={t(step.summary)} className={`wizard-progress-step${index === current ? ' active' : ''}${index < current ? ' done' : ''}`}>
                <span>{index < current ? '\u2713' : index + 1}</span>
                <div>
                  <strong>{t(step.title)}</strong>
                  <small>{t(step.summary)}</small>
                </div>
              </div>
            ))}
          </div>

          <div className="wizard-content">
            {loading && current === 0 && <div className="wizard-result wizard-result-info">{t('Loading existing Armada resources...')}</div>}
            {content}
            <ResultPanel result={result} />
          </div>

          <div className="wizard-actions">
            <button className="btn" onClick={finish} title={t('Close the wizard without finishing and go to Missions. It will not open again in this browser unless the server is empty.')}>
              {t('Skip Setup')}
            </button>
            <div className="wizard-actions-right">
              {current > 0 && (
                <button className="btn" onClick={() => goTo(current - 1)} title={t('Return to the previous step. Anything already created is kept.')}>
                  {t('Back')}
                </button>
              )}
              {current < steps.length - 1 && (
                <button className="btn btn-primary" onClick={() => goTo(current + 1)} disabled={!canAdvance} title={canAdvance ? t('Go to the next step.') : t('Finish this step first with the button in the form above.')}>
                  {current === 0 ? t('Start Setup') : t('Next')}
                </button>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
