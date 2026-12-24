/*
 * What reviewers found in the work on the open workspace, as problems on their file and line with where each stands.
 * A finding that is settled leaves the list. Nothing is written to the workspace, and a path that leaves the folder is
 * not followed. The text of a finding is an agent's, so it is shown as plain text only.
 */

import * as vscode from 'vscode';
import { enumerateFindings } from 'armada-ai-client';
import type { Finding } from 'armada-ai-client/types/models';
import { findingOutcome } from '@dashboard/lib/feedbackWords';
import { t, tf, TemplateParams } from '../../i18n';
import { normalizeRelPath } from '../../util/format';
import { plainLine } from './plainText';

const PAGE = 100;
/** Most findings read for one vessel. */
const MAX_PAGES = 5;
/** Longest text of one problem. */
const MAX_TEXT = 1000;

export const FINDING_SOURCE = 'Armada';

/** A folder of the workspace and the vessel it is a checkout of. */
export interface FindingFolder {
  folderPath: string;
  vessel: { id: string };
}

export interface FindingDiagnosticsDeps {
  isConnected(): boolean;
  folders(): FindingFolder[];
  /** The setting armada.findings.showInProblems. */
  isEnabled(): boolean;
  log?(line: string): void;
  /** Delay before a burst of events reads again. Default 500 ms. */
  debounceMs?: number;
}

const words = (key: string, params?: TemplateParams): string => (params ? tf(key, params) : t(key));

/** A finding's file inside the repository, or null when it names none or one outside it. */
export function findingPath(file: string | null | undefined): string | null {
  if (!file || /^(?:[a-zA-Z]:|[\\/]{2})|[\u0000-\u001f]/.test(file)) return null;
  const path = normalizeRelPath(file.trim());
  return path && !path.split('/').some((segment) => segment === '..') ? path : null;
}

/** The line a finding points at, from 1: its line, else the "file:line" its evidence starts with; null when it names none. */
export function findingLine(finding: Pick<Finding, 'line' | 'file' | 'evidence'>): number | null {
  if (finding.line && finding.line > 0) return finding.line;
  const file = findingPath(finding.file);
  const match = /^([^\n:]+):(\d+)/.exec(finding.evidence ?? '');
  if (!file || !match || findingPath(match[1]) !== file) return null;
  const line = Number(match[2]);
  return line > 0 ? line : null;
}

/** The problem of one finding: where it stands, what is wrong and the fix it asks for, on its line (the first without one). */
export function findingDiagnostic(finding: Finding): vscode.Diagnostic {
  const line = Math.max(0, (findingLine(finding) ?? 1) - 1);
  const message = [
    `${findingOutcome(words, finding)}: ${plainLine(finding.scenario, MAX_TEXT)}`,
    finding.requiredFix ? `${t('What would settle it')}: ${plainLine(finding.requiredFix, MAX_TEXT)}` : '',
    finding.authorEmployeeName ? `${t('Raised by')}: ${plainLine(finding.authorEmployeeName, 120)}` : '',
  ].filter(Boolean).join('\n');
  const diagnostic = new vscode.Diagnostic(new vscode.Range(line, 0, line, 1000), message, finding.severity === 'Blocking' ? vscode.DiagnosticSeverity.Warning : vscode.DiagnosticSeverity.Information);
  diagnostic.source = FINDING_SOURCE;
  diagnostic.code = finding.id;
  return diagnostic;
}

/** Keeps the problems in step with the findings of the open workspace. */
export class FindingDiagnostics {
  private readonly _Deps: FindingDiagnosticsDeps;
  private readonly _Collection: vscode.DiagnosticCollection;
  private _Sequence = 0;
  private _Timer: ReturnType<typeof setTimeout> | undefined;
  private _Folders = '';

  /** The unsettled findings of the open workspace, newest first. */
  public findings: Finding[] = [];

  public constructor(deps: FindingDiagnosticsDeps) {
    if (!deps) throw new Error('deps is required');
    this._Deps = deps;
    this._Collection = vscode.languages.createDiagnosticCollection('armada-findings');
  }

  /** Reads again when an event changes a finding. */
  public onEvent(type: string): void {
    if (type.startsWith('finding.') || type.startsWith('dispute.')) this.schedule();
  }

  /** Reads again when the folders match other vessels than before. */
  public onFolders(): void {
    const key = this._Deps.folders().map((folder) => `${folder.folderPath}=${folder.vessel.id}`).sort().join('|');
    if (key === this._Folders) return;
    this._Folders = key;
    this.schedule();
  }

  public schedule(): void {
    if (this._Timer) return;
    this._Timer = setTimeout(() => {
      this._Timer = undefined;
      void this.refresh();
    }, this._Deps.debounceMs ?? 500);
  }

  /** Reads the findings now. A failed read keeps what is shown; never throws. */
  public async refresh(): Promise<void> {
    const sequence = ++this._Sequence;
    const folders = this._Deps.folders();
    if (!this._Deps.isConnected() || folders.length === 0) {
      this.findings = [];
      this._Collection.clear();
      return;
    }
    const byVessel = new Map<string, Finding[]>();
    try {
      for (const vesselId of new Set(folders.map((folder) => folder.vessel.id))) byVessel.set(vesselId, await this.read(vesselId));
    } catch (err) {
      this._Deps.log?.(`Findings: ${err instanceof Error ? err.message : String(err)}`);
      return;
    }
    if (sequence !== this._Sequence) return;
    this.findings = [...byVessel.values()].flat();
    this._Collection.clear();
    if (!this._Deps.isEnabled()) return;
    const files = new Map<string, { uri: vscode.Uri; items: vscode.Diagnostic[] }>();
    for (const folder of folders) {
      for (const finding of byVessel.get(folder.vessel.id) ?? []) {
        const path = findingPath(finding.file);
        if (!path) continue;
        const uri = vscode.Uri.joinPath(vscode.Uri.file(folder.folderPath), path);
        const file = files.get(uri.toString()) ?? { uri, items: [] };
        file.items.push(findingDiagnostic(finding));
        files.set(uri.toString(), file);
      }
    }
    for (const { uri, items } of files.values()) this._Collection.set(uri, items);
  }

  public dispose(): void {
    if (this._Timer) clearTimeout(this._Timer);
    this._Sequence++;
    this._Collection.dispose();
  }

  private async read(vesselId: string): Promise<Finding[]> {
    const found: Finding[] = [];
    let continuationToken: string | null | undefined;
    for (let page = 0; page < MAX_PAGES; page++) {
      const result = await enumerateFindings({ vesselId, unsettledOnly: true, maxResults: PAGE, ...(continuationToken ? { continuationToken } : {}) });
      found.push(...result.objects);
      continuationToken = result.continuationToken;
      if (!continuationToken) break;
    }
    return found;
  }
}
