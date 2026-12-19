import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import {
  createObjective,
  deleteObjective,
  getObjective,
  importObjectiveFromGitHub,
  listObjectives,
  listCaptains,
  listFleets,
  listPipelines,
  listVessels,
  updateObjective,
} from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type {
  Captain,
  Fleet,
  Objective,
  ObjectiveBacklogState,
  ObjectiveEffort,
  ObjectiveKind,
  ObjectivePriority,
  ObjectiveStatus,
  ObjectiveUpsertRequest,
  Pipeline,
  SelectedPlaybook,
  Vessel,
  WebSocketMessage,
} from 'armada-ai-client/types/models';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { useWebSocket } from '../context/WebSocketContext';
import {
  buildObjectiveDispatchPrompt,
  buildObjectivePlanningPrompt,
  buildObjectiveReleaseNotes,
  joinList,
  joinSuggestedPlaybooks,
  OBJECTIVE_BACKLOG_STATES,
  OBJECTIVE_EFFORTS,
  OBJECTIVE_KINDS,
  OBJECTIVE_PRIORITIES,
  OBJECTIVE_STATUSES,
  splitList,
} from '../lib/backlogUtils';
import {
  createEmptyTagEntry,
  objectivePayloadFromForm,
  parseTagEntries,
  replacePrimaryLinkedId,
  toDateTimeLocalValue,
  type TagEntry,
} from '../lib/backlogForm';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import JsonViewer from '../components/shared/JsonViewer';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { buildObjectiveDuplicatePayload } from '../lib/duplicates';
import { sortByName } from '../lib/sortByName';
import { conversationPath } from '../lib/askNavigation';
import { openPlanningConversation } from '../lib/planningConversation';
import { useDeleteProgress } from '../lib/useDeleteProgress';

/** Fields the backlog editor hydrates. A live event uses this to tell an unsaved edit from the last loaded copy. */
interface ObjectiveEditorSnapshot {
  title: string;
  description: string;
  status: ObjectiveStatus;
  kind: ObjectiveKind;
  category: string;
  priority: ObjectivePriority;
  rank: string;
  backlogState: ObjectiveBacklogState;
  effort: ObjectiveEffort;
  owner: string;
  targetVersion: string;
  dueUtc: string;
  parentObjectiveId: string;
  blockedByObjectiveIds: string[];
  refinementSummary: string;
  suggestedPipelineId: string;
  suggestedPlaybooks: string;
  tagEntries: TagEntry[];
  acceptanceCriteria: string;
  nonGoals: string;
  rolloutConstraints: string;
  evidenceLinks: string;
  fleetIds: string;
  vesselIds: string;
  conversationIds: string;
  voyageIds: string;
  missionIds: string;
  checkRunIds: string;
  releaseIds: string;
  deploymentIds: string;
  incidentIds: string;
}

function objectiveEditorSnapshot(next: Objective): ObjectiveEditorSnapshot {
  return {
    title: next.title,
    description: next.description || '',
    status: next.status,
    kind: next.kind,
    category: next.category || '',
    priority: next.priority,
    rank: String(next.rank),
    backlogState: next.backlogState,
    effort: next.effort,
    owner: next.owner || '',
    targetVersion: next.targetVersion || '',
    dueUtc: toDateTimeLocalValue(next.dueUtc),
    parentObjectiveId: next.parentObjectiveId || '',
    blockedByObjectiveIds: [...(next.blockedByObjectiveIds || [])],
    refinementSummary: next.refinementSummary || '',
    suggestedPipelineId: next.suggestedPipelineId || '',
    suggestedPlaybooks: joinSuggestedPlaybooks(next.suggestedPlaybooks),
    tagEntries: parseTagEntries(next.tags).map((entry) => ({ key: entry.key, value: entry.value })),
    acceptanceCriteria: joinList(next.acceptanceCriteria),
    nonGoals: joinList(next.nonGoals),
    rolloutConstraints: joinList(next.rolloutConstraints),
    evidenceLinks: joinList(next.evidenceLinks),
    fleetIds: joinList(next.fleetIds),
    vesselIds: joinList(next.vesselIds),
    conversationIds: joinList(next.conversationIds),
    voyageIds: joinList(next.voyageIds),
    missionIds: joinList(next.missionIds),
    checkRunIds: joinList(next.checkRunIds),
    releaseIds: joinList(next.releaseIds),
    deploymentIds: joinList(next.deploymentIds),
    incidentIds: joinList(next.incidentIds),
  };
}

function editorSnapshotsMatch(left: ObjectiveEditorSnapshot, right: ObjectiveEditorSnapshot): boolean {
  return JSON.stringify(left) === JSON.stringify(right);
}

function renderRouteLinks(ids: string[], prefix: string | ((id: string) => string), labelMap?: Map<string, string>) {
  if (ids.length < 1) return <span className="text-dim">None</span>;
  return (
    <div style={{ display: 'grid', gap: '0.35rem' }}>
      {ids.map((id) => (
        <div key={`${prefix}-${id}`}>
          <Link to={typeof prefix === 'function' ? prefix(id) : `${prefix}${id}`}>{labelMap?.get(id) || id}</Link>
        </div>
      ))}
    </div>
  );
}

export default function ObjectiveDetail() {
  const { id } = useParams<{ id: string }>();
  const location = useLocation();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { subscribe, reconnectCount } = useWebSocket();
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const deletion = useDeleteProgress();
  const { pushToast } = useNotifications();

  const createMode = id === 'new';
  const canManage = isAdmin || isTenantAdmin;
  const canonicalListPath = '/dispatch?tab=backlog';
  const canonicalItemPath = (objectiveId: string) => `/backlog/${objectiveId}`;
  const isBacklogPath = location.pathname.startsWith('/backlog');

  const [objective, setObjective] = useState<Objective | null>(null);
  const [pendingServerObjective, setPendingServerObjective] = useState<Objective | null>(null);
  const [fleets, setFleets] = useState<Fleet[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [pipelines, setPipelines] = useState<Pipeline[]>([]);
  const [availableObjectives, setAvailableObjectives] = useState<Objective[]>([]);
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [status, setStatus] = useState<ObjectiveStatus>('Draft');
  const [kind, setKind] = useState<ObjectiveKind>('Feature');
  const [category, setCategory] = useState('');
  const [priority, setPriority] = useState<ObjectivePriority>('P2');
  const [rank, setRank] = useState('');
  const [backlogState, setBacklogState] = useState<ObjectiveBacklogState>('Inbox');
  const [effort, setEffort] = useState<ObjectiveEffort>('M');
  const [owner, setOwner] = useState('');
  const [targetVersion, setTargetVersion] = useState('');
  const [dueUtc, setDueUtc] = useState('');
  const [parentObjectiveId, setParentObjectiveId] = useState('');
  const [blockedByObjectiveIds, setBlockedByObjectiveIds] = useState<string[]>([]);
  const [refinementSummary, setRefinementSummary] = useState('');
  const [suggestedPipelineId, setSuggestedPipelineId] = useState('');
  const [suggestedPlaybooks, setSuggestedPlaybooks] = useState('');
  const [tagEntries, setTagEntries] = useState<TagEntry[]>([createEmptyTagEntry()]);
  const [acceptanceCriteria, setAcceptanceCriteria] = useState('');
  const [nonGoals, setNonGoals] = useState('');
  const [rolloutConstraints, setRolloutConstraints] = useState('');
  const [evidenceLinks, setEvidenceLinks] = useState('');
  const [fleetIds, setFleetIds] = useState('');
  const [vesselIds, setVesselIds] = useState('');
  const [conversationIds, setConversationIds] = useState('');
  const [planning, setPlanning] = useState(false);
  const [voyageIds, setVoyageIds] = useState('');
  const [missionIds, setMissionIds] = useState('');
  const [checkRunIds, setCheckRunIds] = useState('');
  const [releaseIds, setReleaseIds] = useState('');
  const [deploymentIds, setDeploymentIds] = useState('');
  const [incidentIds, setIncidentIds] = useState('');
  const [loading, setLoading] = useState(!createMode);
  const [saving, setSaving] = useState(false);
  const [refreshingGitHub, setRefreshingGitHub] = useState(false);
  const [error, setError] = useState('');
  // A failed entity load (for example a stale link) renders an error state instead of an empty editor.
  const [loadFailure, setLoadFailure] = useState<{ id: string | undefined; message: string } | null>(null);
  const [jsonData, setJsonData] = useState<{ open: boolean; title: string; data: unknown }>({ open: false, title: '', data: null });
  const [confirm, setConfirm] = useState<{ open: boolean; title: string; message: string; onConfirm: () => void }>({
    open: false,
    title: '',
    message: '',
    onConfirm: () => {},
  });

  const loadedEditorSnapshotRef = useRef<ObjectiveEditorSnapshot | null>(null);
  const editorSnapshotRef = useRef<ObjectiveEditorSnapshot | null>(null);
  const acceptLiveObjectiveRef = useRef<(next: Objective) => void>(() => {});

  const fleetMap = useMemo(() => new Map(fleets.map((fleet) => [fleet.id, fleet.name])), [fleets]);
  const vesselMap = useMemo(() => new Map(vessels.map((vessel) => [vessel.id, vessel.name])), [vessels]);
  const captainNameById = useMemo(() => new Map(captains.map((captain) => [captain.id, captain.name])), [captains]);
  const linkedFleetIds = useMemo(() => splitList(fleetIds), [fleetIds]);
  const linkedVesselIds = useMemo(() => splitList(vesselIds), [vesselIds]);
  const primaryFleetId = linkedFleetIds[0] || objective?.fleetIds[0] || '';
  const primaryVesselId = linkedVesselIds[0] || objective?.vesselIds[0] || '';
  const currentObjectiveId = objective?.id || (createMode ? '' : id || '');
  const selectableObjectives = useMemo(() => (
    availableObjectives
      .filter((item) => item.id !== currentObjectiveId)
      .slice()
      .sort((left, right) => {
        if (left.rank !== right.rank) return left.rank - right.rank;
        return left.title.localeCompare(right.title);
      })
  ), [availableObjectives, currentObjectiveId]);
  const selectableObjectiveIdSet = useMemo(
    () => new Set(selectableObjectives.map((item) => item.id)),
    [selectableObjectives],
  );
  const missingBlockedObjectiveIds = useMemo(
    () => blockedByObjectiveIds.filter((blockedId) => !selectableObjectiveIdSet.has(blockedId)),
    [blockedByObjectiveIds, selectableObjectiveIdSet],
  );
  const gitHubSourceNumber = objective?.sourceNumber ?? null;
  const gitHubSourceType = objective?.sourceType === 'PullRequest' ? 'PullRequest' : 'Issue';
  const primaryVesselName = primaryVesselId ? vesselMap.get(primaryVesselId) || primaryVesselId : '';
  const hasArmadaActivityLinks = useMemo(() => (
    splitList(conversationIds).length > 0
    || splitList(voyageIds).length > 0
    || splitList(missionIds).length > 0
    || splitList(checkRunIds).length > 0
    || splitList(releaseIds).length > 0
    || splitList(deploymentIds).length > 0
    || splitList(incidentIds).length > 0
  ), [
    checkRunIds,
    deploymentIds,
    incidentIds,
    conversationIds,
    missionIds,
    releaseIds,
    voyageIds,
  ]);
  const fieldHelp = useMemo(() => ({
    title: t('Short headline for the work, shown in backlog lists and reused as the default planning, voyage and release title. Required. Example: Add SSO login.'),
    vessel: t('Main repository this work targets. Planning, dispatch and release drafting from this page use it, and its fleet is linked automatically. Blank means none yet.'),
    status: t('Overall lifecycle: Draft, Scoped, Planned, InProgress, Released, Deployed, Completed, Blocked or Cancelled. Separate from the backlog stage below.'),
    owner: t('Person responsible for the work. Free text for reporting and filtering; it does not have to be an Armada user. Example: jsmith.'),
    description: t('Problem statement or summary of the change. It seeds the prompt when you start planning or open this item in Dispatch.'),
    tagKey: t('Tag name, such as area, team or source. Example: area.'),
    tagValue: t('Value for the tag. Example: billing. Leave blank when the key alone is enough.'),
    refinementSummary: t('Short summary of what refinement found. Apply To Backlog Item overwrites it; it is carried into planning and dispatch prompts.'),
    acceptanceCriteria: t('Conditions that must be true for this work to count as done, one per line. Included in planning and dispatch prompts.'),
    nonGoals: t('Things this work must not do, one per line. Included in prompts to keep captains from going out of scope.'),
    rolloutConstraints: t('Release, ordering or operational limits to respect, one per line. Example: ship behind a feature flag.'),
    evidenceLinks: t('Links that support the work, such as tickets, designs or docs, one per line. Example: https://example.com/spec.'),
    kind: t('Kind of work: Feature, Bug, Refactor, Research, Chore or Initiative. Used for filtering and reporting.'),
    category: t('Optional free-text grouping, such as a product area. Used for filtering and reporting.'),
    priority: t('Urgency band. P0 is the most urgent and P3 the least. Used for sorting and filtering; it does not change mission dispatch order.'),
    backlogState: t('Stage before dispatch: Inbox, Triaged, Refining, ReadyForPlanning, ReadyForDispatch, then Dispatched. Drives the backlog views and counts.'),
    effort: t('Rough size estimate, from XS (tiny) to XL (very large).'),
    rank: t('Position in the backlog. Lower numbers come first; 1 is the top. You can also reorder with the arrows on the Backlog list.'),
    targetVersion: t('Release or milestone this work is aimed at. Optional. Example: 1.2.0.'),
    dueUtc: t('Optional target date. Enter it in your local time; it is stored in UTC. Clear it to remove the due date.'),
    parentObjectiveId: t('Larger backlog item or initiative this one is part of. Optional.'),
    suggestedPipeline: t('Pipeline preselected when you start planning or open this item in Dispatch. None leaves the vessel or fleet pipeline in effect.'),
    blockedByObjectiveIds: t('Other backlog items that must be finished before this one can proceed. Ctrl-click or Cmd-click to select several. Items here show as Blocked.'),
    suggestedPlaybooks: t('Playbooks to preselect in Dispatch, one per line as playbook-id:mode. Modes: InlineFullContent, InstructionWithReference, AttachIntoWorktree.'),
  }), [t]);
  const actionHelp = useMemo(() => ({
    planning: t('Open a conversation about this item on its vessel, with a planning prompt built from its scope ready to send. Needs a vessel.'),
    dispatch: t('Open Dispatch prefilled with this item\'s vessel, pipeline, playbooks and a prompt built from its scope. Nothing runs until you dispatch. Needs a vessel.'),
    release: t('Start a new release draft prefilled with this item\'s title, description and notes. Needs a vessel.'),
    deleteBacklog: t('Delete this backlog item and its history. Linked missions, releases, deployments and incidents are kept. You confirm first.'),
    back: t('Return to the backlog list. Unsaved changes on this page are lost.'),
    save: t('Save every field on this page to the backlog item.'),
  }), [t]);

  function hydrateObjectiveForm(next: Objective) {
    setObjective(next);
    setTitle(next.title);
    setDescription(next.description || '');
    setStatus(next.status);
    setKind(next.kind);
    setCategory(next.category || '');
    setPriority(next.priority);
    setRank(String(next.rank));
    setBacklogState(next.backlogState);
    setEffort(next.effort);
    setOwner(next.owner || '');
    setTargetVersion(next.targetVersion || '');
    setDueUtc(toDateTimeLocalValue(next.dueUtc));
    setParentObjectiveId(next.parentObjectiveId || '');
    setBlockedByObjectiveIds(next.blockedByObjectiveIds || []);
    setRefinementSummary(next.refinementSummary || '');
    setSuggestedPipelineId(next.suggestedPipelineId || '');
    setSuggestedPlaybooks(joinSuggestedPlaybooks(next.suggestedPlaybooks));
    setTagEntries(parseTagEntries(next.tags));
    setAcceptanceCriteria(joinList(next.acceptanceCriteria));
    setNonGoals(joinList(next.nonGoals));
    setRolloutConstraints(joinList(next.rolloutConstraints));
    setEvidenceLinks(joinList(next.evidenceLinks));
    setFleetIds(joinList(next.fleetIds));
    setVesselIds(joinList(next.vesselIds));
    setConversationIds(joinList(next.conversationIds));
    setVoyageIds(joinList(next.voyageIds));
    setMissionIds(joinList(next.missionIds));
    setCheckRunIds(joinList(next.checkRunIds));
    setReleaseIds(joinList(next.releaseIds));
    setDeploymentIds(joinList(next.deploymentIds));
    setIncidentIds(joinList(next.incidentIds));
    const snapshot = objectiveEditorSnapshot(next);
    loadedEditorSnapshotRef.current = snapshot;
    editorSnapshotRef.current = snapshot;
    setPendingServerObjective(null);
  }

  function buildPayload(): ObjectiveUpsertRequest {
    return objectivePayloadFromForm({
      title, description, status, kind, category, priority, rank, backlogState, effort, owner, targetVersion, dueUtc,
      parentObjectiveId, blockedByObjectiveIds, refinementSummary, suggestedPipelineId, suggestedPlaybooks, tagEntries,
      acceptanceCriteria, nonGoals, rolloutConstraints, evidenceLinks, fleetIds, vesselIds, conversationIds,
      voyageIds, missionIds, checkRunIds, releaseIds, deploymentIds, incidentIds,
    });
  }

  function updateTagEntry(index: number, field: keyof TagEntry, value: string) {
    setTagEntries((current) => current.map((entry, entryIndex) => (
      entryIndex === index ? { ...entry, [field]: value } : entry
    )));
  }

  function addTagEntry() {
    setTagEntries((current) => [...current, createEmptyTagEntry()]);
  }

  function formatObjectiveOptionLabel(item: Objective): string {
    const linkedVesselId = item.vesselIds[0] || '';
    const linkedVesselName = linkedVesselId ? vesselMap.get(linkedVesselId) || linkedVesselId : '';
    return linkedVesselName
      ? `${item.title} - ${linkedVesselName} (${item.id})`
      : `${item.title} (${item.id})`;
  }

  function removeTagEntry(index: number) {
    setTagEntries((current) => {
      const next = current.filter((_entry, entryIndex) => entryIndex !== index);
      return next.length > 0 ? next : [createEmptyTagEntry()];
    });
  }

  function handleVesselScopeChange(nextVesselId: string) {
    if (!nextVesselId) {
      setVesselIds('');
      setFleetIds('');
      return;
    }

    setVesselIds(replacePrimaryLinkedId(vesselIds, nextVesselId));
    const selectedVessel = vessels.find((vessel) => vessel.id === nextVesselId);
    if (selectedVessel?.fleetId) {
      setFleetIds(replacePrimaryLinkedId(fleetIds, selectedVessel.fleetId));
      return;
    }

    setFleetIds('');
  }

  useEffect(() => {
    let cancelled = false;

    Promise.all([
      listAll(listFleets),
      listAll(listVessels),
      listAll(listCaptains),
      listAll(listPipelines),
      listAll(listObjectives),
    ]).then(([fleetResult, vesselResult, captainResult, pipelineResult, objectiveResult]) => {
      if (cancelled) return;
      setFleets(fleetResult.objects || []);
      setVessels(sortByName(vesselResult.objects));
      setCaptains(captainResult.objects || []);
      setPipelines(pipelineResult.objects || []);
      setAvailableObjectives(objectiveResult.objects || []);
    }).catch((err: unknown) => {
      if (!cancelled) setError(err instanceof Error ? err.message : t('Failed to load backlog reference data.'));
    });

    return () => { cancelled = true; };
  }, [t]);

  useEffect(() => {
    if (!createMode) return;

    const params = new URLSearchParams(location.search);
    const prefillVesselId = params.get('vesselId') || '';
    const prefillFleetId = vessels.find((vessel) => vessel.id === prefillVesselId)?.fleetId || '';

    if (prefillVesselId) {
      setVesselIds((current) => current || replacePrimaryLinkedId('', prefillVesselId));
    }

    if (prefillFleetId) {
      setFleetIds((current) => current || replacePrimaryLinkedId('', prefillFleetId));
    }
  }, [createMode, location.search, vessels]);

  useEffect(() => {
    if (createMode || !id) return;
    const backlogId = id;
    let mounted = true;

    async function load() {
      try {
        setLoading(true);
        const result = await getObjective(backlogId);
        if (!mounted) return;
        hydrateObjectiveForm(result);
        setError('');
      } catch (err: unknown) {
        if (mounted) setLoadFailure({ id, message: err instanceof Error ? err.message : t('Failed to load backlog item.') });
      } finally {
        if (mounted) setLoading(false);
      }
    }

    void load();
    return () => { mounted = false; };
  }, [createMode, id, t]);

  useEffect(() => {
    const unsubscribe = subscribe((msg: WebSocketMessage) => {
      if (msg.type === 'objective.changed') {
        const payload = msg.data as Objective | undefined;
        if (!payload || payload.id !== objective?.id) return;
        acceptLiveObjectiveRef.current(payload);
      }
    });

    return unsubscribe;
  }, [objective?.id, subscribe]);

  // Changes made while the socket was down sent their events to nobody: read the item again once it is back.
  const firstReconnectCount = useRef(reconnectCount);
  useEffect(() => {
    if (createMode || !id || reconnectCount === firstReconnectCount.current) return undefined;
    let mounted = true;
    getObjective(id).then((next) => { if (mounted) acceptLiveObjectiveRef.current(next); }).catch(() => undefined);
    return () => { mounted = false; };
  }, [createMode, id, reconnectCount]);

  async function handleSave() {
    if (!canManage) return;
    if (!title.trim()) {
      setError(t('Backlog item title is required.'));
      return;
    }

    try {
      setSaving(true);
      const payload = buildPayload();
      if (createMode) {
        const created = await createObjective(payload);
        pushToast('success', t('Backlog item "{{title}}" created.', { title: created.title }));
        navigate(canonicalItemPath(created.id));
        return;
      }

      if (!id) return;
      const updated = await updateObjective(id, payload);
      hydrateObjectiveForm(updated);
      pushToast('success', t('Backlog item "{{title}}" saved.', { title: updated.title }));
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('Save failed.'));
    } finally {
      setSaving(false);
    }
  }

  async function handleRefreshGitHub() {
    if (!objective || !primaryVesselId || !gitHubSourceNumber) return;

    try {
      setRefreshingGitHub(true);
      const refreshed = await importObjectiveFromGitHub({
        objectiveId: objective.id,
        vesselId: primaryVesselId,
        sourceType: gitHubSourceType,
        number: gitHubSourceNumber,
      });
      hydrateObjectiveForm(refreshed);
      pushToast('success', t('Backlog item "{{title}}" refreshed from GitHub.', { title: refreshed.title }));
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('GitHub refresh failed.'));
    } finally {
      setRefreshingGitHub(false);
    }
  }

  function handleDelete() {
    if (!objective || !canManage) return;
    setConfirm({
      open: true,
      title: t('Delete Backlog Item'),
      message: t('Delete "{{title}}"? This removes the backlog item and its objective snapshot history only.', { title: objective.title }),
      onConfirm: async () => {
        setConfirm((current) => ({ ...current, open: false }));
        if (!(await deletion.run({ kind: 'backlogItem', action: () => deleteObjective(objective.id), errorMessage: (err) => err instanceof Error ? err.message : t('Delete failed.') }))) return;
        pushToast('warning', t('Backlog item "{{title}}" deleted.', { title: objective.title }));
        navigate(canonicalListPath);
      },
    });
  }

  async function handleDuplicate() {
    if (!objective || !canManage) return;
    try {
      setSaving(true);
      const created = await createObjective(buildObjectiveDuplicatePayload(objective));
      pushToast('success', t('Backlog item "{{title}}" duplicated.', { title: created.title }));
      navigate(canonicalItemPath(created.id));
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('Duplicate failed.'));
    } finally {
      setSaving(false);
    }
  }

  async function handlePlan() {
    if (!objective || !primaryVesselId) return;
    try {
      setPlanning(true);
      await openPlanningConversation(navigate, {
        title: `${objective.title} Planning`,
        vesselId: primaryVesselId,
        objectiveId: objective.id,
        prompt: buildObjectivePlanningPrompt(objective),
      });
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : t('Failed to open a conversation.'));
    } finally {
      setPlanning(false);
    }
  }

  function currentEditorSnapshot(): ObjectiveEditorSnapshot {
    return {
      title,
      description,
      status,
      kind,
      category,
      priority,
      rank,
      backlogState,
      effort,
      owner,
      targetVersion,
      dueUtc,
      parentObjectiveId,
      blockedByObjectiveIds: [...blockedByObjectiveIds],
      refinementSummary,
      suggestedPipelineId,
      suggestedPlaybooks,
      tagEntries: tagEntries.map((entry) => ({ key: entry.key, value: entry.value })),
      acceptanceCriteria,
      nonGoals,
      rolloutConstraints,
      evidenceLinks,
      fleetIds,
      vesselIds,
      conversationIds,
      voyageIds,
      missionIds,
      checkRunIds,
      releaseIds,
      deploymentIds,
      incidentIds,
    };
  }

  editorSnapshotRef.current = currentEditorSnapshot();
  acceptLiveObjectiveRef.current = (next: Objective) => {
    const loaded = loadedEditorSnapshotRef.current;
    const current = editorSnapshotRef.current;
    if (loaded && current && !editorSnapshotsMatch(current, loaded)) {
      setPendingServerObjective(next);
      return;
    }
    hydrateObjectiveForm(next);
  };

  function reloadPendingServerCopy() {
    if (!pendingServerObjective) return;
    hydrateObjectiveForm(pendingServerObjective);
  }

  if (loading) {
    return (
      <div className="playbook-empty-state">
        <strong>{t('Loading backlog item...')}</strong>
        <span>{t('Refreshing backlog metadata and linked delivery records.')}</span>
      </div>
    );
  }

  if (!createMode && loadFailure && loadFailure.id === id) {
    return (
      <div>
        <PageHeader breadcrumb={[{ label: t('Backlog'), to: canonicalListPath }, { label: id || '' }]} title={id || ''} />
        <ErrorState message={loadFailure.message} />
      </div>
    );
  }

  return (
    <div>
      <PageHeader
        breadcrumb={[
          { label: t('Backlog'), to: canonicalListPath },
          { label: createMode ? t('New Backlog Item') : title },
        ]}
        title={createMode ? t('Create Backlog Item') : title}
        subtitle={
          !createMode && objective ? (
            <div className="backlog-chip-row" style={{ marginTop: '0.35rem' }}>
              <span className={`tag ${objective.kind.toLowerCase()}`} title={t('Kind of work: Feature, Bug, Refactor, Research, Chore or Initiative.')}>{objective.kind}</span>
              <span className={`tag ${objective.priority.toLowerCase()}`} title={t('Priority band. P0 is the most urgent, P3 the least.')}>{objective.priority}</span>
              <span className={`tag ${objective.effort.toLowerCase()}`} title={t('Rough effort estimate, from XS (tiny) to XL (very large).')}>{objective.effort}</span>
              <span title={t('Lifecycle status: Draft, Scoped, Planned, InProgress, Released, Deployed, Completed, Blocked or Cancelled.')}><StatusBadge status={objective.status} /></span>
              <span className={`tag ${objective.backlogState.toLowerCase()}`} title={t('Backlog stage before dispatch: Inbox, Triaged, Refining, ReadyForPlanning, ReadyForDispatch, then Dispatched.')}>{objective.backlogState}</span>
            </div>
          ) : undefined
        }
        actions={
          <>
          {!isBacklogPath && !createMode && objective && (
            <Link className="btn btn-sm" to={canonicalItemPath(objective.id)} title={t('Open this item at its standard /backlog address, the link to bookmark or share.')}>{t('Canonical Backlog Route')}</Link>
          )}
          {!createMode && (
            <button className="btn btn-sm" onClick={() => setJsonData({ open: true, title, data: objective })} title={t('Show the raw backlog item record as the API returns it.')}>
              {t('View JSON')}
            </button>
          )}
          {!createMode && objective && (
            <button className="btn btn-sm" onClick={() => navigate(`/activity?source=history&objectiveId=${encodeURIComponent(objective.id)}`)} title={t('Open History filtered to this item: every mission, release and other event linked to it.')}>
              {t('History')}
            </button>
          )}
          {!createMode && objective?.sourceProvider === 'GitHub' && primaryVesselId && gitHubSourceNumber && (
            <button className="btn btn-sm" disabled={refreshingGitHub} onClick={() => void handleRefreshGitHub()} title={t('Re-read the source issue or pull request from GitHub and update this item\'s title, description and source details.')}>
              {refreshingGitHub ? t('Refreshing...') : t('Refresh GitHub')}
            </button>
          )}
          {!createMode && objective && (
            <button
              className="btn btn-sm"
              disabled={!primaryVesselId || planning}
              title={actionHelp.planning}
              onClick={() => void handlePlan()}
            >
              {planning ? t('Opening...') : t('Plan This')}
            </button>
          )}
          {!createMode && objective && (
            <button
              className="btn btn-sm"
              disabled={!primaryVesselId}
              title={actionHelp.dispatch}
              onClick={() => navigate('/dispatch', {
                state: {
                  fromObjective: true,
                  objectiveId: objective.id,
                  vesselId: primaryVesselId || undefined,
                  pipelineName: pipelines.find((pipeline) => pipeline.id === objective.suggestedPipelineId)?.name,
                  selectedPlaybooks: objective.suggestedPlaybooks || [],
                  prompt: buildObjectiveDispatchPrompt(objective),
                  voyageTitle: objective.title,
                },
              })}
            >
              {t('Open In Dispatch')}
            </button>
          )}
          {!createMode && objective && (
            <button
              className="btn btn-sm"
              disabled={!primaryVesselId}
              title={actionHelp.release}
              onClick={() => navigate('/releases/new', {
                state: {
                  prefill: {
                    vesselId: primaryVesselId || null,
                    title: `${objective.title} Release`,
                    summary: objective.description || null,
                    notes: buildObjectiveReleaseNotes(objective),
                    status: 'Draft',
                  },
                  objectiveIds: [objective.id],
                },
              })}
            >
              {t('Draft Release')}
            </button>
          )}
          {!createMode && canManage && (
            <button className="btn btn-sm" disabled={saving} onClick={() => void handleDuplicate()} title={t('Create a new backlog item copying this one\'s scope and planning details, then open the copy. This item is unchanged.')}>
              {t('Duplicate|verb')}
            </button>
          )}
          {!createMode && canManage && (
            <button className="btn btn-sm btn-danger" onClick={handleDelete} title={actionHelp.deleteBacklog}>
              {t('Delete')}
            </button>
          )}
          </>
        }
      />

      <ErrorModal error={error} onClose={() => setError('')} />
      <JsonViewer open={jsonData.open} title={jsonData.title} data={jsonData.data} onClose={() => setJsonData({ open: false, title: '', data: null })} />
      {deletion.dialog}
      <ConfirmDialog
        open={confirm.open}
        title={confirm.title}
        message={confirm.message}
        onConfirm={confirm.onConfirm}
        onCancel={() => setConfirm((current) => ({ ...current, open: false }))}
      />

      {!canManage && (
        <div className="alert alert-warning" style={{ marginBottom: '1rem' }}>
          {t('You can view backlog items, but only tenant administrators can create or change them.')}
        </div>
      )}

      {pendingServerObjective && (
        <div className="alert alert-warning" role="status" style={{ marginBottom: '1rem' }}>
          <span>{t('A newer copy of this backlog item is on the server. Your unsaved edits are still here.')}</span>
          {' '}
          <button type="button" className="btn btn-sm" onClick={reloadPendingServerCopy}>
            {t('Reload server copy')}
          </button>
        </div>
      )}

      {!createMode && objective && (
        <div className="detail-grid" style={{ marginBottom: '1rem' }}>
          <div className="info-card">
            <span title={t('Position in the backlog. 1 is the top.')}>{t('Rank')}</span>
            <strong>{objective.rank}</strong>
          </div>
          <div className="info-card">
            <span title={t('Person responsible for this work.')}>{t('Owner')}</span>
            <strong>{objective.owner || t('Unassigned')}</strong>
          </div>
          <div className="info-card">
            <span title={t('Number of conversations about this item.')}>{t('Conversations')}</span>
            <strong>{objective.conversationIds.length}</strong>
          </div>
          <div className="info-card">
            <span title={t('Number of releases that include this item.')}>{t('Linked Releases')}</span>
            <strong>{objective.releaseIds.length}</strong>
          </div>
          <div className="info-card">
            <span title={t('Number of incidents linked to this item.')}>{t('Linked Incidents')}</span>
            <strong>{objective.incidentIds.length}</strong>
          </div>
          <div className="info-card">
            <span title={t('When this item was last changed.')}>{t('Last Updated')}</span>
            <strong title={formatDateTime(objective.lastUpdateUtc)}>{formatRelativeTime(objective.lastUpdateUtc)}</strong>
          </div>
        </div>
      )}

      {!createMode && objective?.sourceProvider === 'GitHub' && (
        <div className="card" style={{ marginBottom: '1rem' }}>
          <div className="detail-header" style={{ marginBottom: '0.75rem' }}>
            <h3 title={t('This item was imported from GitHub. Refresh GitHub re-reads it from there.')}>{t('GitHub Source')}</h3>
            <div className="text-dim" title={t('Whether the source is a GitHub issue or a pull request.')}>{objective.sourceType || t('Unknown source')}</div>
          </div>
          <div className="detail-grid">
            <div className="detail-field">
              <span className="detail-label" title={t('System the item was imported from.')}>{t('Provider')}</span>
              <span>{objective.sourceProvider}</span>
            </div>
            <div className="detail-field">
              <span className="detail-label" title={t('Identifier of the issue or pull request in the source system.')}>{t('Source')}</span>
              <span>{objective.sourceId || '-'}</span>
            </div>
            <div className="detail-field">
              <span className="detail-label" title={t('When the source issue or pull request was last changed on GitHub, as of the last import or refresh.')}>{t('Last Source Update')}</span>
              <span>{objective.sourceUpdatedUtc ? formatDateTime(objective.sourceUpdatedUtc) : '-'}</span>
            </div>
            <div className="detail-field">
              <span className="detail-label" title={t('Open the original issue or pull request on GitHub.')}>{t('Source Link')}</span>
              {objective.sourceUrl ? (
                <a href={objective.sourceUrl} target="_blank" rel="noreferrer">{objective.sourceUrl}</a>
              ) : (
                <span>-</span>
              )}
            </div>
          </div>
        </div>
      )}

      {!createMode && objective && (
        <>
          {primaryVesselId ? (
            <div className="alert alert-success backlog-action-note" style={{ marginBottom: '1rem' }}>
              {t('Primary vessel {{vessel}} is linked, so planning, dispatch, and release drafting can start from this backlog item.', { vessel: primaryVesselName })}
            </div>
          ) : null}
          {!primaryVesselId && (
            <div className="alert alert-warning backlog-action-note" style={{ marginBottom: '1rem' }}>
              {t('This backlog item still needs a vessel before planning or dispatch can start.')}
            </div>
          )}
        </>
      )}

      <div className="detail-sections">
        <div className="card detail-section">
          <div className="detail-section-header">
            <h3 title={t('Core details of the work: what it is, where it applies, its status and who owns it.')}>{t('Backlog Item')}</h3>
          </div>
          <div className="detail-form-grid backlog-item-grid">
            <div className="form-field detail-field-full">
              <label title={fieldHelp.title}>{t('Title')}</label>
              <input aria-label={fieldHelp.title}
                value={title}
                onChange={(event) => setTitle(event.target.value)}
                disabled={!canManage}
                placeholder={t('Add feature to improve login')}
                title={fieldHelp.title}
              />
            </div>
            <div className="form-field">
              <label title={fieldHelp.vessel}>{t('Vessel')}</label>
              <select aria-label={fieldHelp.vessel} value={primaryVesselId} onChange={(event) => handleVesselScopeChange(event.target.value)} disabled={!canManage} title={fieldHelp.vessel}>
                <option value="">{t('No vessel selected')}</option>
                {vessels.map((vessel) => (
                  <option key={vessel.id} value={vessel.id}>
                    {vessel.fleetId ? `${vessel.name} (${fleetMap.get(vessel.fleetId) || vessel.fleetId})` : vessel.name}
                  </option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label title={fieldHelp.status}>{t('Status')}</label>
              <select aria-label={fieldHelp.status} value={status} onChange={(event) => setStatus(event.target.value as ObjectiveStatus)} disabled={!canManage} title={fieldHelp.status}>
                {OBJECTIVE_STATUSES.map((value) => (
                  <option key={value} value={value}>{value}</option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label title={fieldHelp.owner}>{t('Owner')}</label>
              <input aria-label={fieldHelp.owner} value={owner} onChange={(event) => setOwner(event.target.value)} disabled={!canManage} title={fieldHelp.owner} />
            </div>
            <div className="form-field detail-field-full">
              <label title={fieldHelp.description}>{t('Description')}</label>
              <textarea aria-label={fieldHelp.description} rows={5} value={description} onChange={(event) => setDescription(event.target.value)} disabled={!canManage} title={fieldHelp.description} />
            </div>
            <div className="form-field detail-field-full">
              <label title={t('Key and value labels for filtering and reporting, such as area: billing. Use + to add a row and the trash icon to remove one.')}>{t('Tags')}</label>
              <div className="tag-entry-list">
                {tagEntries.map((entry, index) => (
                  <div key={`tag-entry-${index}`} className="tag-entry-row">
                    <input aria-label={fieldHelp.tagKey}
                      value={entry.key}
                      onChange={(event) => updateTagEntry(index, 'key', event.target.value)}
                      disabled={!canManage}
                      placeholder={t('Key')}
                      title={fieldHelp.tagKey}
                    />
                    <input aria-label={fieldHelp.tagValue}
                      value={entry.value}
                      onChange={(event) => updateTagEntry(index, 'value', event.target.value)}
                      disabled={!canManage}
                      placeholder={t('Value')}
                      title={fieldHelp.tagValue}
                    />
                    <div className="tag-entry-actions">
                      {index === tagEntries.length - 1 ? (
                        <button
                          type="button"
                          className="icon-btn icon-btn-add"
                          onClick={addTagEntry}
                          disabled={!canManage}
                          aria-label={t('Add tag')}
                          title={t('Add another tag row. Tags are saved when you save the item.')}
                        />
                      ) : (
                        <span className="icon-btn icon-btn-placeholder" aria-hidden="true" />
                      )}
                      <button
                        type="button"
                        className="icon-btn icon-btn-delete"
                        onClick={() => removeTagEntry(index)}
                        disabled={!canManage}
                        aria-label={t('Delete tag')}
                        title={t('Remove this tag. The change is saved when you save the item.')}
                      />
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </div>

        <div className="card detail-section">
          <div className="detail-section-header">
            <h3 title={t('What done looks like and what is out of bounds. These fields are carried into planning and dispatch prompts.')}>{t('Scope')}</h3>
          </div>
          <div className="text-dim backlog-section-note">
            {t('Attach a fleet or vessel above to unlock repository-aware planning, dispatch, and release drafting from this backlog item. Armada adds downstream planning, mission, release, deployment, and incident links later.')}
          </div>
          <div className="detail-form-grid">
            {!createMode && objective && (
              <>
                <div>
                  <h4 title={t('Fleets this item is linked to. Set from the vessel you pick.')}>{t('Linked Fleets')}</h4>
                  {renderRouteLinks(linkedFleetIds, '/fleets/', fleetMap)}
                </div>
                <div>
                  <h4 title={t('Repositories this item is linked to. The first is the primary vessel.')}>{t('Linked Vessels')}</h4>
                  {renderRouteLinks(linkedVesselIds, '/vessels/', vesselMap)}
                </div>
              </>
            )}
            <div className="form-field detail-field-full">
              <label title={fieldHelp.refinementSummary}>{t('Refinement Summary')}</label>
              <textarea aria-label={fieldHelp.refinementSummary} rows={4} value={refinementSummary} onChange={(event) => setRefinementSummary(event.target.value)} disabled={!canManage} title={fieldHelp.refinementSummary} />
            </div>
            <div className="form-field">
              <label title={fieldHelp.acceptanceCriteria}>{t('Acceptance Criteria')}</label>
              <textarea aria-label={fieldHelp.acceptanceCriteria} rows={6} value={acceptanceCriteria} onChange={(event) => setAcceptanceCriteria(event.target.value)} disabled={!canManage} title={fieldHelp.acceptanceCriteria} />
            </div>
            <div className="form-field">
              <label title={fieldHelp.nonGoals}>{t('Non-Goals')}</label>
              <textarea aria-label={fieldHelp.nonGoals} rows={6} value={nonGoals} onChange={(event) => setNonGoals(event.target.value)} disabled={!canManage} title={fieldHelp.nonGoals} />
            </div>
            <div className="form-field detail-field-full">
              <label title={fieldHelp.rolloutConstraints}>{t('Rollout Constraints')}</label>
              <textarea aria-label={fieldHelp.rolloutConstraints} rows={4} value={rolloutConstraints} onChange={(event) => setRolloutConstraints(event.target.value)} disabled={!canManage} title={fieldHelp.rolloutConstraints} />
            </div>
            <div className="form-field detail-field-full">
              <label title={fieldHelp.evidenceLinks}>{t('Evidence Links')}</label>
              <textarea aria-label={fieldHelp.evidenceLinks} rows={4} value={evidenceLinks} onChange={(event) => setEvidenceLinks(event.target.value)} disabled={!canManage} title={fieldHelp.evidenceLinks} />
            </div>
          </div>
        </div>

        <div className="card detail-section">
          <div className="detail-section-header">
            <h3 title={t('Classification, ordering, dates and dependencies used to organize the backlog and to prefill planning and dispatch.')}>{t('Workflow Metadata')}</h3>
          </div>
          <div className="detail-form-grid">
            <div className="form-field">
              <label title={fieldHelp.kind}>{t('Kind')}</label>
              <select aria-label={fieldHelp.kind} value={kind} onChange={(event) => setKind(event.target.value as ObjectiveKind)} disabled={!canManage} title={fieldHelp.kind}>
                {OBJECTIVE_KINDS.map((value) => (
                  <option key={value} value={value}>{value}</option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label title={fieldHelp.category}>{t('Category')}</label>
              <input aria-label={fieldHelp.category} value={category} onChange={(event) => setCategory(event.target.value)} disabled={!canManage} title={fieldHelp.category} />
            </div>
            <div className="form-field">
              <label title={fieldHelp.priority}>{t('Priority')}</label>
              <select aria-label={fieldHelp.priority} value={priority} onChange={(event) => setPriority(event.target.value as ObjectivePriority)} disabled={!canManage} title={fieldHelp.priority}>
                {OBJECTIVE_PRIORITIES.map((value) => (
                  <option key={value} value={value}>{value}</option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label title={fieldHelp.backlogState}>{t('Backlog State')}</label>
              <select aria-label={fieldHelp.backlogState} value={backlogState} onChange={(event) => setBacklogState(event.target.value as ObjectiveBacklogState)} disabled={!canManage} title={fieldHelp.backlogState}>
                {OBJECTIVE_BACKLOG_STATES.map((value) => (
                  <option key={value} value={value}>{value}</option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label title={fieldHelp.effort}>{t('Effort')}</label>
              <select aria-label={fieldHelp.effort} value={effort} onChange={(event) => setEffort(event.target.value as ObjectiveEffort)} disabled={!canManage} title={fieldHelp.effort}>
                {OBJECTIVE_EFFORTS.map((value) => (
                  <option key={value} value={value}>{value}</option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label title={fieldHelp.rank}>{t('Rank')}</label>
              <input aria-label={fieldHelp.rank} type="number" value={rank} onChange={(event) => setRank(event.target.value)} disabled={!canManage} title={fieldHelp.rank} />
            </div>
            <div className="form-field">
              <label title={fieldHelp.targetVersion}>{t('Target Version')}</label>
              <input aria-label={fieldHelp.targetVersion} value={targetVersion} onChange={(event) => setTargetVersion(event.target.value)} disabled={!canManage} title={fieldHelp.targetVersion} />
            </div>
            <div className="form-field">
              <label title={fieldHelp.dueUtc}>{t('Due UTC')}</label>
              <input aria-label={fieldHelp.dueUtc} type="datetime-local" value={dueUtc} onChange={(event) => setDueUtc(event.target.value)} disabled={!canManage} title={fieldHelp.dueUtc} />
            </div>
            <div className="form-field">
              <label title={fieldHelp.parentObjectiveId}>{t('Parent Objective')}</label>
              <select aria-label={fieldHelp.parentObjectiveId} value={parentObjectiveId} onChange={(event) => setParentObjectiveId(event.target.value)} disabled={!canManage} title={fieldHelp.parentObjectiveId}>
                <option value="">{t('No parent objective')}</option>
                {parentObjectiveId && !selectableObjectiveIdSet.has(parentObjectiveId) && (
                  <option value={parentObjectiveId}>{t('Unavailable backlog item ({{id}})', { id: parentObjectiveId })}</option>
                )}
                {selectableObjectives.map((item) => (
                  <option key={item.id} value={item.id}>{formatObjectiveOptionLabel(item)}</option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label title={fieldHelp.suggestedPipeline}>{t('Suggested Pipeline')}</label>
              <select aria-label={fieldHelp.suggestedPipeline} value={suggestedPipelineId} onChange={(event) => setSuggestedPipelineId(event.target.value)} disabled={!canManage} title={fieldHelp.suggestedPipeline}>
                <option value="">{t('None')}</option>
                {pipelines.map((pipeline) => (
                  <option key={pipeline.id} value={pipeline.id}>{pipeline.name}</option>
                ))}
              </select>
            </div>
            <div className="form-field detail-field-full">
              <label title={fieldHelp.blockedByObjectiveIds}>{t('Blocked By Objectives')}</label>
              <select aria-label={fieldHelp.blockedByObjectiveIds}
                multiple
                size={Math.min(Math.max(selectableObjectives.length + missingBlockedObjectiveIds.length, 4), 8)}
                value={blockedByObjectiveIds}
                onChange={(event) => setBlockedByObjectiveIds(Array.from(event.target.selectedOptions, (option) => option.value))}
                disabled={!canManage || (selectableObjectives.length === 0 && missingBlockedObjectiveIds.length === 0)}
                title={fieldHelp.blockedByObjectiveIds}
              >
                {missingBlockedObjectiveIds.map((blockedId) => (
                  <option key={`blocked-missing-${blockedId}`} value={blockedId}>
                    {t('Unavailable backlog item ({{id}})', { id: blockedId })}
                  </option>
                ))}
                {selectableObjectives.map((item) => (
                  <option key={item.id} value={item.id}>{formatObjectiveOptionLabel(item)}</option>
                ))}
              </select>
            </div>
            <div className="form-field detail-field-full">
              <label title={fieldHelp.suggestedPlaybooks}>{t('Suggested Playbooks')}</label>
              <textarea aria-label={fieldHelp.suggestedPlaybooks} rows={4} value={suggestedPlaybooks} onChange={(event) => setSuggestedPlaybooks(event.target.value)} disabled={!canManage} placeholder={t('playbook-id:InlineFullContent')} title={fieldHelp.suggestedPlaybooks} />
            </div>
          </div>
        </div>

        {!createMode && objective && hasArmadaActivityLinks && (
          <div className="card detail-section">
            <div className="detail-section-header">
              <h3 title={t('Work Armada has linked to this item automatically. Click an ID to open it.')}>{t('Armada Links')}</h3>
            </div>
            <div className="text-dim backlog-section-note">
              {t('Armada records these automatically as planning, execution, release, deployment, and incident work references this backlog item.')}
            </div>
            <div className="detail-form-grid">
              {objective.conversationIds.length > 0 && (
                <div>
                  <h4 title={t('Conversations about this item, including the planning and refinement sessions of earlier releases.')}>{t('Conversations')}</h4>
                  {renderRouteLinks(objective.conversationIds, (conversationId) => conversationPath(conversationId))}
                </div>
              )}
              {objective.voyageIds.length > 0 && (
                <div>
                  <h4 title={t('Voyages dispatched for this item.')}>{t('Voyages')}</h4>
                  {renderRouteLinks(objective.voyageIds, '/voyages/')}
                </div>
              )}
              {objective.missionIds.length > 0 && (
                <div>
                  <h4 title={t('Missions created for this item.')}>{t('Missions')}</h4>
                  {renderRouteLinks(objective.missionIds, '/missions/')}
                </div>
              )}
              {objective.checkRunIds.length > 0 && (
                <div>
                  <h4 title={t('Check runs (builds, tests and similar) linked to this item.')}>{t('Checks')}</h4>
                  {renderRouteLinks(objective.checkRunIds, '/checks/')}
                </div>
              )}
              {objective.releaseIds.length > 0 && (
                <div>
                  <h4 title={t('Releases that include this item.')}>{t('Releases')}</h4>
                  {renderRouteLinks(objective.releaseIds, '/releases/')}
                </div>
              )}
              {objective.deploymentIds.length > 0 && (
                <div>
                  <h4 title={t('Deployments that shipped this item.')}>{t('Deployments')}</h4>
                  {renderRouteLinks(objective.deploymentIds, '/deployments/')}
                </div>
              )}
              {objective.incidentIds.length > 0 && (
                <div>
                  <h4 title={t('Incidents linked to this item.')}>{t('Incidents')}</h4>
                  {renderRouteLinks(objective.incidentIds, '/incidents/')}
                </div>
              )}
            </div>
          </div>
        )}

      </div>

      <div className="detail-footer">
        <button className="btn btn-secondary" onClick={() => navigate(canonicalListPath)} title={actionHelp.back}>
          {t('Back')}
        </button>
        {canManage && (
          <button className="btn btn-primary" disabled={saving} onClick={() => void handleSave()} title={actionHelp.save}>
            {saving ? t('Saving...') : createMode ? t('Create Backlog Item') : t('Save Changes')}
          </button>
        )}
      </div>
    </div>
  );
}
