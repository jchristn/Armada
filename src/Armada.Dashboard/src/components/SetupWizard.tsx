import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  createCaptain,
  createFleet,
  createVessel,
  enumerateModelEndpoints,
  listCaptains,
  listFleets,
  listVessels,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import MuxRuntimeFields from './captains/MuxRuntimeFields';
import CaptainLoginField from './logins/CaptainLoginField';
import { useRuntimeLoginOptions } from '../lib/useRuntimeLoginOptions';
import { CAPTAIN_INFERENCE_ENDPOINT_TOOLTIP, captainFormErrorMessage, captainModelPlaceholder, captainModelTooltip } from '../lib/captainForm';
import { buildMuxRuntimeOptionsJson, EMPTY_MUX_CAPTAIN_FORM, isMuxRuntime, type MuxCaptainFormFields } from '../lib/mux';
import { SETUP_LANDING_MODES, setupLandingModeHint, setupLandingWorkingDirectoryError } from '../lib/setupLanding';
import { useDialog } from '../lib/dialogA11y';
import { canHostExecutive, cannotHostText, firstQuestion, firstQuestionWithoutRepository, setupCaptainLabel, setupCaptains } from '../lib/firstAnswer';
import { conversationPath } from '../lib/askNavigation';
import { useFirstAnswer } from '../lib/useFirstAnswer';
import { isMultiSlotRuntime, MAX_SETUP_PARALLELISM, planSetupCaptains, SETUP_FIRST_ANSWER_STEP, SETUP_PARTS, SETUP_STEPS, SETUP_TOOLTIPS, upsertById } from '../lib/setupWizard';
import type { Captain, Fleet, ModelEndpoint, Vessel } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';
import FirstAnswerPanel from './FirstAnswerPanel';
import HarborNeededNote from './HarborNeededNote';
import { useHostedSetup } from '../lib/useHostedSetup';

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
  /** Inference endpoint of an API endpoint captain. */
  modelEndpointId: string;
  /** How many missions should run at once: CLI runtimes get that many captains, endpoint runtimes that many slots. */
  parallelism: number;
  model: string;
  tier: string;
  systemInstructions: string;
  /** Runtime login every created captain runs as (1.6.0); empty is the host default login. */
  loginId: string;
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
  return <div role={result.kind === 'error' ? 'alert' : 'status'} className={`wizard-result wizard-result-${result.kind}`}>{result.message}</div>;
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
    modelEndpointId: '',
    systemInstructions: '',
    ...EMPTY_MUX_CAPTAIN_FORM,
  }));
  const [endpoints, setEndpoints] = useState<ModelEndpoint[] | null>(null);
  const endpointRuntime = captainForm.runtime === 'ApiEndpoint';
  useEffect(() => {
    if (!endpointRuntime) return;
    listAll(enumerateModelEndpoints)
      .then((all) => {
        const inference = all.objects.filter((endpoint) => endpoint.kind === 'Inference');
        setEndpoints(inference);
        if (inference.length === 1) setCaptainForm((form) => ({ ...form, modelEndpointId: form.modelEndpointId || inference[0].id }));
      })
      .catch((error) => {
        setEndpoints([]);
        setResult({ kind: 'error', message: normalizeError(error) });
      });
  }, [endpointRuntime]);
  const [activeFleetId, setActiveFleetId] = useState('');
  const [activeVesselId, setActiveVesselId] = useState('');
  const [activeCaptainId, setActiveCaptainId] = useState('');
  /** The person chose No Repository Yet: setup goes on without a vessel, and the executive is asked without one. */
  const [noRepository, setNoRepository] = useState(false);
  const [question, setQuestion] = useState('');
  const { executive, answer, ask, reset } = useFirstAnswer();
  const { hosted, needsHarbor, portalUrl } = useHostedSetup();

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
  const idleCaptains = useMemo(() => setupCaptains(captains), [captains]);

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
      const offered = setupCaptains(captainResult.objects);
      if (offered.length > 0) setSelectedCaptainId((currentId) => currentId || offered[0].id);
      if (offered.some(canHostExecutive)) setCaptainMode('existing');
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
    const highlightsByStep: Record<number, string[]> = {
      1: ['/vessels'],
      2: ['/vessels'],
      3: ['/captains'],
      4: ['/executives'],
    };

    onHighlightChange?.(highlightsByStep[current] || []);
    return () => onHighlightChange?.([]);
  }, [current, onHighlightChange]);

  const finish = useCallback(() => {
    markSetupComplete();
    onHighlightChange?.([]);
    onClose();
  }, [onClose, onHighlightChange]);

  const finishAndNavigate = useCallback((to: string) => {
    markSetupComplete();
    onHighlightChange?.([]);
    onClose();
    navigate(to);
  }, [navigate, onClose, onHighlightChange]);

  const panelRef = useRef<HTMLDivElement>(null);
  useDialog(panelRef, true, finish);

  const goTo = useCallback((index: number) => {
    setCurrent(index);
    setResult(null);
  }, []);

  const withoutRepository = noRepository && !activeVessel;

  // A new vessel gets a new suggestion; a question somebody wrote for this vessel stays.
  useEffect(() => {
    reset();
    if (activeVessel) setQuestion(firstQuestion(activeVessel, t));
    else if (withoutRepository) setQuestion(firstQuestionWithoutRepository(t));
  }, [activeVessel, withoutRepository, reset, t]);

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
      setNoRepository(false);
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
      setNoRepository(false);
      setVesselMode('existing');
      setResult({ kind: 'success', message: t('Registered vessel "{{name}}".', { name: vessel.name }) });
      goTo(3);
    } catch (error) {
      setResult({ kind: 'error', message: t('Vessel registration failed: {{message}}', { message: normalizeError(error) }) });
    } finally {
      setBusy(false);
    }
  };

  /** Vessel step: go on without a repository. Nothing is registered; one can be added later under Vessels. */
  const skipRepository = () => {
    setNoRepository(true);
    setActiveVesselId('');
    goTo(3);
    setResult({ kind: 'info', message: t('No repository for now. You can add one later under Vessels.') });
  };

  const handleCaptainSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setResult(null);

    if (captainMode === 'existing') {
      if (!selectedCaptain) {
        setResult({ kind: 'error', message: t('Choose a captain before continuing.') });
        return;
      }
      if (!canHostExecutive(selectedCaptain)) return;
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
    if (endpointRuntime && !captainForm.modelEndpointId) {
      setResult({ kind: 'error', message: t(captainFormErrorMessage('inferenceEndpointRequired')) });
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
          ...(endpointRuntime ? { modelEndpointId: captainForm.modelEndpointId } : {}),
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

  const handleAsk = (event?: FormEvent) => {
    event?.preventDefault();
    setResult(null);
    if ((!activeVessel && !withoutRepository) || !activeCaptain) {
      setResult({ kind: 'error', message: t('Choose a vessel and a captain first.') });
      return;
    }
    if (!question.trim()) {
      setResult({ kind: 'error', message: t('Write a question first.') });
      return;
    }
    void ask(activeVessel?.id ?? null, activeCaptain.id, question.trim());
  };

  const canAdvance = (() => {
    if (current === 0) return !loading;
    if (current === 1) return Boolean(activeFleet);
    if (current === 2) return Boolean(activeVessel) || withoutRepository;
    if (current === 3) return Boolean(activeCaptain);
    return true;
  })();

  const renderWelcome = () => (
    <>
      <h2 className="wizard-step-heading">{t('From zero to your first answer')}</h2>
      <WizardExplanation title={t('What you will do')}>
        <div className="wizard-start-list">
          {SETUP_PARTS.map((part) => (
            <div key={part.title}>
              <strong>{t(part.title)}</strong>
              <span>{t(part.summary)}</span>
              {part === SETUP_PARTS[1] && <span className="wizard-start-hint">{t('No repository yet? Choose No Repository Yet there, and add one later.')}</span>}
            </div>
          ))}
        </div>
      </WizardExplanation>
      <p className="wizard-text">{t('Each step saves as you go. You can leave at any time and come back later: what you created stays.')}</p>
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
      <h2 className="wizard-step-heading">{t('Add your repository')}</h2>
      <p className="wizard-text">
        {t('A vessel is a git repository. Your first question will be about the one you choose here.')}
      </p>
      <p className="wizard-text">
        {t('No repository yet? Choose No Repository Yet: setup goes on, and you can add one later under Vessels.')}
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
              placeholder={hosted ? 'https://github.com/org/repo.git' : t('https://github.com/org/repo.git or /path/to/repo')}
            />
          </div>
          <div className="wizard-form-grid">
            {!hosted && (
              <div className="form-group">
                <label title={t(tooltips.workingDirectory)}>{t('Working Directory')}</label>
                <input aria-label={t(tooltips.workingDirectory)}
                  title={t(tooltips.workingDirectory)}
                  value={vesselForm.workingDirectory}
                  onChange={(event) => setVesselForm({ ...vesselForm, workingDirectory: event.target.value })}
                  placeholder={t('Optional local checkout path')}
                />
              </div>
            )}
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
        <button type="button" className="btn" onClick={skipRepository} disabled={busy || loading} title={t('Go on to the captain step without a repository. Nothing is registered, and you can add one later under Vessels.')}>
          {t('No Repository Yet')}
        </button>
      </div>
    </form>
  );

  const renderCaptainStep = () => (
    <form onSubmit={handleCaptainSubmit} className="wizard-step-form">
      <h2 className="wizard-step-heading">{t('Choose who answers you')}</h2>
      <p className="wizard-text">
        {t('A captain is an AI coding agent. The one you choose here answers your first question. It must be installed and signed in on the computer that runs it.')}
      </p>

      {needsHarbor && !endpointRuntime && <HarborNeededNote portalUrl={portalUrl} />}

      <div className="wizard-context-strip" title={t('The vessel chosen in the previous step. Your first question is about it.')}>
        <span>{t('Vessel')}</span>
        <strong>{activeVessel?.name ?? t(withoutRepository ? 'No repository yet' : 'No vessel selected')}</strong>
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
                {setupCaptainLabel(captain, t)}
              </option>
            ))}
          </select>
          {selectedCaptain && !canHostExecutive(selectedCaptain) && (
            <div className="wizard-result wizard-result-info" role="status">{cannotHostText(selectedCaptain, t)}</div>
          )}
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
                <option value="ApiEndpoint">{t('API Endpoint')}</option>
              </select>
            </div>
          </div>
          {endpointRuntime && (
            <div className="form-group">
              <label htmlFor="wizard-inference-endpoint" title={t(CAPTAIN_INFERENCE_ENDPOINT_TOOLTIP)}>{t('Inference Endpoint')}</label>
              <select id="wizard-inference-endpoint"
                title={t(CAPTAIN_INFERENCE_ENDPOINT_TOOLTIP)}
                value={captainForm.modelEndpointId}
                onChange={(event) => setCaptainForm({ ...captainForm, modelEndpointId: event.target.value })}
              >
                <option value="">{t('Select an inference endpoint...')}</option>
                {(endpoints ?? []).map((endpoint) => (
                  <option key={endpoint.id} value={endpoint.id}>{endpoint.name} ({endpoint.provider}{endpoint.model ? ' / ' + endpoint.model : ''})</option>
                ))}
              </select>
              {endpoints?.length === 0 && (
                <>
                  <small className="text-dim">{t('No inference endpoints configured. Add one under Configuration > Endpoints first.')}</small>
                  <button type="button" className="btn btn-sm" onClick={() => { onHighlightChange?.([]); onClose(); navigate('/configuration?tab=endpoints'); }}>{t('Open inference endpoints')}</button>
                </>
              )}
            </div>
          )}
          {!endpointRuntime && loginOptions.logins.length > 0 && (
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
        <button type="submit" className="btn btn-primary" disabled={busy || loading || (captainMode === 'existing' && (!selectedCaptain || !canHostExecutive(selectedCaptain)))} title={captainMode === 'existing' ? t('Use the selected captain and go on to your first question.') : t('Create the captain now and go on to your first question.')}>
          {busy ? t('Saving...') : captainMode === 'existing' ? t('Use Captain')
            : planSetupCaptains(captainForm.name || 'x', captainForm.runtime, captainForm.parallelism).length > 1
              ? t('Create {{count}} Captains', { count: planSetupCaptains(captainForm.name || 'x', captainForm.runtime, captainForm.parallelism).length })
              : t('Create Captain')}
        </button>
      </div>
    </form>
  );

  const renderFirstAnswerStep = () => (
    <FirstAnswerPanel
      executive={executive}
      vesselName={activeVessel?.name ?? (withoutRepository ? t('No repository yet') : '-')}
      withoutRepository={withoutRepository}
      question={question}
      onQuestionChange={setQuestion}
      answer={answer}
      note={needsHarbor && activeCaptain?.runtime !== 'ApiEndpoint' ? <HarborNeededNote portalUrl={portalUrl} /> : null}
      ready={Boolean((activeVessel || withoutRepository) && activeCaptain)}
      onAsk={handleAsk}
      onChooseCaptain={() => goTo(3)}
      onOpenConversation={() => finishAndNavigate(conversationPath(answer.conversationId))}
      onOpenVessel={() => finishAndNavigate(`/vessels/${activeVesselId}/onboarding`)}
      onFinish={finish}
    />
  );

  const content = (() => {
    if (current === 0) return renderWelcome();
    if (current === 1) return renderFleetStep();
    if (current === 2) return renderVesselStep();
    if (current === 3) return renderCaptainStep();
    return renderFirstAnswerStep();
  })();

  return (
    <div className="wizard-overlay">
      <div ref={panelRef} className="wizard-container wizard-container-objective" role="dialog" aria-modal="true" aria-label={t('Setup Wizard')}>
        <button type="button" className="wizard-close" onClick={finish} title={t('Close the wizard. What you created stays; open it again from the Dashboard.')} aria-label={t('Close setup wizard')}>
          &times;
        </button>

        <div className="wizard-body">
          <div className="wizard-header">
            <div>
              <div className="wizard-kicker">{t('Setup Wizard')}</div>
              <h1>{t('Set Up Armada')}</h1>
            </div>
            <div className="wizard-step-count" title={t('Where you are in the setup steps. Each step saves as you go, so closing early keeps what you created.')}>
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
            <button className="btn" onClick={finish} title={t('Close the wizard without finishing. It will not open again in this browser unless the server is empty.')}>
              {t('Skip Setup')}
            </button>
            <div className="wizard-actions-right">
              {current > 0 && (
                <button className="btn" onClick={() => goTo(current - 1)} title={t('Return to the previous step. Anything already created is kept.')}>
                  {t('Back')}
                </button>
              )}
              {current < SETUP_FIRST_ANSWER_STEP && (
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
