/*
 * Runtime login commands that are not about one existing login: Discover Logins on a Host (list the login locations a
 * host has that Armada does not track yet, then adopt one in place), and the sign-in terminal and drain wording the
 * Logins record kind uses. Candidate and result text is pure, for tests.
 */

import * as vscode from 'vscode';
import * as api from '@dashboard/api/client';
import type { Harbor } from '@dashboard/types/models';
import { describeError } from '../../transport/errors';
import * as host from '../../transport/hostClient';
import { statusText } from './captainTargets';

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
  const choices: LoginHostChoice[] = [{ label: 'Admiral host', description: 'The computer the Admiral runs on', harborId: undefined }];
  const usable = harbors.filter((h) => h.enabled !== false);
  usable.sort((a, b) => Number(b.connectionStatus === 'Connected') - Number(a.connectionStatus === 'Connected') || a.name.localeCompare(b.name));
  for (const harbor of usable) {
    const connected = harbor.connectionStatus === 'Connected';
    choices.push({ label: harbor.name || harbor.id, description: [harbor.osPlatform || undefined, connected ? 'connected' : 'not connected', harbor.id].filter(Boolean).join(' · '), harborId: harbor.id });
  }
  return choices;
}

/** A discovered candidate as a quick pick item: the account (or directory), with runtime, mode and status. */
export function candidateItem(candidate: host.RuntimeLoginCandidate): { label: string; description: string; detail: string | undefined } {
  const who = candidate.accountEmail || (candidate.mode === 'HostDefault' ? 'Host default login' : candidate.configDirectory || 'Unknown account');
  const parts = [candidate.runtime, candidate.mode === 'HostDefault' ? 'host default' : candidate.mode === 'ApiKey' ? 'API key' : 'own directory', statusText(candidate.status), candidate.accountPlan || undefined];
  return { label: who, description: parts.filter(Boolean).join(' · '), detail: candidate.configDirectory || undefined };
}

/** A name for an adopted login: the account's local part ("personal" for personal@example.com), else the runtime. */
export function suggestedLoginName(candidate: Pick<host.RuntimeLoginCandidate, 'accountEmail' | 'runtime' | 'mode'>): string {
  const email = candidate.accountEmail?.trim();
  if (email && email.includes('@')) return email.slice(0, email.indexOf('@'));
  return candidate.mode === 'HostDefault' ? `${candidate.runtime} default` : candidate.runtime;
}

/** The notification after a sign-in terminal request: opened, or why not and what to do instead. */
export function terminalResultText(name: string, result: host.RuntimeLoginTerminalResult): string {
  if (result.opened) return `A terminal opened on the ${result.harborId ? 'Harbor' : 'Admiral'} host for ${name}. Finish the sign-in there, then choose Verify.`;
  return `No terminal opened for ${name}: ${result.message || 'the host could not start one'}. Copy the sign-in command and run it in a terminal on the login's host, then choose Verify.`;
}

/** The notification after a drain: idle, or how many missions are still running. */
export function drainResultText(name: string, result: host.RuntimeLoginDrainResult): string {
  const running = result.runningMissionCount ?? result.runningMissionIds.length;
  if (result.idle || running === 0) return `${name} is drained and idle: no new missions start on it. Reactivate it to use it again.`;
  return `${name} is draining: no new missions start on it, and ${running} running ${running === 1 ? 'mission finishes' : 'missions finish'} first. Reactivate it to use it again.`;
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
      const hostChoice = choices.length === 1 ? choices[0] : await vscode.window.showQuickPick(choices, { title: 'Discover logins on which host?', matchOnDescription: true });
      if (!hostChoice) return;
      const found = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: `Armada: looking for logins on ${hostChoice.label}...` }, () => host.discoverRuntimeLogins(hostChoice.harborId));
      if (!found.candidates.length) {
        void vscode.window.showInformationMessage(`Armada: no untracked logins on ${hostChoice.label}. Every login there is already tracked, or no harness is signed in.`);
        return;
      }
      const picked = await vscode.window.showQuickPick(found.candidates.map((c) => ({ ...candidateItem(c), candidate: c })), { title: `Logins found on ${hostChoice.label}: choose one to adopt`, matchOnDescription: true, matchOnDetail: true });
      if (!picked) return;
      const name = await vscode.window.showInputBox({ title: 'Name the adopted login', value: suggestedLoginName(picked.candidate), prompt: 'Unique per host and runtime. Armada uses the login where it is and never moves or copies it.', ignoreFocusOut: true, validateInput: (v) => (v.trim() ? undefined : 'Enter a name.') });
      if (!name) return;
      const login = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: `Armada: adopting and verifying ${name.trim()}...` }, () => host.adoptRuntimeLogin({
        name: name.trim(),
        runtime: picked.candidate.runtime,
        harborId: picked.candidate.harborId ?? hostChoice.harborId,
        mode: picked.candidate.mode as host.RuntimeLoginMode,
        configDirectory: picked.candidate.configDirectory ?? undefined,
      }));
      void vscode.window.showInformationMessage(`Armada: adopted ${login.name}; it is ${statusText(login.status)}${login.accountEmail ? ` as ${login.accountEmail}` : ''}.`);
      await onAdopted(login);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  })];
}
