/*
 * Runtime login commands that are not about one existing login: Discover Logins on a Host (list the login locations a
 * host has that Armada does not track yet, then adopt one in place), and the sign-in terminal and drain wording the
 * Logins record kind uses. Candidate and result text is pure, for tests.
 */

import * as vscode from 'vscode';
import * as api from 'armada-ai-client';
import type { Harbor } from 'armada-ai-client/types/models';
import { runtimeLabel } from '@dashboard/lib/runtimeLogins';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import * as host from '../../transport/hostClient';
import { loginKey, statusText } from './captainTargets';

const K = {
  admiralHost: loginKey('Admiral host'),
  admiralHostDetail: loginKey('The computer the Admiral runs on'),
  connected: loginKey('connected'),
  notConnected: loginKey('not connected'),
  hostDefaultLogin: loginKey('Host default login'),
  unknownAccount: loginKey('Unknown account'),
  hostDefault: loginKey('host default'),
  apiKey: loginKey('API key'),
  ownDirectory: loginKey('own directory'),
  defaultName: loginKey('{{runtime}} default'),
  terminalOpenedAdmiral: loginKey('A terminal opened on the Admiral host for {{name}}. Finish the sign-in there, then choose Verify.'),
  terminalOpenedHarbor: loginKey('A terminal opened on the Harbor host for {{name}}. Finish the sign-in there, then choose Verify.'),
  terminalNotOpened: loginKey('No terminal opened for {{name}}: {{reason}}. Copy the sign-in command and run it in a terminal on the login\'s host, then choose Verify.'),
  terminalNoReason: loginKey('the host could not start one'),
  drainedIdle: loginKey('{{name}} is drained and idle: no new missions start on it. Reactivate it to use it again.'),
  draining: loginKey('{{name}} is draining: no new missions start on it, and {count, plural, one {# running mission finishes} other {# running missions finish}} first. Reactivate it to use it again.'),
  whichHost: loginKey('Discover runtime logins on which host?'),
  looking: loginKey('Armada: looking for runtime logins on {{host}}...'),
  noneFound: loginKey('Armada: no untracked runtime logins on {{host}}. Every login there is already tracked, or no harness is signed in. Sign in to the harness on that host, then run Discover again.'),
  foundTitle: loginKey('Runtime logins found on {{host}}: choose one to adopt'),
  nameTitle: loginKey('Name the adopted runtime login'),
  namePrompt: loginKey('Unique per host and runtime. Armada uses the login where it is and never moves or copies it.'),
  nameRequired: loginKey('Enter a name.'),
  adopting: loginKey('Armada: adopting and verifying {{name}}...'),
  adopted: loginKey('Armada: adopted {{name}}: {{status}}.'),
  adoptedAs: loginKey('Armada: adopted {{name}}: {{status}} as {{account}}.'),
};

/** The command that discovers and adopts runtime logins. */
export const DISCOVER_LOGINS_COMMAND = 'armada.runtimeLogin.discover';

/** A host a login can live on: the Admiral host (no Harbor id) or a Harbor. */
export interface LoginHostChoice {
  label: string;
  description: string;
  harborId: string | undefined;
}

/** The hosts to discover on: the Admiral host first, then every enabled Harbor (connected ones first). */
export function loginHostChoices(harbors: Array<Pick<Harbor, 'id' | 'name' | 'connectionStatus' | 'enabled' | 'osPlatform'>>): LoginHostChoice[] {
  const choices: LoginHostChoice[] = [{ label: t(K.admiralHost), description: t(K.admiralHostDetail), harborId: undefined }];
  const usable = harbors.filter((h) => h.enabled !== false);
  usable.sort((a, b) => Number(b.connectionStatus === 'Connected') - Number(a.connectionStatus === 'Connected') || a.name.localeCompare(b.name));
  for (const harbor of usable) {
    const connected = harbor.connectionStatus === 'Connected';
    choices.push({ label: harbor.name || harbor.id, description: [harbor.osPlatform || undefined, connected ? t(K.connected) : t(K.notConnected), harbor.id].filter(Boolean).join(' · '), harborId: harbor.id });
  }
  return choices;
}

/** A discovered candidate as a quick pick item: the account (or directory), with runtime, mode and status. */
export function candidateItem(candidate: host.RuntimeLoginCandidate): { label: string; description: string; detail: string | undefined } {
  const who = candidate.accountEmail || (candidate.mode === 'HostDefault' ? t(K.hostDefaultLogin) : candidate.configDirectory || t(K.unknownAccount));
  const parts = [runtimeLabel(candidate.runtime), t(candidate.mode === 'HostDefault' ? K.hostDefault : candidate.mode === 'ApiKey' ? K.apiKey : K.ownDirectory), statusText(candidate.status), candidate.accountPlan || undefined];
  return { label: who, description: parts.filter(Boolean).join(' · '), detail: candidate.configDirectory || undefined };
}

/** A name for an adopted login: the account's local part ("personal" for personal@example.com), else the runtime. */
export function suggestedLoginName(candidate: Pick<host.RuntimeLoginCandidate, 'accountEmail' | 'runtime' | 'mode'>): string {
  const email = candidate.accountEmail?.trim();
  if (email && email.includes('@')) return email.slice(0, email.indexOf('@'));
  return candidate.mode === 'HostDefault' ? tf(K.defaultName, { runtime: runtimeLabel(candidate.runtime) }) : runtimeLabel(candidate.runtime);
}

/** The notification after a sign-in terminal request: opened, or why not and what to do instead. */
export function terminalResultText(name: string, result: host.RuntimeLoginTerminalResult): string {
  if (result.opened) return tf(result.harborId ? K.terminalOpenedHarbor : K.terminalOpenedAdmiral, { name });
  return tf(K.terminalNotOpened, { name, reason: (result.message || t(K.terminalNoReason)).replace(/\.$/, '') });
}

/** The notification after a drain: idle, or how many missions are still running. */
export function drainResultText(name: string, result: host.RuntimeLoginDrainResult): string {
  const running = result.runningMissionCount ?? result.runningMissionIds.length;
  if (result.idle || running === 0) return tf(K.drainedIdle, { name });
  return tf(K.draining, { name, count: running });
}

/**
 * Registers Discover Logins on a Host. onAdopted runs with the adopted login (refresh and open it).
 * @throws Error when onAdopted is missing.
 */
export function registerLoginCommands(onAdopted: (login: host.RuntimeLogin) => Promise<void>): vscode.Disposable[] {
  if (!onAdopted) throw new Error('onAdopted is required');
  return [vscode.commands.registerCommand(DISCOVER_LOGINS_COMMAND, async () => {
    try {
      let harbors: Harbor[] = [];
      try {
        harbors = await api.listHarbors();
      } catch {
        harbors = [];
      }
      const choices = loginHostChoices(harbors);
      const hostChoice = choices.length === 1 ? choices[0] : await vscode.window.showQuickPick(choices, { title: t(K.whichHost), matchOnDescription: true });
      if (!hostChoice) return;
      const found = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: tf(K.looking, { host: hostChoice.label }) }, () => host.discoverRuntimeLogins(hostChoice.harborId));
      if (!found.candidates.length) {
        void vscode.window.showInformationMessage(tf(K.noneFound, { host: hostChoice.label }));
        return;
      }
      const picked = await vscode.window.showQuickPick(found.candidates.map((c) => ({ ...candidateItem(c), candidate: c })), { title: tf(K.foundTitle, { host: hostChoice.label }), matchOnDescription: true, matchOnDetail: true });
      if (!picked) return;
      const name = await vscode.window.showInputBox({ title: t(K.nameTitle), value: suggestedLoginName(picked.candidate), prompt: t(K.namePrompt), ignoreFocusOut: true, validateInput: (v) => (v.trim() ? undefined : t(K.nameRequired)) });
      if (!name) return;
      const login = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: tf(K.adopting, { name: name.trim() }) }, () => host.adoptRuntimeLogin({
        name: name.trim(),
        runtime: picked.candidate.runtime,
        harborId: picked.candidate.harborId ?? hostChoice.harborId,
        mode: picked.candidate.mode as host.RuntimeLoginMode,
        configDirectory: picked.candidate.configDirectory ?? undefined,
      }));
      void vscode.window.showInformationMessage(login.accountEmail ? tf(K.adoptedAs, { name: login.name, status: statusText(login.status), account: login.accountEmail }) : tf(K.adopted, { name: login.name, status: statusText(login.status) }));
      await onAdopted(login);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  })];
}
