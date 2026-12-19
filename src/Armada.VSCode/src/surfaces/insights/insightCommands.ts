/*
 * Commands of Insights and lineages: open a view, change its range, export it, and open the lineage of one of the open
 * workspace's missions.
 */

import * as vscode from 'vscode';
import { exportInsights, exportInsightsJson, getMission } from 'armada-ai-client';
import type { InsightView, MissionSummary } from 'armada-ai-client/types/models';
import { DEFAULT_INSIGHT_RANGE, INSIGHT_RANGES } from '@dashboard/lib/insights';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { formatAge } from '../../util/format';
import { humanize } from '../ops/presentation';
import { INSIGHT_VIEWS, InsightPageName, INSIGHTS_EXPORT_COMMAND, insightsId, INSIGHTS_RANGE_COMMAND, OPEN_INSIGHTS_COMMAND, OVERVIEW, readInsightsId } from './insightPages';

export const OPEN_COST_COMMAND = 'armada.insights.cost';
export const OPEN_LINEAGE_COMMAND = 'armada.lineage.open';

export interface InsightHooks {
  requireConnected: () => Promise<boolean>;
  openInsights: (id: string) => Promise<void>;
  openLineage: (id: string) => Promise<void>;
  /** The vessel whose repository is open here, when there is one, and its missions, newest first. With none, every mission. */
  workspaceMissions: () => Promise<{ vesselName: string | null; missions: MissionSummary[] }>;
}

const asName = (value: unknown): InsightPageName => readInsightsId(`${typeof value === 'string' ? value : OVERVIEW}@`).name;
const asRange = (value: unknown): string => readInsightsId(`${OVERVIEW}@${typeof value === 'string' ? value : DEFAULT_INSIGHT_RANGE}`).range;

async function pickRange(current: string): Promise<string | undefined> {
  const picked = await vscode.window.showQuickPick(INSIGHT_RANGES.map((range) => ({ label: t(range.label), description: range.key === current ? t('shown now') : undefined, range: range.key })), { title: t('Which time?') });
  return picked?.range;
}

async function pickView(): Promise<InsightView | undefined> {
  const picked = await vscode.window.showQuickPick(INSIGHT_VIEWS.map(({ view, label, help }) => ({ label: t(label), detail: t(help), view })), { title: t('Export which view?') });
  return picked?.view;
}

async function exportView(name: InsightPageName, range: string): Promise<void> {
  const view = name === OVERVIEW ? await pickView() : name;
  if (!view) return;
  const format = await vscode.window.showQuickPick([
    { label: 'CSV', detail: t('One line for each number, for a spreadsheet'), json: false },
    { label: 'JSON', detail: t('Everything as the Admiral sends it'), json: true },
  ], { title: t('Export as what?') });
  if (!format) return;
  const folder = vscode.workspace.workspaceFolders?.find((one) => one.uri.scheme === 'file')?.uri;
  const file = `armada-insights-${view.toLowerCase()}-${range}.${format.json ? 'json' : 'csv'}`;
  const target = await vscode.window.showSaveDialog({ title: t('Save the export'), defaultUri: folder ? vscode.Uri.joinPath(folder, file) : vscode.Uri.file(file) });
  if (!target) return;
  const text = format.json ? JSON.stringify(await exportInsightsJson(view, { range }), null, 2) : await exportInsights(view, { range });
  await vscode.workspace.fs.writeFile(target, new TextEncoder().encode(text));
  const open = t('Open|verb');
  if ((await vscode.window.showInformationMessage(`Armada: ${tf('{{name}} is saved.', { name: target.path.slice(target.path.lastIndexOf('/') + 1) })}`, open)) === open) await vscode.commands.executeCommand('vscode.open', target);
}

/** The id of a mission from a tree item, a page or a plain id. */
function missionIdOf(arg: unknown): string | undefined {
  if (typeof arg === 'string') return arg.startsWith('msn_') ? arg : undefined;
  const mission = (arg as { mission?: { id?: unknown } } | undefined)?.mission;
  return typeof mission?.id === 'string' ? mission.id : undefined;
}

async function pickMission(hooks: InsightHooks): Promise<string | undefined> {
  const { vesselName, missions } = await hooks.workspaceMissions();
  if (!missions.length) {
    void vscode.window.showInformationMessage(`Armada: ${vesselName ? tf('{{vessel}} has no missions yet.', { vessel: vesselName }) : t('There are no missions yet.')}`);
    return undefined;
  }
  const picked = await vscode.window.showQuickPick(missions.map((mission) => ({ label: mission.title || mission.id, description: `${t(humanize(mission.status))} \u00b7 ${formatAge(mission.createdUtc)}`, detail: mission.id, id: mission.id })), {
    title: vesselName ? tf('Which mission on {{vessel}}?', { vessel: vesselName }) : t('Which mission?'), placeHolder: t('Its lineage shows everything that the same request caused'), matchOnDetail: true,
  });
  return picked?.id;
}

async function openLineage(hooks: InsightHooks, arg: unknown): Promise<void> {
  if (typeof arg === 'string' && arg.startsWith('lin_')) return hooks.openLineage(arg);
  const missionId = missionIdOf(arg) ?? await pickMission(hooks);
  if (!missionId) return;
  const { lineageId } = await getMission(missionId);
  if (lineageId) return hooks.openLineage(lineageId);
  void vscode.window.showInformationMessage(`Armada: ${t('This mission is from before Armada kept lineages, so it has none.')}`);
}

/** Registers the commands. Each connects first when it must, and says why it failed. */
export function registerInsights(hooks: InsightHooks): vscode.Disposable[] {
  const register = (id: string, run: (...args: unknown[]) => Promise<void>): vscode.Disposable => vscode.commands.registerCommand(id, async (...args: unknown[]) => {
    if (!(await hooks.requireConnected())) return;
    try {
      await run(...args);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
  return [
    register(OPEN_INSIGHTS_COMMAND, (name, range) => hooks.openInsights(insightsId(asName(name), asRange(range)))),
    register(OPEN_COST_COMMAND, () => hooks.openInsights(insightsId('Cost', '30d'))),
    register(INSIGHTS_RANGE_COMMAND, async (name, range) => {
      const next = await pickRange(asRange(range));
      if (next) await hooks.openInsights(insightsId(asName(name), next));
    }),
    register(INSIGHTS_EXPORT_COMMAND, (name, range) => exportView(asName(name), asRange(range))),
    register(OPEN_LINEAGE_COMMAND, (arg) => openLineage(hooks, arg)),
  ];
}
