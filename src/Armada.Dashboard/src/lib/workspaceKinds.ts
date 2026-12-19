import type { Mission, WorkspaceKind } from 'armada-ai-client/types/models';

// Where a mission works, in words (English catalog keys). Work without a repository has no vessel, branch or landing, so a
// client leaves those fields out instead of showing them empty.

/** Where a mission of each kind works. */
export const WORKSPACE_TEXT: Record<WorkspaceKind, string> = {
  Dock: 'A worktree of its repository',
  Scratch: 'A directory of its own, without a repository',
  None: 'No files: it works with tools and answers in text',
};

/** Whether a mission works in a repository. An older server does not say, and there every mission does. */
export function worksInRepository(mission: Pick<Mission, 'workspaceKind'>): boolean {
  return mission.workspaceKind !== 'Scratch' && mission.workspaceKind !== 'None';
}
