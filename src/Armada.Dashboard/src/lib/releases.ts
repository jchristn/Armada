import type {
  HostToolchain, PackageRegistry, PropagationHoldReason, PropagationTargetState, PublishIntentState, RegistryKind, Release, ReleaseApproval, ReleaseApprovalLine, ReleaseCondition, ReleaseConditionResult, ReleasePreview, ReleasePublisher,
  ReleaseRun, ReleaseRunState, ReleaseStage, ReleaseWorkflowState, VersionBump, VesselReleaseSettings,
} from 'armada-ai-client/types/models';
import type { BadgeIcon, BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';
import { REGISTRIES_PATH, registryHref } from './registries';
import { VAULT_PATH } from './secrets';

// The release pipeline in words: its stages, what holds it up and where that is fixed, the approval card and the checklist of a
// vessel. Shared by the clients. Pure; every string is an English catalog key.

export const RELEASES_PATH = '/delivery?tab=releases';

export function releaseHref(id: string): string {
  return `/releases/${encodeURIComponent(id)}`;
}

export interface Badge { text: string; tone: BadgeTone; icon: BadgeIcon }

/** The stages in order. */
export const RELEASE_STAGES: readonly ReleaseStage[] = ['Prepare', 'ApproveVersion', 'BuildAndTest', 'Verify', 'Publish', 'Confirm', 'TagAndNotes', 'Propagate'];

export const RELEASE_STAGE_TEXT: Record<ReleaseStage, { name: string; detail: string }> = {
  None: { name: 'Not started', detail: 'It has not started.' },
  Prepare: { name: 'Prepare', detail: 'An employee reads the changes, proposes a version and writes the notes.' },
  ApproveVersion: { name: 'Approve the version', detail: 'A person approves the number. Nobody else can.' },
  BuildAndTest: { name: 'Build and test', detail: 'Armada writes the version into the files, builds, tests and packs.' },
  Verify: { name: 'Check', detail: 'Another employee, who did not build it, checks the result.' },
  Publish: { name: 'Publish', detail: 'The files go to each registry. This cannot be undone.' },
  Confirm: { name: 'Confirm', detail: 'Armada asks each registry for the version and installs it once.' },
  TagAndNotes: { name: 'Tag', detail: 'The tag is pushed.' },
  Propagate: { name: 'Update dependents', detail: 'Repositories that use the packages get an update.' },
  Finished: { name: 'Finished', detail: 'Nothing is left to do.' },
};

export const RELEASE_RUN_BADGE: Record<ReleaseRunState, Badge> = {
  Running: { text: 'Under way', tone: 'running', icon: 'spinner' },
  WaitingForPerson: { text: 'Waits for a person', tone: 'warning', icon: 'clock' },
  Completed: { text: 'Finished', tone: 'success', icon: 'check' },
  Failed: { text: 'Failed', tone: 'failed', icon: 'x' },
  Cancelled: { text: 'Cancelled', tone: 'cancelled', icon: 'stop' },
};

export type StageStanding = 'done' | 'now' | 'stopped' | 'later' | 'skipped';

/** Where each stage stands. A dry run stops before Publish, so what comes after never runs. */
export function stageStandings(run: Pick<ReleaseRun, 'stage' | 'state' | 'dryRun'>): { stage: ReleaseStage; standing: StageStanding }[] {
  const at = run.stage === 'Finished' ? RELEASE_STAGES.length : RELEASE_STAGES.indexOf(run.stage);
  const publish = RELEASE_STAGES.indexOf('Publish');
  return RELEASE_STAGES.map((stage, index) => {
    if (run.dryRun && index > publish) return { stage, standing: 'skipped' };
    // Nothing landed since the last release: the run ended in the first stage and the others never ran.
    if (run.state === 'Completed' && run.stage === 'Prepare') return { stage, standing: index === at ? 'done' : 'skipped' };
    if (index < at || run.state === 'Completed') return { stage, standing: 'done' };
    if (index > at) return { stage, standing: run.state === 'Cancelled' ? 'skipped' : 'later' };
    return { stage, standing: run.state === 'Failed' || run.state === 'Cancelled' ? 'stopped' : 'now' };
  });
}

export const STAGE_STANDING_TEXT: Record<StageStanding, string> = { done: 'Done', now: 'Now', stopped: 'Stopped here', later: 'Later', skipped: 'Left out' };

/** Whether a person can let a stopped release try again, go on as it is, or end. */
export function releaseActions(run: Pick<ReleaseRun, 'stage' | 'state' | 'dryRun'>): { retry: boolean; accept: boolean; cancel: boolean } {
  const stopped = run.state === 'Failed' || (run.state === 'WaitingForPerson' && run.stage !== 'ApproveVersion');
  return { retry: stopped, accept: stopped && (run.stage === 'Publish' || run.stage === 'Confirm'), cancel: run.state !== 'Completed' && run.state !== 'Cancelled' };
}

export const VERSION_BUMP_TEXT: Record<VersionBump, string> = { Patch: 'Fixes only', Minor: 'Something new', Major: 'Breaks callers' };

/** When each number is the right one. Before 1.0.0 a higher first number is also the promise of stability. */
export function alternativeText(t: Translate, line: Pick<ReleaseApprovalLine, 'reference'>, currentVersion: string | null | undefined): string {
  const early = !!currentVersion && /^0\./.test(currentVersion);
  if (!currentVersion) return line.reference === 'Major' ? t('A first version that keeps its promises to callers from now on.') : t('A first version that callers should expect to change.');
  if (line.reference === 'Patch') return t('If callers notice nothing but fixes.');
  if (line.reference === 'Minor') return early ? t('If something was added or changed. Before 1.0.0, changes that break callers move this number too.') : t('If something was added and nothing breaks callers.');
  return early ? t('If callers are promised stability from now on.') : t('If something breaks callers.');
}

/** A version such as 1.4.0 or 2.0.0-rc.1. The server decides. */
export function versionError(version: string): string | null {
  return /^v?\d+(\.\d+){1,2}([-+][0-9A-Za-z.+-]+)?$/.test(version.trim()) ? null : 'Type a version such as 1.4.0 or 2.0.0-rc.1.';
}

/** The lines of a card by what they say, changes that break callers first. */
export function approvalParts(approval: Pick<ReleaseApproval, 'lines'>) {
  const of = (...kinds: ReleaseApprovalLine['kind'][]) => approval.lines.filter((line) => kinds.includes(line.kind)).sort((a, b) => a.ordinal - b.ordinal);
  const more = of('Note').map((line) => /^(\d+) more changes are not listed here\.$/.exec(line.detail ?? '')).find(Boolean);
  return { alternatives: of('Alternative'), breaking: of('Breaking'), features: of('Feature'), fixes: of('Fix'), others: of('Other'), packages: of('Package'), files: of('File'), unlisted: more ? Number(more[1]) : 0 };
}

/** The ids of the registries a card publishes to or withdraws from. */
export function approvalRegistryIds(approval: Pick<ReleaseApproval, 'lines'>): string[] {
  return [...new Set(approval.lines.filter((line) => line.kind === 'Package' && line.reference).map((line) => line.reference as string))];
}

export const APPROVAL_STATE_BADGE: Record<ReleaseApproval['state'], Badge> = {
  Open: { text: 'Waits for you', tone: 'pending', icon: 'clock' }, Approved: { text: 'Approved', tone: 'success', icon: 'check' }, Rejected: { text: 'Rejected', tone: 'failed', icon: 'x' },
  Stale: { text: 'Out of date', tone: 'cancelled', icon: 'alert' }, Closed: { text: 'Closed', tone: 'cancelled', icon: 'stop' },
};

/** Each condition of a publish, when it holds and when it does not. `{{registry}}` is the registry it is about. */
export const RELEASE_CONDITION_TEXT: Record<ReleaseCondition, { holds: string; missing: string }> = {
  PublishAuthority: { holds: 'The employee may publish to {{registry}}.', missing: 'The employee may not publish to {{registry}} yet.' },
  ApprovedVersion: { holds: 'A person approved the version.', missing: 'No person approved the version yet.' },
  VerifyPass: { holds: 'Another employee checked the result.', missing: 'No other employee has checked the result yet.' },
  SeparateEmployees: { holds: 'One employee publishes and another one checks.', missing: 'Two employees are needed: one with the duty Release and another one with the duty Judge.' },
  ArtifactHashes: { holds: 'The files are the ones that were checked.', missing: 'The files are not the ones that were checked.' },
  RegistryGrant: { holds: 'The key for {{registry}} reaches the employee.', missing: 'The employee has not been given the key for {{registry}}.' },
  PublishIntent: { holds: 'This release holds the version at {{registry}}.', missing: 'This release does not hold the version at {{registry}}.' },
  RegistryUsable: { holds: '{{registry}} can be used.', missing: '{{registry}} cannot be used now.' },
  PublishingHost: { holds: 'The host can publish.', missing: 'The release settings or the host stop it.' },
  CommandPolicy: { holds: 'The publish command is the one that was set.', missing: 'The publish command was changed.' },
  NotDryRun: { holds: 'It publishes.', missing: 'A dry run publishes nothing.' },
};

export function conditionText(t: Translate, result: Pick<ReleaseConditionResult, 'condition' | 'holds'>, registryName: string): string {
  const text = RELEASE_CONDITION_TEXT[result.condition];
  return text ? t(result.holds ? text.holds : text.missing, { registry: registryName || t('the registry') }) : result.condition;
}

export interface FixLink { href: string; label: string }

export function releaseSettingsHref(vesselId: string): string {
  return `/vessels/${encodeURIComponent(vesselId)}#release-settings`;
}

/** The form that gives an employee a permission, opened on one kind. */
export function givePermissionHref(employeeId: string, kind: string, registryId?: string | null): string {
  return `/employees/${encodeURIComponent(employeeId)}?tab=authority&give=${encodeURIComponent(kind)}${registryId ? `&registry=${encodeURIComponent(registryId)}` : ''}`;
}

/** The form that gives an employee a secret, opened with what is known. */
export function giveSecretHref(choice: { secretId?: string | null; employeeId?: string | null; registryId?: string | null; vesselId?: string | null }): string {
  const entries = { secret: choice.secretId, employee: choice.employeeId, registry: choice.registryId, vessel: choice.vesselId };
  const query = Object.entries(entries).filter(([, value]) => value).map(([name, value]) => `&${name}=${encodeURIComponent(value as string)}`).join('');
  return `${VAULT_PATH}&give=1${query}`;
}

/** The screen that fixes an unmet condition, or null when nobody can do anything before the release moves on. */
export function conditionFix(result: Pick<ReleaseConditionResult, 'condition' | 'registryId'>, context: { vesselId: string; employeeId?: string | null; secretId?: string | null }): FixLink | null {
  switch (result.condition) {
    case 'SeparateEmployees': return { href: '/organization?tab=employees', label: 'Open Employees' };
    case 'PublishAuthority': return context.employeeId ? { href: givePermissionHref(context.employeeId, 'Publish', result.registryId), label: 'Let it publish' } : { href: '/organization?tab=employees', label: 'Open Employees' };
    case 'RegistryGrant': return { href: giveSecretHref({ secretId: context.secretId, employeeId: context.employeeId, registryId: result.registryId, vesselId: context.vesselId }), label: 'Give it the key' };
    case 'RegistryUsable': return result.registryId ? { href: registryHref(result.registryId), label: 'Open the registry' } : { href: REGISTRIES_PATH, label: 'Open Registries' };
    case 'PublishingHost': return { href: releaseSettingsHref(context.vesselId), label: 'Open the release settings' };
    default: return null;
  }
}

/** The command that each step of a preview runs. The server names the steps in English; a publish names its package. */
export function commandLabel(t: Translate, label: string): string {
  const publish = /^Publish (.+?)( \(Armada pushes it\))?$/.exec(label);
  if (publish) return publish[2] ? t('Publish {{package}} (Armada pushes it)', { package: publish[1] }) : t('Publish {{package}}', { package: publish[1] });
  return RELEASE_COMMAND_TEXT.includes(label) ? t(label) : label;
}

export const RELEASE_COMMAND_TEXT: readonly string[] = ['Write the version', 'Write the changelog', 'Build', 'Test', 'Package', 'Smoke test', 'Push the tag', 'Start the workflow'];

/** The tool of each kind of registry that Armada looks for on a host, or null when it looks for none. */
export const REGISTRY_TOOL: Record<RegistryKind, string | null> = { NuGet: 'dotnet', Npm: 'npm', PyPi: 'twine', Oci: null, GitHubReleases: 'gh', VsCodeMarketplace: null, OpenVsx: null };

/** The host that builds and publishes: a Publish stage always runs where the Admiral runs. */
export const PUBLISHING_HOST_ID = 'admiral';

/** The tools this release needs and its host lacks. Nothing is claimed about a host that was never asked. */
export function missingTools(registries: readonly Pick<PackageRegistry, 'kind'>[], toolchains: readonly HostToolchain[]): string[] {
  const known = toolchains.filter((entry) => entry.hostId === PUBLISHING_HOST_ID);
  const needed = new Set(registries.map((registry) => REGISTRY_TOOL[registry.kind]).filter((tool): tool is string => !!tool));
  return [...needed].filter((tool) => known.some((entry) => entry.tool === tool && !entry.available));
}

export type ChecklistKey = 'people' | 'authority' | 'registry' | 'secret' | 'commands' | 'versions' | 'host';

/** One line of Ready To Publish. `met` is null for something worth knowing that stops nothing. */
export interface ChecklistLine {
  key: ChecklistKey;
  met: boolean | null;
  /** English, translate with t(params). */
  text: string;
  params?: Record<string, string>;
  /** What the server said about it, when it does not hold. */
  detail?: string;
  fix: FixLink | null;
}

export interface ChecklistInput {
  preview: ReleasePreview;
  /** Every registry of the tenant; those of the vessel are picked here. */
  registries: readonly PackageRegistry[];
  settings: Pick<VesselReleaseSettings, 'locations'> | null;
  toolchains: readonly HostToolchain[];
  publisher: ReleasePublisher;
}

/** The registries a vessel publishes to. */
export function registriesOf(registries: readonly PackageRegistry[], vesselId: string): PackageRegistry[] {
  return registries.filter((registry) => registry.enabled && registry.packages.some((entry) => entry.vesselId === vesselId));
}

/** What a vessel needs before its first release, each unmet line with the screen that fixes it. */
export function readyChecklist(input: ChecklistInput): ChecklistLine[] {
  const { preview, settings, toolchains } = input;
  const agent = input.publisher === 'Agent';
  const used = registriesOf(input.registries, preview.vesselId);
  const nameOf = (id: string | null | undefined) => input.registries.find((registry) => registry.id === id)?.name ?? '';
  const lines: ChecklistLine[] = [];
  const add = (key: ChecklistKey, condition: ReleaseCondition) => {
    const results = preview.conditions.filter((result) => result.condition === condition);
    // What holds for every registry is one line; what is missing is a line for each.
    const open = results.filter((result) => !result.holds);
    const shown = condition === 'SeparateEmployees' ? open.slice(0, 1) : open;
    for (const result of shown) {
      const registry = input.registries.find((entry) => entry.id === result.registryId);
      lines.push({ key, met: false, text: RELEASE_CONDITION_TEXT[condition].missing, params: { registry: nameOf(result.registryId) }, detail: condition === 'RegistryUsable' || /: /.test(result.message) ? result.message : undefined, fix: conditionFix(result, { vesselId: preview.vesselId, employeeId: preview.employeeId, secretId: registry?.secretId }) });
    }

    if (open.length === 0 && results.length > 0) lines.push({ key, met: true, text: RELEASE_CONDITION_TEXT[condition].holds, params: { registry: [...new Set(results.map((result) => nameOf(result.registryId)).filter(Boolean))].join(', ') }, fix: null });
  };

  add('people', 'SeparateEmployees');
  add('authority', 'PublishAuthority');
  if (used.length === 0) lines.push({ key: 'registry', met: agent ? null : true, text: agent ? 'It publishes to no registry, so a release only makes a tag.' : 'The workflow publishes.', fix: agent ? { href: REGISTRIES_PATH, label: 'Open Registries' } : null });
  else add('registry', 'RegistryUsable');
  if (agent) add('secret', 'RegistryGrant');
  if (agent) {
    const packs = preview.commands.some((command) => command.stage === 'BuildAndTest' && (command.label === 'Package' || command.label === 'Build'));
    const profiles: FixLink = { href: '/configuration?tab=workflow-profiles', label: 'Open Workflow Profiles' };
    if (used.length > 0) lines.push(packs ? { key: 'commands', met: true, text: 'The workflow profile has commands that build the packages.', fix: null } : { key: 'commands', met: false, text: 'The workflow profile has no command that builds the packages.', fix: profiles });
    const places = settings?.locations.length ?? 0;
    lines.push(places > 0 ? { key: 'versions', met: true, text: 'Armada knows where the version is written.', fix: null }
      : { key: 'versions', met: null, text: 'No file is known to hold the version. Only the tag will name it.', fix: { href: releaseSettingsHref(preview.vesselId), label: 'Open the release settings' } });
  }

  const host = preview.conditions.find((result) => result.condition === 'PublishingHost' && !result.holds);
  const lacks = agent ? missingTools(used, toolchains) : [];
  if (host && agent) lines.push({ key: 'host', met: false, text: RELEASE_CONDITION_TEXT.PublishingHost.missing, detail: host.message, fix: conditionFix(host, { vesselId: preview.vesselId }) });
  else if (lacks.length > 0) lines.push({ key: 'host', met: false, text: 'The Admiral\'s computer publishes, and it lacks: {{tools}}.', params: { tools: lacks.join(', ') }, fix: { href: `${REGISTRIES_PATH}#tools`, label: 'See the tools' } });
  else lines.push({ key: 'host', met: true, text: agent ? 'The Admiral\'s computer publishes.' : 'GitHub publishes, in the workflow of the repository.', fix: null });
  return lines;
}

export const RELEASE_PUBLISHERS: readonly ReleasePublisher[] = ['Agent', 'WorkflowDispatch', 'WorkflowOnTag'];

export const RELEASE_PUBLISHER_TEXT: Record<ReleasePublisher, { name: string; detail: string }> = {
  Agent: { name: 'An employee', detail: 'An employee with the duty Release builds and publishes, with a key from the vault.' },
  WorkflowDispatch: { name: 'A workflow that Armada starts', detail: 'Armada starts a GitHub workflow on the release branch. The registry can trust that workflow, so no key is stored.' },
  WorkflowOnTag: { name: 'A workflow that the tag starts', detail: 'Armada pushes the tag, and the workflow that listens for it publishes. Protect the tags: pushing one is publishing.' },
};

export const WORKFLOW_STATE_BADGE: Record<ReleaseWorkflowState, Badge> = {
  Claimed: { text: 'Starting', tone: 'pending', icon: 'clock' }, Started: { text: 'Started', tone: 'running', icon: 'spinner' }, Running: { text: 'Under way', tone: 'running', icon: 'spinner' },
  Succeeded: { text: 'Finished', tone: 'success', icon: 'check' }, Failed: { text: 'Failed', tone: 'failed', icon: 'x' },
};

/** Where a claim on a version stands. */
export const PUBLISH_INTENT_BADGE: Record<PublishIntentState, Badge & { detail: string }> = {
  Intent: { text: 'Held', tone: 'pending', icon: 'clock', detail: 'This release holds the version. Nothing is known to be pushed.' },
  Pushed: { text: 'Pushed', tone: 'running', icon: 'check', detail: 'It was pushed. The registry has not confirmed it yet.' },
  Confirmed: { text: 'Published', tone: 'success', icon: 'check', detail: 'The registry serves what was built.' },
  Partial: { text: 'Partly pushed', tone: 'warning', icon: 'alert', detail: 'Part of it is at the registry.' },
  Abandoned: { text: 'Given up', tone: 'cancelled', icon: 'stop', detail: 'Nothing was pushed, and the version is free again.' },
  Burned: { text: 'Used up', tone: 'failed', icon: 'x', detail: 'The registry removed this version and never takes it again.' },
};

/** The page of a published version, for the public registries that have one. */
export function packagePageUrl(registry: Pick<PackageRegistry, 'kind' | 'url'> | null | undefined, name: string, version: string): string | null {
  if (!registry || !version) return null;
  const host = (() => { try { return new URL(registry.url).hostname; } catch { return ''; } })();
  const [id, number] = [name.split('/').map(encodeURIComponent).join('/'), encodeURIComponent(version)];
  if (registry.kind === 'NuGet' && host === 'api.nuget.org') return `https://www.nuget.org/packages/${id}/${number}`;
  if (registry.kind === 'Npm' && host === 'registry.npmjs.org') return `https://www.npmjs.com/package/${name.split('/').map((part) => encodeURIComponent(part).replace(/^%40/, '@')).join('/')}/v/${number}`;
  if (registry.kind === 'PyPi' && host === 'pypi.org') return `https://pypi.org/project/${id}/${number}/`;
  if (registry.kind === 'OpenVsx' && host === 'open-vsx.org') return `https://open-vsx.org/extension/${name.split('.').map(encodeURIComponent).join('/')}/${number}`;
  if (registry.kind === 'VsCodeMarketplace') return `https://marketplace.visualstudio.com/items?itemName=${encodeURIComponent(name)}`;
  return null;
}

export const PROPAGATION_TARGET_BADGE: Record<PropagationTargetState, Badge> = {
  Waiting: { text: 'Waits', tone: 'pending', icon: 'clock' }, Running: { text: 'Under way', tone: 'running', icon: 'spinner' }, Updated: { text: 'Updated', tone: 'success', icon: 'check' },
  Failed: { text: 'Failed', tone: 'failed', icon: 'x' }, Skipped: { text: 'Left out', tone: 'skipped', icon: 'skip' }, LeftForPerson: { text: 'Left for you', tone: 'warning', icon: 'alert' },
};

/** Why an update was left for a person. */
export const PROPAGATION_HOLD_TEXT: Record<PropagationHoldReason, string> = {
  Cycle: 'These repositories depend on each other, so updating one would ask for an update of the other without end.',
  PropagatesBack: 'Its update could lead back to the repository that was released.',
  PipelinePublishes: 'Its pipeline publishes, and an update never releases anything by itself.',
};

/** Whether a release can be proposed for withdrawal: something is at a registry and nothing moves. */
export function canWithdraw(run: Pick<ReleaseRun, 'state' | 'dryRun'> | null, intents: readonly { state: PublishIntentState }[]): boolean {
  return !!run && !run.dryRun && run.state !== 'Running' && intents.some((intent) => intent.state === 'Pushed' || intent.state === 'Confirmed' || intent.state === 'Partial');
}

/** The version a release is about, as far as it is known. */
export function releaseVersionOf(run: Pick<ReleaseRun, 'approvedVersion' | 'proposedVersion'> | null, release?: Pick<Release, 'version'> | null): string {
  return run?.approvedVersion ?? run?.proposedVersion ?? release?.version ?? '';
}
