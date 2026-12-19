import type { CaptainTarget, Duty, MissionDispatchRequest, MissionMode, ScratchWorkspace, WorkspaceKind } from 'armada-ai-client/types/models';

// Where work runs: a repository, a directory of files or nowhere. Shared by the clients. Pure; every string is a catalog key.

export const WORKSPACE_KINDS: readonly WorkspaceKind[] = ['Dock', 'Scratch', 'None'];

export const WORKSPACE_KIND_TEXT: Record<WorkspaceKind, string> = { Dock: 'A repository', Scratch: 'Files, no repository', None: 'Just an answer' };

export const WORKSPACE_KIND_HELP_TEXT: Record<WorkspaceKind, string> = {
  Dock: 'Changes code in a vessel and lands it as the vessel says.',
  Scratch: 'Works in a directory of its own, with no repository. Files worth keeping are stored as artifacts on the mission.',
  None: 'Answers with text. A longer answer can be stored as an artifact on the mission.',
};

/** Whether a mission has a repository, and so a vessel, a branch and something to land. Missing means an older record: yes. */
export function usesRepository(work: { workspaceKind?: WorkspaceKind | string | null }): boolean {
  return !work.workspaceKind || work.workspaceKind === 'Dock';
}

/** What Dispatch knows about work that needs no repository. */
export interface FreeDispatchDraft {
  kind: Exclude<WorkspaceKind, 'Dock'>;
  prompt: string;
  title: string;
  priority: number;
  employee: string;
  duty: Duty | null;
  template: string;
  seedArtifactIds: string[];
  persistent: boolean;
  captainTarget: CaptainTarget | null;
  mode?: MissionMode;
}

/** The mission a dispatch without a repository creates: POST /api/v1/missions, never a voyage. */
export function buildFreeDispatch(draft: FreeDispatchDraft): MissionDispatchRequest {
  const task = draft.prompt.trim();
  const workspace = {
    ...(draft.template.trim() ? { template: draft.template.trim() } : {}),
    ...(draft.seedArtifactIds.length > 0 ? { seedArtifactIds: draft.seedArtifactIds } : {}),
    ...(draft.persistent && draft.employee ? { persistent: true } : {}),
  };
  return {
    title: draft.title.trim() || task.split('\n')[0].substring(0, 80).trim(), description: task, priority: draft.priority, workspaceKind: draft.kind,
    ...(draft.mode && draft.mode !== 'Implementation' ? { mode: draft.mode } : {}),
    ...(draft.employee ? { employee: draft.employee } : {}), ...(draft.employee && draft.duty ? { duty: draft.duty } : {}),
    ...(draft.kind === 'Scratch' && Object.keys(workspace).length > 0 ? { workspace } : {}),
    ...(draft.captainTarget ? { captainTarget: draft.captainTarget } : {}),
  };
}

export const SCRATCH_KIND_TEXT: Record<ScratchWorkspace['kind'], string> = { Mission: 'One mission\'s', Persistent: 'An employee\'s own', Ephemeral: 'Removed when its mission ends' };
export const SCRATCH_STATUS_TEXT: Record<ScratchWorkspace['status'], string> = { Pending: 'Not made yet', Ready: 'Ready', Cleaned: 'Cleaned up', Failed: 'Could not be made' };

/** The file browser of a scratch workspace. */
export function scratchHref(id: string): string {
  return `/workspace/scratch/${encodeURIComponent(id)}`;
}

/** What an agent wrote for a person: its output without the lines and the record it writes for Armada. */
export function answerText(output: string | null | undefined): string {
  const text = output ?? '';
  const record = text.indexOf('[ARMADA:SUBMISSION]');
  return (record < 0 ? text : text.slice(0, record)).split('\n').filter((line) => !/^\s*\[ARMADA:[A-Z_]+\]/.test(line)).join('\n').trim();
}
