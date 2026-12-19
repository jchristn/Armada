/*
 * One finding, opened from its problem or from the list of the workspace: what is wrong, what was done and who decided,
 * as plain text, then the acts a person may take. The server decides who may; its refusal is shown as it is.
 */

import * as vscode from 'vscode';
import { disposeFinding, getDispute, getEmployee, getFinding, reopenFinding, verifyFinding } from 'armada-ai-client';
import type { Dispute, Finding, FindingDetail } from 'armada-ai-client/types/models';
import { disputeDecisionText, FINDING_ACT_TEXT, FINDING_SEVERITY_TEXT, findingPlace, findingTitle } from '@dashboard/lib/feedback';
import { findingOutcome } from '@dashboard/lib/feedbackWords';
import { t, tf, TemplateParams } from '../../i18n';
import { describeError } from '../../transport/errors';
import { FINDING_SOURCE, FindingDiagnostics } from './findingDiagnostics';
import { part, plainLine, showPlainText } from './plainText';

export const OPEN_FINDING_COMMAND = 'armada.findings.open';

const words = (key: string, params?: TemplateParams): string => (params ? tf(key, params) : t(key));

/** A finding with its history as a plain text page. */
export function findingText({ finding, events }: FindingDetail, dispute: Dispute | null, decidedBy: string | null): string {
  return [
    findingOutcome(words, finding),
    [t(FINDING_SEVERITY_TEXT[finding.severity]), findingPlace(finding)].filter(Boolean).join('\n'),
    finding.scenario,
    part(t('Raised by'), finding.authorEmployeeName),
    part(t('What would settle it'), finding.requiredFix),
    part(t('What it points to'), finding.evidence),
    part(t('Why'), finding.dispositionReason),
    part(t('Commit'), finding.commitHash),
    part(t('What was checked'), finding.verificationEvidence),
    dispute?.decision ? part(tf('Decided by {{name}}', { name: decidedBy ?? t('A person') }), [t(disputeDecisionText(dispute.decision) ?? ''), dispute.decisionReason].filter(Boolean).join('. ')) : '',
    part(t('History'), events.map((event) => `${new Date(event.createdUtc).toLocaleString()}: ${t(FINDING_ACT_TEXT[event.act] ?? event.act)}`).join('\n')),
    finding.id,
  ].filter(Boolean).join('\n\n') + '\n';
}

interface Act extends vscode.QuickPickItem {
  run: () => Promise<boolean>;
}

async function ask(title: string, prompt: string): Promise<string | undefined> {
  return (await vscode.window.showInputBox({ title, prompt, ignoreFocusOut: true, validateInput: (text) => (text.trim() ? undefined : t('Write something first.')) }))?.trim() || undefined;
}

/** What can be done about a finding in its state. */
export function findingActs(finding: Finding): Act[] {
  const open = finding.state === 'Open' || finding.state === 'Reopened';
  const answer = (label: string, title: string, disposition: 'Rejected' | 'Deferred'): Act => ({
    label,
    run: async () => {
      const reason = await ask(title, t('Say why. The other side reads it.'));
      if (reason) await disposeFinding(finding.id, { disposition, reason });
      return !!reason;
    },
  });
  return [
    ...(open ? [
      {
        label: `$(check) ${t('Fixed')}`,
        run: async () => {
          const commitHash = await ask(t('Fixed'), t('Commit that fixes it'));
          if (commitHash) await disposeFinding(finding.id, { disposition: 'Fixed', commitHash });
          return !!commitHash;
        },
      },
      answer(`$(close) ${t('Rejected')}`, t('Rejected'), 'Rejected'),
      answer(`$(clock) ${t('Put off')}`, t('Put off'), 'Deferred'),
    ] : []),
    ...(finding.state === 'Answered' ? [
      { label: `$(check) ${t('Accept the answer')}`, run: async () => { await verifyFinding(finding.id); return true; } },
      {
        label: `$(debug-restart) ${t('Send it back')}`,
        run: async () => {
          const evidence = await ask(t('Send it back'), t('What shows that it is still wrong'));
          if (evidence) await reopenFinding(finding.id, { evidence });
          return !!evidence;
        },
      },
    ] : []),
    ...(finding.subjectMissionId ? [{ label: `$(rocket) ${t('Open Mission')}`, run: async () => { await vscode.commands.executeCommand('armada.resource.open', 'mission', finding.subjectMissionId); return false; } }] : []),
  ];
}

async function pick(findings: Finding[]): Promise<string | undefined> {
  if (findings.length === 0) {
    void vscode.window.showInformationMessage(`Armada: ${t('No open findings in this workspace.')}`);
    return undefined;
  }
  const rows = findings.map((finding) => ({ label: plainLine(findingTitle(finding), 120), description: findingOutcome(words, finding), detail: plainLine(findingPlace(finding)) || undefined, id: finding.id }));
  return (await vscode.window.showQuickPick(rows, { title: t('Findings in this workspace'), matchOnDescription: true, matchOnDetail: true }))?.id;
}

async function open(id: string): Promise<boolean> {
  const detail = await getFinding(id);
  const { finding } = detail;
  const argued = finding.state === 'Disputed' || finding.disputeUpheld !== null || detail.events.some((event) => event.act === 'Decided');
  const dispute = argued ? await getDispute(id).catch(() => null) : null;
  const decidedBy = dispute?.decidedByEmployeeId ? await getEmployee(dispute.decidedByEmployeeId).then((employee) => employee.name).catch(() => null) : dispute?.decidedByUserId ? t('A person') : null;
  await showPlainText(findingText(detail, dispute, decidedBy));
  const acts = findingActs(finding);
  if (acts.length === 0) return false;
  const act = await vscode.window.showQuickPick(acts, { title: plainLine(findingTitle(finding), 120), placeHolder: findingOutcome(words, finding), ignoreFocusOut: true });
  return act ? act.run() : false;
}

/** Offers the finding behind a problem, from the problem's menu. */
export class FindingActions implements vscode.CodeActionProvider {
  public provideCodeActions(_document: vscode.TextDocument, _range: vscode.Range, context: vscode.CodeActionContext): vscode.CodeAction[] {
    return context.diagnostics.filter((one) => one.source === FINDING_SOURCE && typeof one.code === 'string' && one.code.startsWith('fnd_')).map((one) => {
      const title = t('Show this finding and answer it');
      const action = new vscode.CodeAction(title, vscode.CodeActionKind.QuickFix);
      action.command = { command: OPEN_FINDING_COMMAND, title, arguments: [one.code] };
      action.diagnostics = [one];
      return action;
    });
  }
}

/** Registers the command that opens a finding and the menu entry on its problem. */
export function registerFindings(diagnostics: FindingDiagnostics, requireConnected: () => Promise<boolean>): vscode.Disposable[] {
  return [
    diagnostics,
    vscode.languages.registerCodeActionsProvider({ scheme: 'file' }, new FindingActions(), { providedCodeActionKinds: [vscode.CodeActionKind.QuickFix] }),
    vscode.commands.registerCommand(OPEN_FINDING_COMMAND, async (arg?: unknown) => {
      try {
        if (!(await requireConnected())) return;
        let id = typeof arg === 'string' && /^fnd_[\w-]+$/.test(arg) ? arg : undefined;
        if (!id) {
          await diagnostics.refresh();
          id = await pick(diagnostics.findings);
        }
        if (id && (await open(id))) await diagnostics.refresh();
      } catch (err) {
        void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
      }
    }),
  ];
}
