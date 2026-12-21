/*
 * Every kind of Armada record the native resource views cover, grouped by sidebar view: Backlog, Fleet Actions,
 * Delivery (releases, deployments, environments, incidents, runbooks, checks), the organization (employees,
 * organization/employeeSpec.ts), Configuration (pipelines, playbooks, prompt templates, workflow and project profiles, skills, model endpoints), Activity (events) and
 * System (Harbors, docks, CLI permission rules, tenants, users, credentials, battery packs). Calls go through the
 * shared dashboard client.
 */

import * as vscode from 'vscode';
import * as api from 'armada-ai-client';
import type { FailureCause, Harbor, Objective, UsageCost } from 'armada-ai-client/types/models';
import { listAll } from 'armada-ai-client/paging';
import { CreateField, ResourceRecord, ResourceSpec, rowsOf } from './resourceSpec';
import { buildObjectivePlanningPrompt } from '@dashboard/lib/backlogUtils';
import { canRollBackDeployment, canVerifyDeployment } from '@dashboard/lib/deploymentActs';
import { buildHistoryTimelineQuery } from '@dashboard/lib/historyExport';
import * as host from '../../transport/hostClient';
import { HOST_PLATFORM_LABELS, LOGIN_MODE_TEXT, runtimeLabel } from '@dashboard/lib/runtimeLogins';
import { t, tf } from '../../i18n';
import { HARNESS_RUNTIMES, loginKey, loginOptionLabel, runtimeLoginDescription, statusText, usageText } from '../ops/captainTargets';
import { drainResultText, terminalResultText } from '../ops/loginCommands';
import { humanize } from '../ops/presentation';
import { costText } from '../ops/usageCost';
import { employeeSpec } from '../organization/employeeSpec';
import { STAGES_HINT } from '../organization/organizationText';

/** Interactive helpers the catalog's actions need. */
export interface CatalogDeps {
  /** Multi-select vessel picker; undefined when cancelled. */
  pickVessels(title: string): Promise<string[] | undefined>;
  /** Single captain picker; undefined when cancelled. */
  pickCaptain(title: string): Promise<string | undefined>;
  /** Single vessel picker; undefined when cancelled. */
  pickVessel(title: string): Promise<string | undefined>;
  /** Opens a conversation with the built-in executive about some work, with a planning prompt as its draft. */
  openPlanningConversation(request: { title: string; vesselId: string; objectiveId?: string; prompt: string }): Promise<void>;
}

const recent = { maxResults: 200 };
/** Causes a failure rule can assign (FailureCause without None, which a rule may not set). */
const RULE_CAUSES: FailureCause[] = ['Protocol', 'InstructionFollowing', 'ToolUse', 'Context', 'Capability', 'NotTheModel', 'Unknown', 'Mixed', 'OwnershipViolation'];
const str = (r: ResourceRecord, k: string): string => (typeof r[k] === 'string' ? (r[k] as string) : '');
const id = (r: ResourceRecord): string => String(r.id ?? '');

/** The first message of a conversation that plans a backlog item (the dashboard's Plan This). */
export function planningPrompt(r: ResourceRecord): string {
  return buildObjectivePlanningPrompt(r as unknown as Objective);
}
const asRecord = (value: unknown): ResourceRecord => (value && typeof value === 'object' ? (value as ResourceRecord) : {});
const join = (...parts: Array<string | false | null | undefined>): string => parts.filter(Boolean).join(' · ');

async function comment(title: string): Promise<string | undefined> {
  return vscode.window.showInputBox({ title, prompt: t('Comment (optional)'), ignoreFocusOut: true });
}

const L = {
  captainLoginHint: loginKey('The runtime login the captain runs as. It must be on the captain\'s host and use the captain\'s runtime. Host default login uses whatever the host user is signed into.'),
  captainEditLoginHint: loginKey('Only runtime logins of this captain\'s runtime on its host are listed. Applies from its next launch.'),
  runtimeLogin: loginKey('Runtime login'),
  hostDefault: loginKey('Host default login'),
  missingLogin: loginKey('{{id}} (cannot be read: choose a login again)'),
  harbor: loginKey('Host'),
  harborHint: loginKey('The computer the login lives on: the Admiral host, or a Harbor. Credentials never leave it.'),
  admiralHost: loginKey('Admiral host'),
  notConnected: loginKey('not connected'),
  modeLabel: loginKey('How it signs in'),
  modeOwn: loginKey('A directory of its own (sign in to a new account)'),
  modeHostDefault: loginKey('The host default login'),
  modeApiKey: loginKey('API key'),
  configDirectory: loginKey('Config directory'),
  configDirectoryHint: loginKey('Optional: empty picks a managed directory on the host.'),
  maxMissions: loginKey('Most missions at once'),
  maxMissionsHint: loginKey('Optional, 1 to 64, across every captain on the login.'),
  verify: loginKey('Verify'),
  verified: loginKey('Armada: checked {{name}}: {{status}}.'),
  verifiedAs: loginKey('Armada: checked {{name}}: {{status}} as {{account}}.'),
  openTerminal: loginKey('Open Sign-in Terminal on Host'),
  noTerminalHarbor: loginKey('Armada: the login\'s Harbor cannot open a terminal from here: it is not connected or is older than 1.6.0. Use Copy Sign-in Command and run it in a terminal on that host, then choose Verify.'),
  noTerminalAdmiral: loginKey('Armada: the Admiral host cannot open a terminal from here. Turn on "Open sign-in terminals on the Admiral desktop" in Settings when the Admiral runs in a desktop session, or use Copy Sign-in Command and run it in a terminal on the host, then choose Verify.'),
  showSignIn: loginKey('Show Sign-in Commands'),
  signInCommands: loginKey('Sign-in commands'),
  copySignIn: loginKey('Copy Sign-in Command'),
  noSignIn: loginKey('Armada: this login has no sign-in command. Open it in the browser for the steps.'),
  copied: loginKey('Armada: sign-in command for {{platform}} ({{shell}}) copied. Run it in a terminal on the login\'s host, then choose Verify.'),
  importCurrent: loginKey('Import Current Login'),
  importConfirm: loginKey('Copy the host\'s current {{runtime}} login into "{{name}}"? The original is never moved or changed.'),
  setApiKey: loginKey('Set API Key...'),
  apiKeyTitle: loginKey('API key for {{name}}'),
  apiKeyPrompt: loginKey('Written on the login\'s host with owner-only access; Armada keeps only the last four characters.'),
  apiKeyStored: loginKey('Armada: API key ending {{preview}} stored.'),
  showUsage: loginKey('Show Usage'),
  usage: loginKey('Runtime login usage'),
  showCaptains: loginKey('Show Captains'),
  captainsOnLogin: loginKey('Captains on this login'),
  drain: loginKey('Drain'),
  drainConfirm: loginKey('Stop new missions on "{{name}}"? Running missions finish. Reactivate it to use it again.'),
  reactivate: loginKey('Reactivate'),
  deleteUnbind: loginKey('Delete and Unbind Captains'),
  deleteNoCaptains: loginKey('Delete "{{name}}"? No captain uses it.'),
  deleteCaptains: loginKey('Delete "{{name}}"? {count, plural, one {This captain goes} other {These # captains go}} back to the host default login: {{captains}}.'),
  andMore: loginKey('{{names}} and {{more}} more'),
  apiKeyEnding: loginKey('API key ending {{preview}}'),
  drainedStatus: loginKey('Inactive'),
};

/**
 * A runtime login as its page shows it: account first, product and platform names, translated mode and status, and
 * the allowance left on each limit in words instead of the usage JSON. Tenant and user ids are left out.
 */
export function presentRuntimeLogin(r: ResourceRecord): ResourceRecord {
  const usage = r.usage && typeof r.usage === 'object' ? (r.usage as Record<string, unknown>) : undefined;
  const limits = usage ? [usageText({ fiveHourUsedPercent: usage.fiveHourUsedPercent, stale: usage.stale }), usageText({ weeklyUsedPercent: usage.weeklyUsedPercent, stale: usage.stale })].filter(Boolean).join('; ') : '';
  const platform = str(r, 'hostPlatform');
  const mode = str(r, 'mode');
  return {
    id: r.id,
    account: r.accountEmail,
    name: r.name !== r.accountEmail ? r.name : '',
    accountOrganization: r.accountOrganization,
    accountPlan: r.accountPlan,
    runtime: runtimeLabel(str(r, 'runtime')),
    mode: mode ? t((LOGIN_MODE_TEXT as Record<string, string>)[mode] ?? mode) : '',
    host: str(r, 'hostName') || str(r, 'harborId') || t(L.admiralHost),
    hostPlatform: platform && platform !== 'Unknown' ? (HOST_PLATFORM_LABELS as Record<string, string>)[platform] ?? platform : '',
    configDirectory: r.configDirectory,
    credential: r.hasApiKey ? tf(L.apiKeyEnding, { preview: str(r, 'apiKeyPreview') || '****' }) : '',
    status: [statusText(str(r, 'status') || null), str(r, 'statusDetail')].filter(Boolean).join(': '),
    usage: limits,
    active: r.active,
    maxConcurrentMissions: r.maxConcurrentMissions,
    loginExpiresUtc: r.loginExpiresUtc,
    lastVerifiedUtc: r.lastVerifiedUtc,
    lastRenewedUtc: r.lastRenewedUtc,
    lastRenewalOutcome: r.lastRenewalOutcome,
    renewalFailureStreak: r.renewalFailureStreak || undefined,
    createdUtc: r.createdUtc,
    notes: r.notes,
  };
}

/** The captain form's runtime login select: the host default login, then each login with its runtime and status. */
export function captainLoginField(logins: Array<Pick<host.RuntimeLogin, 'id' | 'name' | 'accountEmail' | 'runtime' | 'status' | 'harborId'>>, current = '', hint = L.captainLoginHint): CreateField {
  const options = [{ value: '', label: t(L.hostDefault) }, ...logins.map((l) => ({ value: l.id, label: loginOptionLabel(l) }))];
  if (current && !options.some((o) => o.value === current)) options.push({ value: current, label: tf(L.missingLogin, { id: current }) });
  return { key: 'loginId', label: L.runtimeLogin, type: 'select', value: current, options, hint };
}

/**
 * The logins a captain may bind (UX1-T51): its runtime, on the host it launches on (HarborId equal to its
 * LaunchHarborId, or the Admiral host without one), active ones first, then by account.
 */
export function loginsForCaptain<T extends Pick<host.RuntimeLogin, 'runtime' | 'harborId' | 'active' | 'accountEmail' | 'name'>>(logins: T[], runtime: string, launchHarborId: string | null | undefined): T[] {
  const who = (l: T): string => l.accountEmail || l.name;
  return logins
    .filter((l) => l.runtime === runtime && (l.harborId ?? '') === (launchHarborId ?? ''))
    .sort((a, b) => Number(b.active !== false) - Number(a.active !== false) || who(a).localeCompare(who(b)));
}

/** The confirmation of Delete and Unbind Captains, naming the captains that go back to the host default login. */
export function deleteLoginConfirm(name: string, captains: string[], total: number): string {
  if (!total) return tf(L.deleteNoCaptains, { name });
  const shown = captains.slice(0, 10);
  const more = total - shown.length;
  const list = more > 0 ? tf(L.andMore, { names: shown.join(', '), more }) : shown.join(', ');
  return tf(L.deleteCaptains, { name, count: total, captains: list });
}

/** The catalog. */
export function resourceCatalog(deps: CatalogDeps): ResourceSpec[] {
  return [
    // Fleet and captains: listed in the Fleet and Captains views, edited here.
    {
      key: 'vessel', label: 'Vessel', plural: 'Vessels', icon: 'repo', view: 'configuration', hidden: true,
      list: async () => rowsOf(await listAll(api.listVessels)),
      get: async (i) => asRecord(await api.getVessel(i)),
      create: (d) => api.createVessel(d as never),
      update: (i, d) => api.updateVessel(i, d as never),
      remove: (i) => api.deleteVessel(i),
      readOnly: ['hasGitHubTokenOverride', 'gitHubTokenOverride'],
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'repoUrl', label: 'Repository URL', type: 'text', required: true, placeholder: 'https://github.com/org/repo.git' },
        { key: 'defaultBranch', label: 'Default branch', type: 'text', value: 'main', required: true },
        { key: 'localPath', label: 'Local path', type: 'text', hint: 'Optional: an existing clone on the Admiral host.' },
      ],
      actions: [
        { label: 'Show Git Status', showResult: 'Git status', run: (r) => api.getVesselGitStatus(id(r)) },
        { label: 'Show Recent Commits', showResult: 'Recent commits', run: (r) => api.getVesselCommits(id(r), { limit: 50 }) },
        { label: 'Show Readiness', showResult: 'Readiness', run: (r) => api.getVesselReadiness(id(r)) },
        { label: 'Show Health', showResult: 'Health', run: (r) => api.getVesselHealth(id(r)) },
        { label: 'Show Concurrency', showResult: 'Concurrency', run: (r) => api.getVesselConcurrency(id(r)) },
        { label: 'Show Reservations', showResult: 'Reservations', run: (r) => api.listVesselReservations(id(r), { maxResults: 200 }) },
      ],
      route: (r) => `/vessels/${id(r)}`,
    },
    {
      key: 'fleet', label: 'Fleet', plural: 'Fleets', icon: 'folder-library', view: 'configuration', hidden: true,
      list: async () => rowsOf(await listAll(api.listFleets)),
      get: async (i) => asRecord(await api.getFleet(i)),
      create: (d) => api.createFleet(d as never),
      update: (i, d) => api.updateFleet(i, d as never),
      remove: (i) => api.deleteFleet(i),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'description', label: 'Description', type: 'textarea' },
      ],
      route: (r) => `/fleets/${id(r)}`,
    },
    {
      key: 'captain', label: 'Captain', plural: 'Captains', icon: 'person', view: 'configuration', hidden: true,
      list: async () => rowsOf(await listAll(api.listCaptains)),
      get: async (i) => asRecord(await api.getCaptain(i)),
      create: (d) => api.createCaptain(d as never),
      // An empty login select means the host default login: an explicit null unbinds the captain.
      update: (i, d) => api.updateCaptain(i, (d.loginId === '' ? { ...d, loginId: null } : d) as never),
      remove: (i) => api.deleteCaptain(i),
      readOnly: ['state', 'processId', 'recoveryAttempts', 'lastHeartbeatUtc', 'activeMissionIds', 'activeMissionCount', 'currentSessionId', 'usageCaptureActive', 'supportsPlanningSessions', 'planningSessionSupportReason', 'login', 'launchHarborId', 'launchesOnAdmiral'],
      // A new captain launches on the Admiral host, so its login picker offers the Admiral host's logins.
      prepareCreateFields: async (fields) => {
        const logins = await host.listAllRuntimeLogins({ admiralHostOnly: true });
        return fields.map((f) => (f.key === 'loginId' ? captainLoginField(logins) : f));
      },
      // Editing offers only the logins of the captain's runtime on the host it launches on.
      prepareEditFields: async (fields, record) => {
        if (!fields.some((f) => f.key === 'loginId')) return fields;
        const runtime = str(record, 'runtime');
        const logins = loginsForCaptain(await host.listAllRuntimeLogins({ runtime }), runtime, str(record, 'launchHarborId') || null);
        return fields.map((f) => (f.key === 'loginId' ? { ...f, ...captainLoginField(logins, str(record, 'loginId'), L.captainEditLoginHint) } : f));
      },
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'runtime', label: 'Runtime', type: 'select', value: 'ClaudeCode', options: [...HARNESS_RUNTIMES, 'ApiEndpoint'].map((v) => ({ value: v, label: runtimeLabel(v) })) },
        { key: 'model', label: 'Model', type: 'text', hint: 'Optional; the runtime default when empty.' },
        { key: 'loginId', label: L.runtimeLogin, type: 'select', value: '', options: [{ value: '', label: t(L.hostDefault) }], hint: L.captainLoginHint },
        { key: 'systemInstructions', label: 'System instructions', type: 'textarea' },
      ],
      actions: [{
        label: 'Evaluate (Quick)',
        confirm: (r) => tf('Run a quick evaluation of "{{name}}"? It sends a few probe prompts to the model.', { name: str(r, 'name') }),
        run: async (r) => {
          const run = await api.evaluateCaptain(id(r), 'Quick');
          void vscode.window.showInformationMessage(`Armada: ${tf('Evaluation of "{{name}}" started (see Activity, Evaluations).', { name: str(r, 'name') })}`);
          return run;
        },
      }],
      route: (r) => `/captains/${id(r)}`,
    },
    {
      // Runtime logins (1.6.0): the vendor accounts captains run as. Credentials stay on the login's host.
      key: 'runtimeLogin', label: 'Runtime Login', plural: 'Logins', icon: 'key', view: 'configuration',
      // Rows carry the host's name (the Harbor's, or "Admiral host") so the tree never shows a bare Harbor id.
      list: async () => {
        const [logins, harbors] = await Promise.all([host.listAllRuntimeLogins({ includeUsage: true }), api.listHarbors().catch(() => [] as Harbor[])]);
        return logins.map((l) => ({ ...l, hostName: l.harborId ? harbors.find((h) => h.id === l.harborId)?.name ?? l.harborId : t(L.admiralHost) })) as unknown as ResourceRecord[];
      },
      get: async (i) => asRecord(await host.getRuntimeLogin(i)),
      create: (d) => host.createRuntimeLogin(d as host.RuntimeLoginRequest),
      update: (i, d) => host.updateRuntimeLogin(i, d as host.RuntimeLoginRequest),
      remove: (i) => host.deleteRuntimeLogin(i),
      editable: ['name', 'configDirectory', 'maxConcurrentMissions', 'notes', 'active'],
      // Verify, sign-in, open-terminal, import, API key, drain and every write are TenantAdmin on the server.
      writeAdminOnly: true,
      describe: (r) => runtimeLoginDescription(r),
      present: presentRuntimeLogin,
      presentStatus: (r) => (r.active === false ? t(L.drainedStatus) : statusText(str(r, 'status') || null)),
      // The host is a select of the Admiral host and every enabled Harbor, never a typed Harbor id.
      prepareCreateFields: async (fields) => {
        const harbors = await api.listHarbors().catch(() => [] as Harbor[]);
        const options = [{ value: '', label: t(L.admiralHost) }, ...harbors.filter((h) => h.enabled !== false).map((h) => ({ value: h.id, label: h.connectionStatus === 'Connected' ? h.name || h.id : `${h.name || h.id} (${t(L.notConnected)})` }))];
        return fields.map((f) => (f.key === 'harborId' ? { ...f, options } : f));
      },
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true, placeholder: 'Personal' },
        { key: 'runtime', label: 'Runtime', type: 'select', value: 'ClaudeCode', options: HARNESS_RUNTIMES.map((v) => ({ value: v, label: runtimeLabel(v) })) },
        { key: 'harborId', label: L.harbor, type: 'select', value: '', options: [{ value: '', label: t(L.admiralHost) }], hint: L.harborHint },
        { key: 'mode', label: L.modeLabel, type: 'select', value: 'ConfigDirectory', options: [{ value: 'ConfigDirectory', label: t(L.modeOwn) }, { value: 'HostDefault', label: t(L.modeHostDefault) }, { value: 'ApiKey', label: t(L.modeApiKey) }] },
        { key: 'configDirectory', label: L.configDirectory, type: 'text', placeholder: '~/.armada/logins/personal', hint: L.configDirectoryHint },
        { key: 'maxConcurrentMissions', label: L.maxMissions, type: 'number', kind: 'number', hint: L.maxMissionsHint },
        { key: 'notes', label: 'Notes', type: 'textarea' },
      ],
      actions: [
        {
          label: L.verify,
          adminOnly: true,
          run: async (r) => {
            const login = await host.verifyRuntimeLogin(id(r));
            void vscode.window.showInformationMessage(login.accountEmail ? tf(L.verifiedAs, { name: login.name, status: statusText(login.status), account: login.accountEmail }) : tf(L.verified, { name: login.name, status: statusText(login.status) }));
            return login;
          },
        },
        {
          label: L.openTerminal,
          adminOnly: true,
          when: (r) => str(r, 'mode') !== 'ApiKey',
          run: async (r) => {
            const signIn = await host.getRuntimeLoginSignIn(id(r));
            if (!signIn.canOpenTerminal) {
              void vscode.window.showWarningMessage(t(str(r, 'harborId') ? L.noTerminalHarbor : L.noTerminalAdmiral));
              return undefined;
            }
            const result = await host.openRuntimeLoginTerminal(id(r));
            const text = terminalResultText(str(r, 'name'), result);
            if (result.opened) void vscode.window.showInformationMessage(`Armada: ${text}`);
            else void vscode.window.showWarningMessage(`Armada: ${text}`);
            return undefined;
          },
        },
        { label: L.showSignIn, adminOnly: true, when: (r) => str(r, 'mode') !== 'ApiKey', showResult: L.signInCommands, run: (r) => host.getRuntimeLoginSignIn(id(r)) },
        {
          label: L.copySignIn,
          adminOnly: true,
          when: (r) => str(r, 'mode') !== 'ApiKey',
          run: async (r) => {
            const signIn = await host.getRuntimeLoginSignIn(id(r));
            const command = signIn.commands[0]?.command;
            if (!command) {
              void vscode.window.showWarningMessage(signIn.notes[0] ? `Armada: ${signIn.notes[0]}` : t(L.noSignIn));
              return undefined;
            }
            await vscode.env.clipboard.writeText(command);
            void vscode.window.showInformationMessage(tf(L.copied, { platform: signIn.hostPlatform, shell: signIn.commands[0].shell }));
            return undefined;
          },
        },
        {
          label: L.importCurrent,
          adminOnly: true,
          when: (r) => str(r, 'mode') === 'ConfigDirectory',
          confirm: (r) => tf(L.importConfirm, { runtime: runtimeLabel(str(r, 'runtime')), name: str(r, 'name') }),
          run: (r) => host.importRuntimeLogin(id(r), { source: 'CurrentLogin' }),
        },
        {
          label: L.setApiKey,
          adminOnly: true,
          when: (r) => str(r, 'mode') === 'ApiKey',
          run: async (r) => {
            const apiKey = await vscode.window.showInputBox({ title: tf(L.apiKeyTitle, { name: str(r, 'name') }), prompt: t(L.apiKeyPrompt), password: true, ignoreFocusOut: true });
            if (!apiKey) return undefined;
            const result = await host.setRuntimeLoginApiKey(id(r), apiKey);
            void vscode.window.showInformationMessage(tf(L.apiKeyStored, { preview: result.apiKeyPreview ?? '****' }));
            return undefined;
          },
        },
        { label: L.showUsage, showResult: L.usage, run: (r) => host.getRuntimeLoginUsage(id(r)) },
        { label: L.showCaptains, showResult: L.captainsOnLogin, run: (r) => host.listRuntimeLoginCaptains(id(r), { maxResults: 100 }) },
        {
          label: L.drain,
          adminOnly: true,
          when: (r) => r.active !== false,
          confirm: (r) => tf(L.drainConfirm, { name: str(r, 'name') }),
          run: async (r) => {
            const result = await host.drainRuntimeLogin(id(r));
            void vscode.window.showInformationMessage(`Armada: ${drainResultText(str(r, 'name'), result)}`);
            return undefined;
          },
        },
        {
          label: L.reactivate,
          adminOnly: true,
          when: (r) => r.active === false,
          run: (r) => host.updateRuntimeLogin(id(r), { active: true }),
        },
        {
          label: L.deleteUnbind,
          adminOnly: true,
          // Names the captains that go back to the host default login (UX1-T53).
          confirm: async (r) => {
            const captains = await host.listRuntimeLoginCaptains(id(r), { maxResults: 100 }).catch(() => undefined);
            const names = (captains?.objects ?? []).map((c) => (typeof c.name === 'string' ? c.name : String(c.id ?? '')));
            return deleteLoginConfirm(str(r, 'name'), names, captains?.totalRecords ?? names.length);
          },
          run: (r) => host.deleteRuntimeLogin(id(r), { unbind: true }),
        },
      ],
      route: (r) => `/captains/logins/${id(r)}`,
    },

    // Backlog
    {
      key: 'backlog', label: 'Backlog Item', plural: 'Backlog', icon: 'lightbulb', view: 'backlog',
      list: async () => rowsOf(await listAll(api.listObjectives)),
      get: async (i) => asRecord(await api.getObjective(i)),
      create: (d) => api.createObjective(d as never),
      update: (i, d) => api.updateObjective(i, d as never),
      remove: (i) => api.deleteObjective(i),
      readOnly: ['sourceProvider', 'sourceType', 'sourceId', 'sourceNumber', 'sourceUrl'],
      describe: (r) => join(str(r, 'status'), str(r, 'priority'), str(r, 'kind')),
      createFields: [
        { key: 'title', label: 'Title', type: 'text', required: true },
        { key: 'description', label: 'Description', type: 'textarea' },
        { key: 'acceptanceCriteria', label: 'Acceptance criteria', type: 'textarea', kind: 'lines', hint: 'One per line.' },
      ],
      actions: [
        {
          // 2.0.0: planning happens in a conversation on the item's vessel, as on the dashboard's Plan This.
          label: 'Plan in a Conversation...',
          run: async (r) => {
            const linked = Array.isArray(r.vesselIds) ? (r.vesselIds as unknown[]).filter((v): v is string => typeof v === 'string') : [];
            const vesselId = linked[0] ?? (await deps.pickVessel(t('Plan on vessel')));
            if (!vesselId) return undefined;
            await deps.openPlanningConversation({ title: `${str(r, 'title')} Planning`, vesselId, objectiveId: id(r), prompt: planningPrompt(r) });
            return undefined;
          },
        },
      ],
      route: (r) => `/backlog/${id(r)}`,
    },

    // Fleet Actions
    {
      key: 'fleetAction', label: 'Fleet Action', plural: 'Actions', icon: 'run-all', view: 'fleetActions',
      list: async () => rowsOf(await listAll(api.enumerateFleetActions)),
      get: async (i) => asRecord(await api.getFleetAction(i)),
      // The record names its employee employeeName; the update reads employee.
      update: (i, d) => api.updateFleetAction(i, { ...d, employee: d.employeeName } as never),
      remove: (i) => api.deleteFleetAction(i),
      readOnly: ['isBuiltIn', 'builtInKey', 'employeeId', 'active'],
      describe: (r) => join(str(r, 'kind'), r.isBuiltIn ? t('built in') : ''),
      actions: [{
        label: 'Run on Vessels...',
        run: async (r) => {
          const vesselIds = await deps.pickVessels(tf('Run "{{name}}" on', { name: str(r, 'name') }));
          if (!vesselIds?.length) return undefined;
          const result = await api.runFleetAction(id(r), { VesselIds: vesselIds });
          void vscode.window.showInformationMessage(`Armada: ${tf('{count, plural, one {Started "{{name}}" on # vessel.} other {Started "{{name}}" on # vessels.}}', { name: str(r, 'name'), count: vesselIds.length })}`);
          return result;
        },
      }],
      route: (r) => `/fleet-actions/${id(r)}`,
    },
    {
      key: 'fleetActionRun', label: 'Fleet Action Run', plural: 'Runs', icon: 'play-circle', view: 'fleetActions',
      list: async () => rowsOf(await api.enumerateFleetActionRuns({ maxResults: 100 })),
      get: async (i) => asRecord((await api.getFleetActionRun(i)).run),
      describe: (r) => join(str(r, 'status'), str(r, 'actionName')),
      actions: [{
        label: 'Cancel Run',
        when: (r) => ['Running', 'Pending', 'Queued'].includes(str(r, 'status')),
        confirm: () => 'Cancel this fleet action run?',
        run: (r) => api.cancelFleetActionRun(id(r)),
      }],
      route: (r) => `/fleet-actions/runs/${id(r)}`,
    },

    // Delivery
    {
      key: 'release', label: 'Release', plural: 'Releases', icon: 'tag', view: 'delivery',
      list: async () => rowsOf(await api.listReleases(recent)),
      get: async (i) => asRecord(await api.getRelease(i)),
      create: (d) => api.createRelease(d as never),
      update: (i, d) => api.updateRelease(i, d as never),
      remove: (i) => api.deleteRelease(i),
      readOnly: ['artifacts'],
      describe: (r) => join(str(r, 'version'), str(r, 'status')),
      createFields: [
        { key: 'title', label: 'Title', type: 'text', required: true },
        { key: 'version', label: 'Version', type: 'text' },
        { key: 'summary', label: 'Summary', type: 'textarea' },
      ],
      actions: [{ label: 'Refresh Release', run: (r) => api.refreshRelease(id(r)) }],
      route: (r) => `/releases/${id(r)}`,
    },
    {
      key: 'deployment', label: 'Deployment', plural: 'Deployments', icon: 'cloud-upload', view: 'delivery',
      list: async () => rowsOf(await api.listDeployments(recent)),
      get: async (i) => asRecord(await api.getDeployment(i)),
      remove: (i) => api.deleteDeployment(i),
      describe: (r) => join(str(r, 'status'), str(r, 'environmentName')),
      actions: [
        { label: 'Approve', when: (r) => /pending|approval/i.test(str(r, 'status')), run: async (r) => { const c = await comment(t('Approve deployment')); return c === undefined ? undefined : api.approveDeployment(id(r), c || null); } },
        { label: 'Deny', when: (r) => /pending|approval/i.test(str(r, 'status')), run: async (r) => { const c = await comment(t('Deny deployment')); return c === undefined ? undefined : api.denyDeployment(id(r), c || null); } },
        { label: 'Verify', when: (r) => canVerifyDeployment(str(r, 'status')), run: (r) => api.verifyDeployment(id(r)) },
        { label: 'Roll Back', when: (r) => canRollBackDeployment(str(r, 'status')), confirm: (r) => tf('Roll back "{{title}}"?', { title: str(r, 'title') || id(r) }), run: (r) => api.rollbackDeployment(id(r)) },
      ],
      route: (r) => `/deployments/${id(r)}`,
    },
    {
      key: 'environment', label: 'Environment', plural: 'Environments', icon: 'server-environment', view: 'delivery',
      list: async () => rowsOf(await listAll(api.listEnvironments)),
      get: async (i) => asRecord(await api.getEnvironment(i)),
      create: (d) => api.createEnvironment(d as never),
      update: (i, d) => api.updateEnvironment(i, d as never),
      remove: (i) => api.deleteEnvironment(i),
      describe: (r) => join(str(r, 'kind'), r.isDefault ? 'default' : '', r.requiresApproval ? t('approval required') : ''),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'description', label: 'Description', type: 'textarea' },
        { key: 'baseUrl', label: 'Base URL', type: 'text' },
      ],
      route: (r) => `/environments/${id(r)}`,
    },
    {
      key: 'incident', label: 'Incident', plural: 'Incidents', icon: 'flame', view: 'delivery',
      list: async () => rowsOf(await api.listIncidents(recent)),
      get: async (i) => asRecord(await api.getIncident(i)),
      create: (d) => api.createIncident(d as never),
      update: (i, d) => api.updateIncident(i, d as never),
      remove: (i) => api.deleteIncident(i),
      readOnly: ['failureKind', 'recoveryAttempts', 'rescueMissionIds'],
      describe: (r) => join(str(r, 'severity'), str(r, 'status'), str(r, 'environmentName')),
      createFields: [
        { key: 'title', label: 'Title', type: 'text', required: true },
        { key: 'severity', label: 'Severity', type: 'select', value: 'Medium', options: ['Low', 'Medium', 'High', 'Critical'].map((v) => ({ value: v, label: t(v) })) },
        { key: 'summary', label: 'Summary', type: 'textarea' },
      ],
      route: (r) => `/incidents/${id(r)}`,
    },
    {
      key: 'runbook', label: 'Runbook', plural: 'Runbooks', icon: 'notebook', view: 'delivery',
      list: async () => rowsOf(await listAll(api.listRunbooks)),
      get: async (i) => asRecord(await api.getRunbook(i)),
      update: (i, d) => api.updateRunbook(i, d as never),
      remove: (i) => api.deleteRunbook(i),
      readOnly: ['playbookId'],
      describe: (r) => join(str(r, 'environmentName'), str(r, 'fileName')),
      actions: [{
        label: 'Start Execution',
        confirm: (r) => tf('Start the runbook "{{title}}"?', { title: str(r, 'title') }),
        run: (r) => api.startRunbookExecution(id(r), {}),
      }],
      route: (r) => `/runbooks/${id(r)}`,
    },
    {
      key: 'checkRun', label: 'Check Run', plural: 'Checks', icon: 'beaker', view: 'delivery',
      list: async () => rowsOf(await api.listCheckRuns(recent)),
      get: async (i) => asRecord(await api.getCheckRun(i)),
      remove: (i) => api.deleteCheckRun(i),
      describe: (r) => join(str(r, 'status'), str(r, 'type'), str(r, 'branchName')),
      actions: [{ label: 'Retry', run: (r) => api.retryCheckRun(id(r)) }],
      route: (r) => `/checks/${id(r)}`,
    },

    // Organization
    employeeSpec(),

    // Configuration
    {
      key: 'pipeline', label: 'Pipeline', plural: 'Pipelines', icon: 'type-hierarchy', view: 'configuration',
      list: async () => rowsOf(await listAll(api.listPipelines)),
      get: async (i) => asRecord(await api.getPipeline(i)),
      create: (d) => api.createPipeline(d as never),
      update: (i, d) => api.updatePipeline(i, d as never),
      remove: (i) => api.deletePipeline(i),
      readOnly: ['isBuiltIn'],
      describe: (r) => join(Array.isArray(r.stages) ? tf('{{count}} stages', { count: (r.stages as unknown[]).length }) : '', r.isBuiltIn ? t('built in') : ''),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'description', label: 'Description', type: 'textarea' },
        { key: 'stages', label: 'Stages', type: 'textarea', kind: 'json', value: '[\n  { "employeeName": "Software Engineer", "order": 1 }\n]', hint: STAGES_HINT },
      ],
      route: (r) => `/pipelines/${id(r)}`,
    },
    {
      key: 'playbook', label: 'Playbook', plural: 'Playbooks', icon: 'book', view: 'configuration',
      list: async () => rowsOf(await listAll(api.listPlaybooks)),
      get: async (i) => asRecord(await api.getPlaybook(i)),
      create: (d) => api.createPlaybook(d as never),
      update: (i, d) => api.updatePlaybook(i, d as never),
      remove: (i) => api.deletePlaybook(i),
      describe: (r) => str(r, 'description'),
      createFields: [
        { key: 'fileName', label: 'File name', type: 'text', required: true, placeholder: 'release-checklist.md' },
        { key: 'description', label: 'Description', type: 'text' },
        { key: 'content', label: 'Content', type: 'textarea', required: true },
      ],
      route: (r) => `/playbooks/${id(r)}`,
    },
    {
      key: 'promptTemplate', label: 'Prompt Template', plural: 'Prompt Templates', icon: 'symbol-text', view: 'configuration', idKey: 'name',
      list: async () => rowsOf(await listAll(api.listPromptTemplates)),
      get: async (i) => asRecord(await api.getPromptTemplate(i)),
      create: (d) => api.createPromptTemplate(d as never),
      update: (i, d) => api.updatePromptTemplate(i, { content: String(d.content ?? ''), description: (d.description as string | undefined) ?? undefined }),
      readOnly: ['isBuiltIn', 'name', 'category', 'scope', 'active'],
      describe: (r) => join(str(r, 'category'), r.isBuiltIn ? t('built in') : ''),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'category', label: 'Category', type: 'text', required: true, value: 'employee' },
        { key: 'description', label: 'Description', type: 'text' },
        { key: 'content', label: 'Content', type: 'textarea', required: true },
      ],
      actions: [{ label: 'Reset to Default', when: (r) => r.isBuiltIn === true, confirm: (r) => tf('Reset "{{name}}" to its built-in content?', { name: str(r, 'name') }), run: (r) => api.resetPromptTemplate(str(r, 'name')) }],
      route: (r) => `/prompt-templates/${encodeURIComponent(str(r, 'name'))}`,
    },
    {
      key: 'workflowProfile', label: 'Workflow Profile', plural: 'Workflow Profiles', icon: 'workflow', view: 'configuration',
      list: async () => rowsOf(await listAll(api.listWorkflowProfiles)),
      get: async (i) => asRecord(await api.getWorkflowProfile(i)),
      create: (d) => api.createWorkflowProfile(d as never),
      update: (i, d) => api.updateWorkflowProfile(i, d as never),
      remove: (i) => api.deleteWorkflowProfile(i),
      describe: (r) => join(str(r, 'scope'), r.isDefault ? 'default' : ''),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'description', label: 'Description', type: 'textarea' },
        { key: 'buildCommand', label: 'Build command', type: 'text' },
        { key: 'unitTestCommand', label: 'Unit test command', type: 'text' },
      ],
      route: (r) => `/workflow-profiles/${id(r)}`,
    },
    {
      key: 'projectProfile', label: 'Project Profile', plural: 'Project Profiles', icon: 'project', view: 'configuration',
      list: async () => rowsOf(await listAll(api.listProjectProfiles)),
      get: async (i) => asRecord(await api.getProjectProfile(i)),
      create: (d) => api.createProjectProfile(d as never),
      update: (i, d) => api.updateProjectProfile(i, d as never),
      remove: (i) => api.deleteProjectProfile(i),
      describe: (r) => join(str(r, 'scope'), r.isDefault ? 'default' : ''),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'description', label: 'Description', type: 'textarea' },
      ],
      route: (r) => `/project-profiles/${id(r)}`,
    },
    {
      key: 'skill', label: 'Skill', plural: 'Skills', icon: 'tools', view: 'configuration',
      list: async () => rowsOf(await listAll(api.listSkills)),
      get: async (i) => asRecord(await api.getSkill(i)),
      create: (d) => api.createSkill(d as never),
      update: (i, d) => api.updateSkill(i, d as never),
      remove: (i) => api.deleteSkill(i),
      readOnly: ['isBuiltIn'],
      describe: (r) => join(str(r, 'category'), r.isBuiltIn ? t('built in') : ''),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'category', label: 'Category', type: 'text' },
        { key: 'description', label: 'Description', type: 'text' },
        { key: 'content', label: 'Content', type: 'textarea', required: true },
      ],
      route: (r) => `/skills/${id(r)}`,
    },
    {
      key: 'modelEndpoint', label: 'Model Endpoint', plural: 'Model Endpoints', icon: 'hubot', view: 'configuration',
      list: async () => rowsOf(await api.listModelEndpoints()),
      get: async (i) => asRecord(await api.getModelEndpoint(i)),
      update: (i, d) => api.updateModelEndpoint(i, d as never),
      remove: (i) => api.deleteModelEndpoint(i),
      readOnly: ['hasApiKey', 'healthStatus'],
      describe: (r) => join(str(r, 'provider'), str(r, 'model'), str(r, 'healthStatus')),
      actions: [{ label: 'Check Health of All Endpoints', run: () => api.healthCheckModelEndpoints() }],
      route: (r) => `/model-endpoints/${id(r)}`,
    },

    {
      key: 'memory', label: 'Memory', plural: 'Memories', icon: 'database', view: 'configuration',
      list: async () => rowsOf(await listAll(api.listMemories)),
      get: async (i) => asRecord(await api.getMemory(i)),
      create: (d) => api.createMemory(d as never),
      update: (i, d) => api.updateMemory(i, d as never),
      remove: (i) => api.deleteMemory(i),
      describe: (r) => join(str(r, 'scope'), str(r, 'type'), str(r, 'topic')),
      createFields: [
        { key: 'topic', label: 'Topic', type: 'text' },
        { key: 'summary', label: 'Summary', type: 'text' },
        { key: 'content', label: 'Content', type: 'textarea', required: true },
      ],
      route: () => '/configuration?tab=memory',
    },

    {
      key: 'failureCauseRule', label: 'Failure Cause Rule', plural: 'Failure Cause Rules', icon: 'law', view: 'configuration',
      list: async () => rowsOf(await listAll(api.listFailureCauseRules)),
      get: async (i) => asRecord(await api.getFailureCauseRule(i)),
      create: (d) => api.createFailureCauseRule(d as never),
      update: (i, d) => api.updateFailureCauseRule(i, d as never),
      remove: (i) => api.deleteFailureCauseRule(i),
      readOnly: ['isBuiltIn'],
      describe: (r) => join(tf('priority {{priority}}', { priority: String(r.priority ?? '') }), r.enabled === false ? t('disabled') : '', r.isBuiltIn ? t('built in') : ''),
      createFields: [
        { key: 'name', label: 'Name', type: 'text', required: true },
        { key: 'description', label: 'Description', type: 'text' },
        { key: 'priority', label: 'Priority', type: 'number', value: '100', kind: 'number' },
        { key: 'match', label: 'Match', type: 'textarea', kind: 'json', value: '{\n  "textPattern": ""\n}', hint: 'JSON: what a failure must look like for the rule to apply.' },
        { key: 'cause', label: 'Cause', type: 'select', value: 'Unknown', options: RULE_CAUSES.map((v) => ({ value: v, label: humanize(v) })) },
      ],
      route: () => '/configuration',
    },

    // Activity
    {
      key: 'history', label: 'Activity', plural: 'All Activity', icon: 'timeline-open', view: 'activity',
      // The dashboard History tab's default query: newest first, without GET/HEAD/OPTIONS request rows (a large
      // timeline with every read request does not answer in time).
      list: async () => rowsOf(await api.enumerateHistoryTimeline({ ...buildHistoryTimelineQuery({ objectiveId: '', text: '', actor: '', vesselId: '', sourceType: 'all', postmortemOnly: false, showReadRequests: false }, 100, 1), order: 'CreatedDescending' })),
      describe: (r) => join(str(r, 'entityType') || str(r, 'sourceType'), str(r, 'occurredUtc').replace('T', ' ').slice(0, 19)),
      route: () => '/activity?source=history',
    },
    {
      key: 'stageOutcome', label: 'Stage Outcome', plural: 'Stage Outcomes', icon: 'milestone', view: 'activity',
      list: async () => rowsOf(await api.listStageOutcomes({ maxResults: 200 })),
      get: async (i) => asRecord(await api.getStageOutcome(i)),
      describe: (r) => join(humanize(str(r, 'disposition')), humanize(str(r, 'suspectedCause')), str(r, 'missionId')),
      actions: [{ label: 'Reclassify All Outcomes', confirm: () => 'Reclassify every stage outcome with the current failure cause rules?', showResult: 'Reclassification', run: () => api.reclassifyStageOutcomes({}) }],
      route: () => '/activity',
    },
    {
      key: 'job', label: 'Background Job', plural: 'Background Jobs', icon: 'gear', view: 'activity',
      list: async () => rowsOf(await api.listJobs({ maxResults: 200 })),
      get: async (i) => asRecord(await api.getJob(i)),
      describe: (r) => join(str(r, 'status'), str(r, 'kind')),
      actions: [{ label: 'Cancel Job', when: (r) => ['Queued', 'Running', 'Pending'].includes(str(r, 'status')), confirm: () => 'Cancel this background job?', run: (r) => api.cancelJob(id(r)) }],
      route: () => '/activity?source=events',
    },
    {
      key: 'event', label: 'Event', plural: 'Events', icon: 'pulse', view: 'activity',
      list: async () => rowsOf(await api.listEvents({ maxResults: 200 })),
      get: async (i) => asRecord(await api.getEvent(i)),
      describe: (r) => join(str(r, 'eventType'), str(r, 'createdUtc').replace('T', ' ').slice(0, 19)),
      route: (r) => `/events/${id(r)}`,
    },
    {
      key: 'requestHistory', label: 'Request', plural: 'Request History', icon: 'history', view: 'activity',
      list: async () => rowsOf(await api.listRequestHistory({ maxResults: 200 })),
      get: async (i) => {
        const { entry, detail } = await api.getRequestHistoryEntry(i);
        return { ...entry, ...detail, id: entry.id };
      },
      describe: (r) => join(`${String(r.statusCode ?? '')}`, `${String(r.durationMs ?? '')} ms`, str(r, 'principalDisplay')),
      route: () => '/activity?source=requests',
    },
    {
      key: 'evaluation', label: 'Evaluation', plural: 'Evaluations', icon: 'beaker', view: 'activity',
      list: async () => rowsOf(await api.listModelProbeRuns({ maxResults: 100 })),
      get: async (i) => asRecord(await api.getModelProbeRun(i, true)),
      describe: (r) => join(str(r, 'status'), str(r, 'captainName') || str(r, 'model'), str(r, 'depth')),
      actions: [{ label: 'Cancel Evaluation', when: (r) => ['Queued', 'Running'].includes(str(r, 'status')), confirm: () => 'Cancel this evaluation?', run: (r) => api.cancelModelProbeRun(id(r)) }],
      route: (r) => `/evaluations/${id(r)}`,
    },
    {
      key: 'vesselHealth', label: 'Vessel Health', plural: 'Vessel Health', icon: 'heart', view: 'activity', idKey: 'vesselId',
      list: async () => rowsOf(await api.enumerateVesselHealth({ MaxResults: 1000 })).map((r) => ({ name: r.vesselName ?? r.vesselId, ...r })),
      get: async (i) => asRecord((await api.getVesselHealth(i)).health),
      describe: (r) => join(str(r, 'overallStatus'), str(r, 'currentBranch'), r.isDirty ? 'dirty' : ''),
      actions: [{ label: 'Evaluate All Vessels', run: () => api.evaluateVesselHealth({}) }],
      route: (r) => `/vessels/${str(r, 'vesselId')}`,
    },
    {
      key: 'tokenUsage', label: 'Model Usage', plural: 'Token Usage (7 days)', icon: 'graph', view: 'activity', idKey: 'model',
      list: async () => {
        const usage = await api.getTokenUsage({ fromUtc: new Date(Date.now() - 7 * 86400000).toISOString(), modelLimit: 50 });
        return (usage.byModel ?? []).map((m) => ({ ...m, name: m.model }));
      },
      describe: (r) => join(tf('{{count}} tokens', { count: Number(r.totalTokens ?? 0).toLocaleString() }), r.cost ? costText(r.cost as UsageCost) : ''),
      route: () => '/activity?source=tokens',
    },
    {
      key: 'captainUsage', label: 'Captain Usage', plural: 'Captain Usage', icon: 'dashboard', view: 'activity',
      list: async () => rowsOf(await api.getUsageLatest({})).map((r, i) => ({ ...r, id: r.id ?? `usage-${i}`, name: [r.runtime, r.provider, r.accountKey].filter(Boolean).join(' · ') })),
      describe: (r) => join(str(r, 'status'), r.stale ? 'stale' : '', str(r, 'capturedUtc').replace('T', ' ').slice(0, 16)),
      route: () => '/activity?source=usage',
    },

    // System
    {
      key: 'server', label: 'Admiral', plural: 'Admiral', icon: 'server', view: 'system',
      list: async () => {
        const [health, status] = await Promise.all([api.getHealth(), api.getStatus().catch(() => ({}))]);
        return [{ id: 'admiral', name: 'Admiral', ...asRecord(health), ...asRecord(status) }];
      },
      actions: [{ label: 'Restart Admiral', confirm: () => 'Restart the Armada Admiral? Running work pauses while it restarts.', run: () => api.restartServer() }],
      route: () => '/server',
    },
    {
      key: 'settings', label: 'Server Settings', plural: 'Server Settings', icon: 'settings-gear', view: 'system',
      list: async () => [{ id: 'settings', name: t('Server Settings'), ...asRecord(await api.getSettings()) }],
      update: async (_i, d) => {
        const data: ResourceRecord = { ...d };
        delete data.id;
        delete data.name;
        return api.updateSettings(data as never);
      },
      readOnly: ['usageSelectionCapabilities', 'usageSelectionRevision', 'name'],
      route: () => '/server',
    },
    {
      key: 'diagnostics', label: 'Diagnostic Check', plural: 'Diagnostics', icon: 'checklist', view: 'system', idKey: 'name',
      list: async () => rowsOf(await api.getDoctor()),
      describe: (r) => join(str(r, 'status'), str(r, 'message')),
      route: () => '/server?tab=diagnostics',
    },
    {
      key: 'storage', label: 'Black Box Storage', plural: 'Storage', icon: 'database', view: 'system',
      list: async () => [{ id: 'blackbox-storage', name: t('Black Box Storage'), ...asRecord(await api.getBlackBoxStorage()) }],
      route: () => '/server?tab=storage',
    },
    {
      key: 'harbor', label: 'Harbor', plural: 'Harbors', icon: 'vm-connect', view: 'system',
      list: async () => rowsOf(await api.listHarbors()),
      get: async (i) => asRecord(await api.getHarbor(i)),
      update: (i, d) => api.updateHarbor(i, d as never),
      remove: (i) => api.deleteHarbor(i),
      readOnly: ['connectionStatus', 'protocolVersion', 'osPlatform', 'architecture'],
      describe: (r) => join(str(r, 'connectionStatus'), r.enabled === false ? t('disabled') : '', str(r, 'osPlatform')),
      actions: [
        { label: 'Enable', when: (r) => (r as unknown as Harbor).enabled === false, run: (r) => api.enableHarbor(id(r)) },
        { label: 'Disable', when: (r) => (r as unknown as Harbor).enabled !== false, confirm: (r) => tf('Disable the Harbor "{{name}}"? It stops taking jobs.', { name: str(r, 'name') }), run: (r) => api.disableHarbor(id(r)) },
        { label: 'Show Jobs', showResult: 'Harbor jobs', run: (r) => api.listHarborJobs(id(r), { maxResults: 200 }) },
        { label: 'Show Metrics (24 hours)', showResult: 'Harbor metrics', run: (r) => api.getHarborMetrics(id(r), '24h') },
      ],
      route: (r) => `/harbors/${id(r)}`,
    },
    {
      key: 'dock', label: 'Dock', plural: 'Docks', icon: 'archive', view: 'system',
      list: async () => rowsOf(await listAll(api.listDocks)),
      get: async (i) => asRecord(await api.getDock(i)),
      remove: (i) => api.deleteDock(i),
      describe: (r) => join(str(r, 'branchName'), r.active === false ? 'inactive' : 'active'),
      route: (r) => `/docks/${id(r)}`,
    },
    {
      key: 'cliPermissionRule', label: 'CLI Permission Rule', plural: 'CLI Permission Rules', icon: 'shield', view: 'system',
      list: async () => rowsOf(await api.listCliPermissionRules()),
      get: async (i) => asRecord(await api.getCliPermissionRule(i)),
      update: (i, d) => api.updateCliPermissionRule(i, d as never),
      remove: (i) => api.deleteCliPermissionRule(i),
      readOnly: ['scope', 'vesselId', 'captainId', 'employeeId'],
      describe: (r) => join(str(r, 'pattern'), humanize(str(r, 'action')), humanize(str(r, 'scope'))),
      route: () => '/server?tab=cli-permissions',
    },
    {
      key: 'tenant', label: 'Tenant', plural: 'Tenants', icon: 'organization', view: 'system',
      list: async () => rowsOf(await listAll(api.listTenants)),
      create: (d) => api.createTenant(d as never),
      update: (i, d) => api.updateTenant(i, d as never),
      remove: (i) => api.deleteTenant(i),
      describe: (r) => (r.active === false ? t('inactive') : ''),
      createFields: [{ key: 'name', label: 'Name', type: 'text', required: true }],
      route: () => '/server?tab=tenants',
    },
    {
      key: 'user', label: 'User', plural: 'Users', icon: 'person', view: 'system',
      list: async () => rowsOf(await listAll(api.listUsers)),
      create: (d) => api.createUser(d as never),
      update: (i, d) => api.updateUser(i, d as never),
      remove: (i) => api.deleteUser(i),
      readOnly: ['passwordSha256', 'password', 'isProtected'],
      describe: (r) => join(r.isAdmin ? t('admin') : r.isTenantAdmin ? t('tenant admin') : '', r.active === false ? t('inactive') : ''),
      createFields: [
        { key: 'email', label: 'Email', type: 'text', required: true },
        { key: 'password', label: 'Password', type: 'text', required: true },
        { key: 'firstName', label: 'First name', type: 'text' },
        { key: 'lastName', label: 'Last name', type: 'text' },
      ],
      route: () => '/server?tab=users',
    },
    {
      key: 'credential', label: 'Credential', plural: 'Credentials', icon: 'key', view: 'system',
      list: async () => rowsOf(await listAll(api.listCredentials)),
      create: async (d) => {
        // The only answer that carries the value: hand it over now.
        const made = await api.createCredential(d as never);
        if (made.bearerToken) {
          await vscode.env.clipboard.writeText(made.bearerToken);
          void vscode.window.showInformationMessage(`Armada: ${t('The new token is on the clipboard. Store it safely now.')}`);
        }
        return { ...made, bearerToken: null };
      },
      update: (i, d) => api.updateCredential(i, d as never),
      remove: (i) => api.deleteCredential(i),
      readOnly: ['bearerToken', 'isProtected'],
      describe: (r) => join(str(r, 'kind'), r.active === false ? t('inactive') : ''),
      createFields: [{ key: 'name', label: 'Name', type: 'text' }],
      actions: [{
        label: 'Copy Token...',
        adminOnly: true,
        when: (r) => str(r, 'kind') !== 'Session',
        run: async (r) => {
          const reason = (await vscode.window.showInputBox({ title: `Armada: ${t('Show a token again')}`, prompt: t('Why do you need it? The Admiral records who looked, when and why.'), ignoreFocusOut: true }))?.trim();
          if (!reason) return;
          const shown = await api.revealCredential(str(r, 'id'), reason);
          await vscode.env.clipboard.writeText(shown.bearerToken);
          void vscode.window.showInformationMessage(`Armada: ${t('Token copied.')}`);
        },
      }],
      route: () => '/server?tab=access',
    },
    {
      key: 'batteryPack', label: 'Battery Pack', plural: 'Battery Packs', icon: 'package', view: 'system',
      list: async () => rowsOf(await api.listBatteryPacks()),
      get: async (i) => {
        const pack = await api.getBatteryPack(i);
        return { ...pack.info, id: pack.id, manifestJson: pack.manifestJson, files: pack.files };
      },
      remove: (i) => api.deleteBatteryPack(i),
      describe: (r) => str(r, 'description'),
      route: () => '/captains?tab=battery',
    },
  ];
}
