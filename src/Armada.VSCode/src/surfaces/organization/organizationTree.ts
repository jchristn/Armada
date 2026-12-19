/*
 * The Organization view: every employee under its manager. An employee whose manager the caller may not see stands at
 * the top. A row shows the employee's title and duties (the kinds of work it may be given), who hired it, and the
 * organization's advice about it; it opens the employee's page in an editor tab on click, and offers the employee
 * commands in its menu (hire under it, move, retune, trials, talk, send, retire, bring back: orgChanges.ts and
 * employeeSpec.ts). A directory search shows who matches in place of the tree, and retired employees show on request.
 * The tree reloads on employee.changed.
 */

import * as vscode from 'vscode';
import { getEmployeeByName, getOrganizationAdvice, getOrganizationTree } from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import type { DirectoryEntry, DirectorySearchQuery, Employee, OrganizationAdvice, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { ADVICE_KIND_TEXT } from '@dashboard/lib/organization';
import { nextWakeText } from '@dashboard/lib/standingOrders';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { say } from '../executive/executivePages';
import { relative } from '../executive/recordTree';
import { directoryNode, exposureText, findInDirectory, parseDirectorySearch } from './directorySearch';
import { employeeActionIndex, employeeDescription, listEmployees } from './employeeSpec';
import { CHANGE_TEXT, DIRECTORY_TEXT, dutyLine, EMPLOYEE_TEXT, RESTORE_TEXT, TREE_TEXT } from './organizationText';
import { titleView } from '../nav/viewTitles';

/** View id (package.json contributes.views.armada). */
export const ORGANIZATION_VIEW_ID = 'armadaOrganization';

/** The live event an employee change raises. */
export const EMPLOYEE_EVENT = 'employee.changed';

/** Trees read per request. */
const PAGE_SIZE = 200;

/** A row: an employee, or a message (an error, or an empty organization). */
export type OrganizationNode =
  | { orgKind: 'employee'; node: OrganizationTreeNode; parent?: OrganizationNode; entry?: DirectoryEntry }
  | { orgKind: 'message'; label: string; icon: string };

function escapeMarkdown(text: string): string {
  return text.replace(/[\\`*_{}[\]()#+\-.!|<>]/g, (c) => `\\${c}`);
}

/** What a row says beyond the employee itself: who hired it, the advice about it, and its directory entry in a search. */
export interface EmployeeRowExtras {
  /** Name of the employee that hired it, when the caller can see it. */
  hiredBy?: string;
  advice?: OrganizationAdvice[];
  entry?: DirectoryEntry;
}

/** Who made an employee and when ("Hired by VP of Product", "Created by a person"). */
export function provenance(employee: Pick<Employee, 'createdByEmployeeId' | 'createdByUserId' | 'createdUtc'>, hiredBy?: string): string {
  const who = employee.createdByEmployeeId ? (hiredBy ? tf(CHANGE_TEXT.hiredBy, { name: hiredBy }) : '') : employee.createdByUserId ? t(CHANGE_TEXT.createdByPerson) : '';
  const when = employee.createdUtc ? tf(CHANGE_TEXT.since, { date: new Date(employee.createdUtc).toLocaleDateString() }) : '';
  return [who, when].filter(Boolean).join(' \u00b7 ');
}

/** The advice of a row, first in its description so a narrow side bar still shows it: what it is, or how many. */
function adviceText(advice: OrganizationAdvice[]): string {
  if (advice.length > 1) return tf(CHANGE_TEXT.adviceCount, { count: advice.length });
  return advice.length ? t(ADVICE_KIND_TEXT[advice[0].kind] ?? advice[0].message) : '';
}

/** The tree item for an employee. Pure, for tests. */
export function employeeItem(node: OrganizationTreeNode, managerName?: string, extras: EmployeeRowExtras = {}): vscode.TreeItem {
  const employee = node.employee;
  const advice = extras.advice ?? [];
  const skills = extras.entry?.skills ?? [];
  const item = new vscode.TreeItem(employee.name, node.reports.length ? vscode.TreeItemCollapsibleState.Expanded : vscode.TreeItemCollapsibleState.None);
  item.id = `employee:${employee.id}`;
  item.description = [adviceText(advice), employeeDescription({ title: employee.title, duties: employee.duties, status: employee.status }), skills.join(', ')].filter(Boolean).join(' \u00b7 ');
  item.iconPath = employee.status === 'Frozen'
    ? new vscode.ThemeIcon('debug-pause', new vscode.ThemeColor('list.warningForeground'))
    : new vscode.ThemeIcon(employee.status === 'Retired' ? 'circle-slash' : employee.runtimeKind === 'Remote' ? 'globe' : employee.hasOffice ? 'briefcase' : 'account',
      // As the Org Chart's dot: an employee with advice is marked in the warning color.
      advice.length && employee.status !== 'Retired' ? new vscode.ThemeColor('list.warningForeground') : undefined);
  item.tooltip = new vscode.MarkdownString([
    `**${escapeMarkdown(employee.name)}**${employee.title ? ` \u00b7 ${escapeMarkdown(employee.title)}` : ''}`,
    employee.description ? escapeMarkdown(employee.description) : '',
    employee.duties.length ? `${t(TREE_TEXT.duties)}:\n${employee.duties.map((duty) => `- ${escapeMarkdown(dutyLine(duty))}`).join('\n')}\n\n${t(EMPLOYEE_TEXT.dutyExplanation)}` : '',
    skills.length ? escapeMarkdown(tf(DIRECTORY_TEXT.skills, { skills: skills.join(', ') })) : '',
    managerName ? escapeMarkdown(tf(TREE_TEXT.reportsTo, { name: managerName })) : employee.parentEmployeeId ? '' : t(TREE_TEXT.root),
    node.reports.length ? tf(TREE_TEXT.reports, { count: node.reports.length }) : '',
    node.nextWake && employee.status !== 'Retired' ? escapeMarkdown(nextWakeText(say, node.nextWake, relative)) : '',
    employee.shared ? t(TREE_TEXT.shared) : '',
    employee.runtimeKind === 'Remote' ? t(DIRECTORY_TEXT.remote) : '',
    exposureText(employee.exposure),
    extras.entry?.reach?.text ? escapeMarkdown(extras.entry.reach.text) : '',
    escapeMarkdown(provenance(employee, extras.hiredBy)),
    advice.length ? `${t(CHANGE_TEXT.advice)}:\n${advice.map((a) => `- ${escapeMarkdown(a.message)} ${escapeMarkdown(a.suggestion)}`).join('\n')}` : '',
  ].filter(Boolean).join('\n\n'));
  item.contextValue = `armadaEmployee armadaEmployee.${employee.status.toLowerCase()}${employee.isBuiltIn ? ' armadaEmployee.builtIn' : ' armadaEmployee.own'}`;
  item.command = { command: 'armada.employee.open', title: t('Open|verb'), arguments: [employee.id] };
  return item;
}

/** The Organization tree. */
export class OrganizationTreeProvider implements vscode.TreeDataProvider<OrganizationNode>, vscode.Disposable {
  private readonly _IsConnected: () => boolean;
  private readonly _OnDidChange = new vscode.EventEmitter<OrganizationNode | undefined>();
  private _Roots: OrganizationNode[] = [];
  private _Employees = new Map<string, Employee>();
  private _Advice = new Map<string, OrganizationAdvice[]>();
  private _Loaded = false;
  private _Error: string | undefined;
  private _Loading: Promise<void> | undefined;
  private _SearchLine = '';
  private _Query: DirectorySearchQuery | null = null;
  private _ShowRetired = false;
  /** A change arrived while a load was running, so what that load reads may already be old. */
  private _Stale = false;

  public readonly onDidChangeTreeData: vscode.Event<OrganizationNode | undefined> = this._OnDidChange.event;

  /**
   * @throws Error when isConnected is missing.
   */
  public constructor(isConnected: () => boolean) {
    if (!isConnected) throw new Error('isConnected is required');
    this._IsConnected = isConnected;
  }

  /** The last load error, if any. */
  public get error(): string | undefined {
    return this._Error;
  }

  /** The directory search in force as it was typed, or empty. */
  public get search(): string {
    return this._SearchLine;
  }

  /** How many employees the directory search found. */
  public get matches(): number {
    return this._Query ? this._Roots.length : 0;
  }

  /** Whether retired employees are shown. */
  public get showRetired(): boolean {
    return this._ShowRetired;
  }

  /**
   * Shows who matches a directory search in place of the tree; an empty line brings the tree back.
   * @throws Error for a duty that does not exist.
   */
  public async setSearch(line: string): Promise<void> {
    this._Query = parseDirectorySearch(line);
    this._SearchLine = this._Query ? line.trim() : '';
    await this.reload();
  }

  /** Shows or hides retired employees. */
  public async setShowRetired(value: boolean): Promise<void> {
    this._ShowRetired = value;
    await this.reload();
  }

  /** Reads the organization again. Never throws. */
  public reload(): Promise<void> {
    if (!this._IsConnected()) {
      this.clear();
      return Promise.resolve();
    }
    if (this._Loading) {
      this._Stale = true;
      return this._Loading;
    }
    this._Loading = this.load().finally(() => {
      this._Loading = undefined;
      this._OnDidChange.fire(undefined);
    });
    return this._Loading;
  }

  /** Reads it again only when the view has shown it (poll ticks and live events). */
  public refreshIfLoaded(): void {
    if (this._Loaded || this._Loading) void this.reload();
  }

  /** Forgets everything (on disconnect, or before another Admiral's organization loads). */
  public clear(): void {
    if (this._Loading) this._Stale = true;
    this._Roots = [];
    this._Loaded = false;
    this._Error = undefined;
    this._OnDidChange.fire(undefined);
  }

  public async getChildren(element?: OrganizationNode): Promise<OrganizationNode[]> {
    if (element) return element.orgKind === 'employee' ? element.node.reports.map((node) => ({ orgKind: 'employee', node, parent: element })) : [];
    if (!this._IsConnected()) return [];
    if (!this._Loaded) await (this._Loading ?? this.start());
    if (this._Error) return [{ orgKind: 'message', label: tf(TREE_TEXT.failed, { error: this._Error }), icon: 'error' }, ...this._Roots];
    return this._Roots.length ? this._Roots : [{ orgKind: 'message', label: t(this._Query ? DIRECTORY_TEXT.noMatch : TREE_TEXT.empty), icon: 'info' }];
  }

  public getParent(element: OrganizationNode): OrganizationNode | undefined {
    return element.orgKind === 'employee' ? element.parent : undefined;
  }

  public getTreeItem(element: OrganizationNode): vscode.TreeItem {
    if (element.orgKind === 'employee') {
      const employee = element.node.employee;
      const hiredBy = employee.createdByEmployeeId ? this._Employees.get(employee.createdByEmployeeId)?.name : undefined;
      const managerName = element.parent?.orgKind === 'employee' ? element.parent.node.employee.name : element.entry?.managerName ?? undefined;
      return employeeItem(element.node, managerName, { hiredBy, advice: this._Advice.get(employee.id), entry: element.entry });
    }
    const item = new vscode.TreeItem(element.label, vscode.TreeItemCollapsibleState.None);
    item.id = `employee:message:${element.icon}`;
    item.iconPath = new vscode.ThemeIcon(element.icon);
    return item;
  }

  public dispose(): void {
    this._OnDidChange.dispose();
  }

  /** The first load, for a view that is waiting on it (no change event: the view already asks for the rows). */
  private start(): Promise<void> {
    this._Loading = this.load().finally(() => {
      this._Loading = undefined;
    });
    return this._Loading;
  }

  private async load(): Promise<void> {
    do {
      this._Stale = false;
      try {
        const query = this._Query;
        const [trees, found, advice] = await Promise.all([
          fetchAllPages((page) => getOrganizationTree({ ...page, includeRetired: this._ShowRetired }), { maxResults: PAGE_SIZE }),
          query ? findInDirectory(query) : undefined,
          // Advice is a hint on the rows: a server or a role that cannot read it still shows the tree.
          getOrganizationAdvice({ maxResults: PAGE_SIZE }).then((p) => p.objects ?? []).catch((): OrganizationAdvice[] => []),
        ]);
        this._Employees = new Map();
        const visit = (node: OrganizationTreeNode): void => {
          this._Employees.set(node.employee.id, node.employee);
          node.reports.forEach(visit);
        };
        trees.objects.forEach(visit);
        this._Roots = found
          ? found.map((entry) => ({ orgKind: 'employee', node: directoryNode(entry, this._Employees.get(entry.employeeId)), entry }))
          : trees.objects.map((node) => ({ orgKind: 'employee', node }));
        this._Advice = new Map();
        for (const a of advice) this._Advice.set(a.employeeId, [...(this._Advice.get(a.employeeId) ?? []), a]);
        this._Error = undefined;
      } catch (err) {
        this._Error = describeError(err);
      }
    } while (this._Stale && this._IsConnected());
    this._Loaded = this._IsConnected();
    if (!this._Loaded) this._Roots = [];
  }
}

/** The employee a command was given: a row of the view, an id (emp_...) or a name; asks among those `offer` takes when it was given none. */
export async function resolveEmployee(arg: unknown, offer: (employee: Employee) => boolean = (e) => e.status !== 'Retired', title = EMPLOYEE_TEXT.pick, nobody: string = TREE_TEXT.empty): Promise<string | undefined> {
  if (arg && typeof arg === 'object' && (arg as OrganizationNode).orgKind === 'employee') return (arg as Extract<OrganizationNode, { orgKind: 'employee' }>).node.employee.id;
  if (typeof arg === 'string' && arg) {
    if (arg.startsWith('emp_')) return arg;
    try {
      return (await getEmployeeByName(arg)).id;
    } catch (err) {
      if ((err as { status?: number }).status !== 404) throw err;
      void vscode.window.showWarningMessage(tf(EMPLOYEE_TEXT.notFound, { name: arg }));
      return undefined;
    }
  }
  const employees = (await listEmployees()).filter(offer);
  if (!employees.length) {
    void vscode.window.showInformationMessage(`Armada: ${t(nobody)}`);
    return undefined;
  }
  const picked = await vscode.window.showQuickPick(employees.map((e) => ({ label: e.name, description: employeeDescription(e), id: e.id })), { title: t(title), matchOnDescription: true });
  return picked?.id;
}

/** Registers the Organization view and the employee commands. */
export function registerOrganization(tree: OrganizationTreeProvider, requireConnected: () => Promise<boolean>): vscode.Disposable[] {
  const view = titleView(ORGANIZATION_VIEW_ID, vscode.window.createTreeView(ORGANIZATION_VIEW_ID, { treeDataProvider: tree, showCollapseAll: true }));
  const updateView = (): void => {
    view.description = tree.search ? tf(DIRECTORY_TEXT.showing, { search: tree.search }) : tree.showRetired ? t(DIRECTORY_TEXT.retiredShown) : undefined;
    view.message = tree.search && tree.matches ? tf(DIRECTORY_TEXT.matches, { count: tree.matches }) : undefined;
    void vscode.commands.executeCommand('setContext', 'armada.organization.searching', !!tree.search);
    void vscode.commands.executeCommand('setContext', 'armada.organization.retired', tree.showRetired);
  };
  updateView();
  const search = async (): Promise<void> => {
    const line = await vscode.window.showInputBox({
      title: t(DIRECTORY_TEXT.search), prompt: t(DIRECTORY_TEXT.searchPrompt), placeHolder: t(DIRECTORY_TEXT.searchExample), value: tree.search,
      validateInput: (value) => {
        try {
          parseDirectorySearch(value);
          return undefined;
        } catch (err) {
          return describeError(err);
        }
      },
    });
    if (line === undefined) return;
    await vscode.commands.executeCommand(`${ORGANIZATION_VIEW_ID}.focus`);
    await tree.setSearch(line);
  };
  const register = (command: string, fn: (arg: unknown) => Promise<unknown>): vscode.Disposable => vscode.commands.registerCommand(command, async (arg: unknown) => {
    try {
      if (!(await requireConnected())) return;
      await fn(arg);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
  const onEmployee = (command: string, ...rest: unknown[]) => async (arg: unknown): Promise<void> => {
    const employeeId = await resolveEmployee(arg);
    if (employeeId) await vscode.commands.executeCommand(command, 'employee', employeeId, ...rest);
  };
  return [
    tree, view, tree.onDidChangeTreeData(updateView),
    register('armada.organization.search', search),
    register('armada.organization.clearSearch', () => tree.setSearch('')),
    register('armada.organization.showRetired', () => tree.setShowRetired(true)),
    register('armada.organization.hideRetired', () => tree.setShowRetired(false)),
    register('armada.organization.refresh', () => tree.reload()),
    register('armada.employee.create', async () => vscode.commands.executeCommand('armada.resource.create', 'employee')),
    register('armada.employee.open', onEmployee('armada.resource.open')),
    register('armada.employee.edit', onEmployee('armada.resource.edit')),
    register('armada.employee.actions', onEmployee('armada.resource.action')),
    register('armada.employee.retire', onEmployee('armada.resource.action', employeeActionIndex(EMPLOYEE_TEXT.retire))),
    register('armada.employee.restore', async (arg) => {
      const employeeId = await resolveEmployee(arg, (e) => e.status === 'Retired', RESTORE_TEXT.pick, RESTORE_TEXT.nobody);
      if (employeeId) await vscode.commands.executeCommand('armada.resource.action', 'employee', employeeId, employeeActionIndex(RESTORE_TEXT.action));
    }),
  ];
}
