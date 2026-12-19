/*
 * The Briefs and Reports view, under the chat with the executives: what executives and their teams filed, newest first,
 * with briefs on their own when asked. A row says what the report is, who wrote it and how that area stands; it opens as a
 * page to read. The list reloads when a report is filed.
 */

import * as vscode from 'vscode';
import { enumerateReports } from 'armada-ai-client';
import type { EnumerationResult, PageParams, Report } from 'armada-ai-client/types/models';
import { healthWord } from '@dashboard/lib/executiveRecords';
import { REPORT_KIND_TEXT } from '@dashboard/lib/reports';
import { t } from '../../i18n';
import { describeError } from '../../transport/errors';
import { escapeMarkdown, relative, RecordTree, toneIcon, type RecordTreeText } from './recordTree';
import { titleView } from '../nav/viewTitles';

/** View id (package.json contributes.views.armada). */
export const REPORTS_VIEW_ID = 'armadaReports';

/** The live event a filed report raises. */
export const REPORT_EVENT = 'report.filed';

/** A report of the view. */
export interface ReportNode {
  recordKind: 'report';
  report: Report;
}

/** The tree item of a report. Pure, for tests. */
export function reportItem(report: Report): vscode.TreeItem {
  const health = healthWord(report.health);
  const kind = t(REPORT_KIND_TEXT[report.kind] ?? report.kind);
  const author = report.employeeName ?? report.employeeId;
  const item = new vscode.TreeItem(report.title, vscode.TreeItemCollapsibleState.None);
  item.id = `report:${report.id}`;
  // A healthy area needs no word of its own; anything else says so first.
  item.description = [report.health === 'Healthy' || report.health === 'Unknown' ? '' : t(health.text), kind, author, relative(report.createdUtc)].filter(Boolean).join(' \u00b7 ');
  item.iconPath = toneIcon(report.kind === 'Brief' ? 'book' : report.kind === 'Incident' ? 'flame' : 'note', health.tone === 'success' ? 'skipped' : health.tone);
  item.tooltip = new vscode.MarkdownString([
    `**${escapeMarkdown(report.title)}**`,
    escapeMarkdown(`${kind}, ${author}. ${t(health.text)}.`),
    report.issues?.length ? `${t('Open problems')}:\n${report.issues.slice(0, 5).map((line) => `- ${escapeMarkdown(line)}`).join('\n')}` : '',
  ].filter(Boolean).join('\n\n'));
  item.command = { command: 'armada.report.open', title: t('Open|verb'), arguments: [report.id] };
  item.contextValue = 'armadaReport';
  return item;
}

/** The Briefs and Reports tree. */
export class ReportsTreeProvider extends RecordTree<Report, ReportNode> {
  private _BriefsOnly = false;

  /**
   * @throws Error when isConnected is missing.
   */
  public constructor(isConnected: () => boolean) {
    super(isConnected, 'armada.reports.more');
  }

  /** Whether only briefs are listed. */
  public get briefsOnly(): boolean {
    return this._BriefsOnly;
  }

  /** Lists only briefs, or every report. */
  public async setBriefsOnly(value: boolean): Promise<void> {
    this._BriefsOnly = value;
    await this.reload();
  }

  protected read(page: PageParams): Promise<EnumerationResult<Report>> {
    return enumerateReports({ maxResults: page.maxResults, continuationToken: page.continuationToken, ...(this._BriefsOnly ? { kind: 'Brief' as const } : {}) });
  }

  protected rowOf(report: Report): ReportNode {
    return { recordKind: 'report', report };
  }

  protected itemOf(element: ReportNode): vscode.TreeItem {
    return reportItem(element.report);
  }

  protected text(): RecordTreeText {
    return { empty: this._BriefsOnly ? 'No briefs yet. A standing order can ask for one every morning.' : 'No briefs or reports yet', failed: 'Could not load the reports: {{error}}' };
  }
}

/** The report a command was given: a row of the view or an id; asks among the listed ones otherwise. */
async function resolveReport(arg: unknown, tree: ReportsTreeProvider): Promise<string | undefined> {
  if (arg && typeof arg === 'object' && (arg as ReportNode).recordKind === 'report') return (arg as ReportNode).report.id;
  if (typeof arg === 'string' && arg) return arg;
  if (!tree.records.length) await tree.reload();
  if (!tree.records.length) {
    void vscode.window.showInformationMessage(`Armada: ${t('No briefs or reports yet')}`);
    return undefined;
  }
  const picked = await vscode.window.showQuickPick(tree.records.map((report) => ({ label: report.title, description: [t(REPORT_KIND_TEXT[report.kind] ?? report.kind), report.employeeName, relative(report.createdUtc)].filter(Boolean).join(' \u00b7 '), id: report.id })), { title: t('Open which report?'), matchOnDescription: true });
  return picked?.id;
}

/** Registers the Briefs and Reports view and its commands. `open` shows a report as a page. */
export function registerReports(tree: ReportsTreeProvider, requireConnected: () => Promise<boolean>, open: (id: string) => Promise<void>): vscode.Disposable[] {
  const view = titleView(REPORTS_VIEW_ID, vscode.window.createTreeView(REPORTS_VIEW_ID, { treeDataProvider: tree }));
  const updateView = (): void => {
    view.description = tree.briefsOnly ? t('briefs only') : undefined;
    void vscode.commands.executeCommand('setContext', 'armada.reports.briefsOnly', tree.briefsOnly);
  };
  updateView();
  const register = (command: string, fn: (arg: unknown) => Promise<unknown>): vscode.Disposable => vscode.commands.registerCommand(command, async (arg: unknown) => {
    try {
      if (await requireConnected()) await fn(arg);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
  return [
    tree, view, tree.onDidChangeTreeData(updateView),
    register('armada.reports.show', async () => vscode.commands.executeCommand(`${REPORTS_VIEW_ID}.focus`)),
    register('armada.reports.refresh', () => tree.reload()),
    register('armada.reports.more', () => tree.loadMore()),
    register('armada.reports.briefsOnly', () => tree.setBriefsOnly(true)),
    register('armada.reports.showAll', () => tree.setBriefsOnly(false)),
    register('armada.report.open', async (arg) => {
      const id = await resolveReport(arg, tree);
      if (id) await open(id);
    }),
  ];
}
