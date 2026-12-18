/**
 * Pure parts of the setup wizard (components/SetupWizard.tsx), shared with the mobile app: the steps, field help
 * and the captains to create.
 */

export interface WizardStep {
  title: string;
  summary: string;
}

export const SETUP_STEPS: WizardStep[] = [
  { title: 'Start', summary: 'See what you will set up.' },
  { title: 'Fleet', summary: 'Name a group for your repositories.' },
  { title: 'Vessel', summary: 'Add a git repository.' },
  { title: 'Captain', summary: 'Choose an AI agent.' },
  { title: 'First Answer', summary: 'Ask about your repository.' },
];

export const SETUP_FIRST_ANSWER_STEP = SETUP_STEPS.length - 1;

/** What the first step promises, in order. */
export const SETUP_PARTS: WizardStep[] = [
  { title: 'Name a group', summary: 'A fleet is a named group of repositories. One is enough to start.' },
  { title: 'Add a repository', summary: 'Armada calls a git repository a vessel. It works in its own copy, not in your files.' },
  { title: 'Choose an AI agent', summary: 'A captain is an AI coding agent, such as Claude Code or Codex. It must be installed and signed in on the computer that runs it.' },
  { title: 'Ask your first question', summary: 'Your executive is the agent you talk to. Ask it about the repository and read its answer.' },
];

/** English help text of the wizard's fields (translated where shown). */
export const SETUP_TOOLTIPS = {
  fleetSelect: 'The existing fleet the setup vessel joins. A fleet is a named group of related repositories that share defaults and can be targeted together.',
  fleetName: 'Name of the new fleet, a group for related repositories, for example "Web Apps". You can rename it later on the Fleets page.',
  fleetDescription: 'Optional note on what belongs in this fleet. Shown in fleet lists only; captains do not read it.',
  vesselSelect: 'The registered repository (vessel) your first question is about. The default branch is shown in parentheses.',
  vesselName: 'Name for this repository inside Armada, shown in lists and used by captains, for example "web-portal". It does not have to match the repository name.',
  defaultBranch: 'Branch that mission branches are created from and landed back into. Blank uses main.',
  repoUrl: 'Where to clone the repository from: a clone URL such as https://github.com/org/repo.git or git@github.com:org/repo.git, or a local repository path. The Admiral keeps its own bare clone of it.',
  workingDirectory: 'Optional path to your own checkout on the Admiral host, for example /home/me/code/repo. Local Merge lands work here, and readiness checks and the workspace read it. Armada never deletes it.',
  landingMode: 'What happens to finished work. Default follows the server setting; None leaves it on a branch for review; Local Merge merges into the working directory; Merge and Push also pushes; Pull Request opens a PR; Merge Queue queues it.',
  enableModelContext: 'When on, captains save what they learn about the repository (build quirks, layout, test patterns) onto the vessel, and later missions receive it in their prompt.',
  projectContext: 'Optional notes added to every captain prompt for this vessel: what the project is, its architecture, key files, and how to build and test it.',
  styleGuide: 'Optional coding rules added to every captain prompt for this vessel: naming, patterns to use or avoid, and preferred libraries.',
  captainSelect: 'An idle captain to answer your first question. Only captains that are not working right now are listed; runtime and state are shown in parentheses.',
  captainName: 'Name for this captain (an AI coding agent), shown in lists and logs, for example "claude-1".',
  runtime: 'Which coding agent CLI this captain runs, such as Claude Code or Codex. That CLI must be installed and signed in on the machine that runs missions.',
  model: 'Optional model name passed to the runtime, for example sonnet for Claude Code or gpt-5.4-mini for Codex. Blank uses the runtime\'s own default model.',
  systemInstructions: 'Optional instructions added to the prompt of every mission this captain runs, on any vessel. Blank adds nothing.',
  muxEndpoint: 'Name of a saved Mux endpoint (the model server Mux calls), as listed by Mux, for example "local-ollama". Required when the runtime is Mux.',
  question: 'What you want to know about the repository. You can keep the suggested question or write your own.',
};

/** Replaces the item with the same id, or prepends it. */
export function upsertById<T extends { id: string }>(items: T[], item: T): T[] {
  const found = items.some((existing) => existing.id === item.id);
  if (found) return items.map((existing) => (existing.id === item.id ? item : existing));
  return [item, ...items];
}

/** Most captains or slots the setup wizard plans in one step. */
export const MAX_SETUP_PARALLELISM = 16;

export interface PlannedCaptain {
  name: string;
  maxConcurrency: number;
}

/** True for runtimes that serve several missions from one captain (an API endpoint or a Mux endpoint). */
export function isMultiSlotRuntime(runtime: string): boolean {
  return runtime === 'ApiEndpoint' || runtime === 'Mux';
}

/**
 * Captains to create for "how many missions should run at once": one captain with that many slots for an endpoint
 * runtime, or that many single-slot captains (name, name 2, name 3, ...) for a CLI runtime. Clamped to 1..16.
 */
export function planSetupCaptains(name: string, runtime: string, parallelism: number): PlannedCaptain[] {
  const count = Math.min(MAX_SETUP_PARALLELISM, Math.max(1, Math.trunc(Number.isFinite(parallelism) ? parallelism : 1)));
  const base = name.trim();
  if (isMultiSlotRuntime(runtime)) return [{ name: base, maxConcurrency: count }];
  return Array.from({ length: count }, (_, i) => ({ name: i === 0 ? base : `${base} ${i + 1}`, maxConcurrency: 1 }));
}
