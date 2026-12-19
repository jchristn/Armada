/*
 * One finding, opened from its problem or from the list of the workspace: what is wrong, what was done and who decided,
 * as plain text, then the acts a person may take. The server decides who may; its refusal is shown as it is.
 */

import * as vscode from 'vscode';
import { disposeFinding, getDispute, getEmployee, getFinding, reopenFinding, verifyFinding } from 'armada-ai-client';
import type { Dispute, Finding, FindingAct, FindingDetail } from 'armada-ai-client/types/models';
import { DISPUTE_DECISION_TEXT, findingOutcome, findingPlace } from '@dashboard/lib/feedbackWords';
import { t, tf, TemplateParams } from '../../i18n';
import { describeError } from '../../transport/errors';
import { FINDING_SOURCE, FindingDiagnostics } from './findingDiagnostics';
import { part, plainLine, showPlainText } from './plainText';

export const OPEN_FINDING_COMMAND = 'armada.findings.open';

const words = (key: string, params?: TemplateParams): string => (params ? tf(key, params) : t(key));

const ACT_TEXT: Record<FindingAct, string> = {
  Filed: 'Found', Disposed: 'Answered', Verified: 'Checked and agreed', Reopened: 'Checked and not agreed', Decided: 'Decided',
  AmendmentStarted: 'The plan is being changed', AmendmentRefused: 'The plan was not changed', Escalated: 'Passed up',
};

/** A finding with its history as a plain text page. */
export function findingText({ finding, events }: FindingDetail, dispute: Dispute | null, decidedBy: string | null): string {
  return [
    findingOutcome(words, finding),
    [t(finding.severity === 'Blocking' ? 'Blocks the work' : 'Does not block the work'), findingPlace(finding)].filter(Boolean).join('\n'),
    finding.scenario,
    part(t('Found by'), finding.authorEmployeeName),
    part(t('Fix it asks for'), finding.requiredFix),
    part(t('Evidence'), finding.evidence),
    part(t('Reason'), finding.dispositionReason),
    part(t('Commit'), finding.commitHash),
    part(t('What the check found'), finding.verificationEvidence),
    dispute?.decision ? part(tf('{{name}} decided', { name: decidedBy ?? t('Somebody else') }), [t(DISPUTE_DECISION_TEXT[dispute.decision]), dispute.decisionReason].filter(Boolean).join('. ')) : '',
    part(t('History'), events.map((event) => `${new Date(event.createdUtc).toLocaleString()}: ${t(ACT_TEXT[event.act] ?? event.act)}`).join('\n')),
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
      const reason = await ask(title, t('The reviewer reads this.'));
      if (reason) await disposeFinding(finding.id, { disposition, reason });
      return !!reason;
    },
  });
  return [
    ...(open ? [
      {
        label: `$(check) ${t('It is fixed')}`,
        run: async () => {
          const commitHash = await ask(t('It is fixed'), t('Commit that fixes it'));
          if (commitHash) await disposeFinding(finding.id, { disposition: 'Fixed', commitHash });
          return !!commitHash;
        },
      },
      answer(`$(close) ${t('Reject it')}`, t('Reject it'), 'Rejected'),
      answer(`$(clock) ${t('Put it off until later')}`, t('Put it off until later'), 'Deferred'),
    ] : []),
    ...(finding.state === 'Answered' ? [
      { label: `$(check) ${t('Agree with the answer')}`, run: async () => { await verifyFinding(finding.id); return true; } },
      {
        label: `$(debug-restart) ${t('Not settled, open it again')}`,
        run: async () => {
          const evidence = await ask(t('Not settled, open it again'), t('What is still wrong?'));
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
  const rows = findings.map((finding) => ({ label: plainLine(finding.scenario, 120), description: findingOutcome(words, finding), detail: plainLine(findingPlace(finding)) || undefined, id: finding.id }));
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
  const act = await vscode.window.showQuickPick(acts, { title: plainLine(finding.scenario, 120), placeHolder: findingOutcome(words, finding), ignoreFocusOut: true });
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
