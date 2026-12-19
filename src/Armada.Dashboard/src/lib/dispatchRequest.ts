/**
 * Pure logic of the Dispatch page, shared by the dashboard and the mobile app: which pipeline steps get a captain
 * picker, how the per-step assignments are seeded from employee defaults, how a dispatch prefill (from a vessel,
 * workspace, incident, or backlog item) is described, and the createVoyage request it sends.
 */
import type {
  CaptainAssignmentOverride,
  CaptainTarget,
  CaptainTier,
  Employee,
  Pipeline,
  SelectedPlaybook,
  VoyageCreateRequest,
} from 'armada-ai-client/types/models';

/** A captain choice for one pipeline step. */
export interface StepAssignment {
  captainId: string | null;
  fallbackTier: CaptainTier | null;
  strictCaptain?: boolean;
}

/** Where a dispatch was opened from, with the draft it carries (the dashboard passes it as router state). */
export interface DispatchPrefillState {
  fromWorkspace?: boolean;
  fromIncident?: boolean;
  fromObjective?: boolean;
  fromVessel?: boolean;
  /** Opened from a black box entry's Draft Armada fix mission. */
  fromBlackBox?: boolean;
  objectiveId?: string;
  vesselId?: string;
  pipelineName?: string;
  prompt?: string;
  selectedPlaybooks?: SelectedPlaybook[];
  voyageTitle?: string;
  /** A pipeline composed for this one piece of work; it runs by its id and is in no list. */
  composedPipeline?: Pick<Pipeline, 'id' | 'name' | 'stages'>;
}

/** The wildcard step: with no explicit pipeline one captain choice applies to every step. */
export const ALL_STEPS_EMPLOYEE = '*';

/** The distinct employees of a pipeline's stages, in stage order. */
export function pipelineStepEmployees(pipeline: Pick<Pipeline, 'stages'> | null | undefined): string[] {
  if (!pipeline) return [];
  return Array.from(new Set(pipeline.stages.slice().sort((a, b) => a.order - b.order).map((s) => s.employeeName)));
}

/** The steps that get a captain picker: the pipeline's employees, or the single wildcard step. */
export function effectiveStepEmployees(stepEmployees: string[]): string[] {
  return stepEmployees.length > 0 ? stepEmployees : [ALL_STEPS_EMPLOYEE];
}

/** Keeps existing step choices and seeds new steps with the employee's default captain. */
export function seedStepAssignments(
  current: Record<string, StepAssignment>,
  stepEmployees: string[],
  employees: Employee[],
): Record<string, StepAssignment> {
  const next: Record<string, StepAssignment> = {};
  for (const employeeName of stepEmployees) {
    if (current[employeeName]) {
      next[employeeName] = current[employeeName];
    } else {
      const employee = employees.find((p) => p.name === employeeName);
      next[employeeName] = { captainId: employee?.captainPriorities?.length ? null : employee?.defaultCaptainId ?? null, fallbackTier: null };
    }
  }
  return next;
}

/** Whether a prefill should be applied at all. */
export function hasDispatchPrefill(prefill: DispatchPrefillState | null | undefined): boolean {
  return !!(prefill?.fromWorkspace || prefill?.fromIncident || prefill?.fromObjective || prefill?.fromVessel || prefill?.fromBlackBox || prefill?.composedPipeline);
}

/** The English notice shown above a prefilled draft (none for a plain vessel prefill). */
export function dispatchPrefillNotice(prefill: DispatchPrefillState | null | undefined): string | null {
  if (prefill?.fromBlackBox) return 'Prefilled from a black box entry: an Armada fix mission on the Armada vessel. Review the brief below and dispatch when ready.';
  if (prefill?.fromObjective) return 'Prefilled from a backlog item. Review the scoped draft below and dispatch when ready.';
  if (prefill?.fromIncident) return 'Prefilled from an incident. Review the hotfix draft below and dispatch when ready.';
  if (prefill?.fromWorkspace) return 'Prefilled from Workspace selection. Review the scoped draft below and dispatch when ready.';
  return null;
}

/** The step choices that override routing (a captain or a fallback tier). */
export function captainAssignmentOverrides(assignments: Record<string, StepAssignment>): CaptainAssignmentOverride[] {
  return Object.entries(assignments)
    .filter(([, assignment]) => assignment.captainId || assignment.fallbackTier)
    .map(([employeeName, assignment]) => ({ employeeName, captainId: assignment.captainId, fallbackTier: assignment.fallbackTier, ...(assignment.captainId && assignment.strictCaptain ? { strictCaptain: true } : {}) }));
}

export interface DispatchDraft {
  vesselId: string;
  prompt: string;
  priority: number;
  voyageTitle: string;
  objectiveId: string;
  pipeline: string;
  /** Id of a pipeline composed for this dispatch; wins over the name. */
  pipelineId?: string;
  selectedPlaybooks: SelectedPlaybook[];
  stepAssignments: Record<string, StepAssignment>;
  /** Title used when several tasks are dispatched and no title was given (translated by the caller). */
  multiTaskTitle: string;
  /** Mission mode; Implementation (the server default) is omitted from the request. */
  mode?: 'Implementation' | 'Audit' | 'Research';
  /** Who runs the work (1.6.0, from the captain target picker); null or absent keeps 1.5.0 routing. */
  captainTarget?: CaptainTarget | null;
}

/** The createVoyage request for a dispatch draft (one task: the trimmed prompt). */
export function buildDispatchVoyageRequest(draft: DispatchDraft): VoyageCreateRequest {
  const tasks = [draft.prompt.trim()];
  const captainAssignments = captainAssignmentOverrides(draft.stepAssignments);
  const title = draft.voyageTitle.trim() || (tasks.length > 1 ? draft.multiTaskTitle : tasks[0].substring(0, 80));
  const missions = tasks.map((task) => ({
    vesselId: draft.vesselId,
    title: task.substring(0, 80),
    description: task,
    priority: draft.priority,
    ...(draft.mode && draft.mode !== 'Implementation' ? { mode: draft.mode } : {}),
  }));
  return {
    title,
    vesselId: draft.vesselId,
    missions,
    ...(draft.objectiveId ? { objectiveId: draft.objectiveId } : {}),
    ...(draft.pipelineId ? { pipelineId: draft.pipelineId } : draft.pipeline ? { pipeline: draft.pipeline } : {}),
    ...(draft.selectedPlaybooks.length > 0 ? { selectedPlaybooks: draft.selectedPlaybooks } : {}),
    ...(captainAssignments.length > 0 ? { captainAssignments } : {}),
    ...(draft.captainTarget ? { captainTarget: draft.captainTarget } : {}),
  };
}

/** Parses the Priority field like the page: anything that is not a number falls back to 100. */
export function parseDispatchPriority(value: string): number {
  return parseInt(value, 10) || 100;
}
