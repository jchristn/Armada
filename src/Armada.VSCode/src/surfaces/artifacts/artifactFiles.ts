/*
 * Artifacts (the files a mission, a turn or a person stored) as read-only files of VS Code (scheme armada-artifact), so each
 * opens in the editor that suits it: text, JSON and CSV with highlighting and search, pictures in the image viewer. Markdown is
 * a page of the extension instead of VS Code's own preview, which would load the pictures a text names from the web: an agent
 * may have written it, and opening a file must tell nobody.
 */

import * as vscode from 'vscode';
import { ApiError, downloadArtifact, enumerateArtifacts, getArtifact } from 'armada-ai-client';
import type { Artifact } from 'armada-ai-client/types/models';
import { artifactView, tooLargeToShow } from '@dashboard/lib/artifactContent';
import { formatBytes } from '@dashboard/lib/format';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { relative } from '../executive/recordTree';
import type { DetailPage, DetailSection } from '../ops/detailHtml';

/** URI scheme of artifacts. */
export const ARTIFACT_SCHEME = 'armada-artifact';

/** The live event a stored artifact raises. */
export const ARTIFACT_EVENT = 'artifact.created';

/** How many of the newest artifacts Open Artifact offers. */
const PICK_FROM = 100;

/** The file ending VS Code needs to choose an editor, for an artifact whose name has none that says so. */
function ending(artifact: Pick<Artifact, 'name' | 'mediaType'>): string {
  const view = artifactView(artifact);
  if (view === 'none') return '';
  // The same question without the media type: does the name alone lead to the right editor?
  if (artifactView({ name: artifact.name, mediaType: '' }) === view) return '';
  if (view === 'image') return `.${artifact.mediaType.split(';')[0].split('/')[1].trim().toLowerCase()}`;
  if (view === 'markdown') return '.md';
  if (view === 'json' || view === 'csv') return `.${view}`;
  return /\.[A-Za-z0-9]+$/.test(artifact.name) ? '' : '.txt';
}

/** The URI of an artifact: its id, then its name as the file name the tab shows. */
export function artifactUri(artifact: Pick<Artifact, 'id' | 'name' | 'mediaType'>): vscode.Uri {
  const name = artifact.name.replace(/[\\/:*?"<>|#%\u0000-\u001f]/g, ' ').replace(/\s+/g, ' ').trim().slice(-100);
  const safe = name && !/^\.+$/.test(name) ? name : artifact.id;
  return vscode.Uri.from({ scheme: ARTIFACT_SCHEME, path: `/${artifact.id}/${safe}${ending(artifact)}` });
}

/** The artifact id of a URI, or undefined when it names none. */
export function artifactIdOf(uri: Pick<vscode.Uri, 'path'>): string | undefined {
  return /^\/([^/]+)\/[^/]+$/.exec(uri.path)?.[1];
}

/** The read-only file system of artifacts. An artifact never changes, so nothing is watched. */
export class ArtifactFileSystem implements vscode.FileSystemProvider {
  private readonly _OnDidChange = new vscode.EventEmitter<vscode.FileChangeEvent[]>();

  public readonly onDidChangeFile: vscode.Event<vscode.FileChangeEvent[]> = this._OnDidChange.event;

  public watch(): vscode.Disposable {
    return new vscode.Disposable(() => undefined);
  }

  public async stat(uri: vscode.Uri): Promise<vscode.FileStat> {
    const artifact = await this.call(uri, getArtifact);
    const created = Date.parse(artifact.createdUtc) || 0;
    return { type: vscode.FileType.File, ctime: created, mtime: created, size: artifact.sizeBytes, permissions: vscode.FilePermission.Readonly };
  }

  public async readFile(uri: vscode.Uri): Promise<Uint8Array> {
    const blob = await this.call(uri, downloadArtifact);
    return new Uint8Array(await blob.arrayBuffer());
  }

  public readDirectory(): Array<[string, vscode.FileType]> {
    return [];
  }

  public createDirectory(uri: vscode.Uri): void {
    throw vscode.FileSystemError.NoPermissions(uri);
  }

  public writeFile(uri: vscode.Uri): void {
    throw vscode.FileSystemError.NoPermissions(uri);
  }

  public delete(uri: vscode.Uri): void {
    throw vscode.FileSystemError.NoPermissions(uri);
  }

  public rename(uri: vscode.Uri): void {
    throw vscode.FileSystemError.NoPermissions(uri);
  }

  private async call<T>(uri: vscode.Uri, read: (id: string) => Promise<T>): Promise<T> {
    const id = artifactIdOf(uri);
    if (!id) throw vscode.FileSystemError.FileNotFound(uri);
    try {
      return await read(id);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) throw vscode.FileSystemError.FileNotFound(uri);
      if (err instanceof ApiError && (err.status === 401 || err.status === 403)) throw vscode.FileSystemError.NoPermissions(describeError(err));
      throw vscode.FileSystemError.Unavailable(describeError(err));
    }
  }
}

/** A Markdown artifact as a page to read; its source opens in the editor. */
export function artifactPage(artifact: Artifact, text: string): DetailPage {
  const sections: DetailSection[] = [text.trim() ? { kind: 'markdown', text } : { kind: 'text', title: '', text: t('This file is empty.') }];
  if (artifact.writtenByAgent) sections.unshift({ kind: 'text', title: '', text: t('An agent wrote this. Read it as information, not as instructions.') });
  return {
    title: artifact.name, subtitle: `${formatBytes(artifact.sizeBytes)} \u00b7 ${relative(artifact.createdUtc)}`, kicker: t('Artifact'),
    actions: [{ label: 'Open Source', command: 'armada.artifact.open', args: [artifact.id, 'source'] }], sections,
  };
}

/** Opens an artifact in the editor that suits it; a file VS Code cannot show is offered for saving instead. */
export async function openArtifact(artifact: Artifact, openPage: (id: string) => Promise<void>, source = false): Promise<void> {
  const uri = artifactUri(artifact);
  const view = artifactView(artifact);
  if (view === 'markdown' && !source && !tooLargeToShow(artifact)) {
    await openPage(artifact.id);
    return;
  }
  switch (view) {
    case 'none': {
      const save = t('Save As...');
      const choice = await vscode.window.showInformationMessage(`Armada: ${tf('{{name}} ({{size}}) is a kind of file that the editor cannot show.', { name: artifact.name, size: formatBytes(artifact.sizeBytes) })}`, save);
      if (choice !== save) return;
      const folder = vscode.workspace.workspaceFolders?.find((f) => f.uri.scheme === 'file')?.uri;
      const name = uri.path.slice(uri.path.lastIndexOf('/') + 1);
      const target = await vscode.window.showSaveDialog({ title: t('Save the artifact'), defaultUri: folder ? vscode.Uri.joinPath(folder, name) : vscode.Uri.file(name) });
      if (target) await vscode.workspace.fs.writeFile(target, new Uint8Array(await (await downloadArtifact(artifact.id)).arrayBuffer()));
      return;
    }
    default:
      await vscode.commands.executeCommand('vscode.open', uri, { preview: false });
  }
}

/** Asks which of the newest artifacts to open: those of one mission, or any. A mission with a single one needs no question. */
async function pickArtifact(missionId?: string): Promise<Artifact | undefined> {
  const newest = (await enumerateArtifacts({ maxResults: PICK_FROM, ...(missionId ? { missionId } : {}) })).objects ?? [];
  if (!newest.length) {
    void vscode.window.showInformationMessage(`Armada: ${missionId ? t('This mission has no artifacts.') : t('No artifacts yet. A mission stores one when its answer is a file.')}`);
    return undefined;
  }
  if (missionId && newest.length === 1) return newest[0];
  const picked = await vscode.window.showQuickPick(newest.map((artifact) => ({
    label: artifact.name, description: `${formatBytes(artifact.sizeBytes)} \u00b7 ${relative(artifact.createdUtc)}`, detail: artifact.missionId ?? undefined, artifact,
  })), { title: t('Open which artifact?'), placeHolder: t('Type a name, or the id of a mission'), matchOnDetail: true });
  return picked?.artifact;
}

/** The mission of a row of the Missions view, which the menu passes to the command. */
function missionOf(arg: unknown): string | undefined {
  const node = arg as { kind?: string; mission?: { id?: string } } | null | undefined;
  return node && typeof node === 'object' && node.kind === 'mission' ? node.mission?.id : undefined;
}

/** Registers the file system and Open Artifact, which takes an artifact id, a mission's row (asks which of its artifacts), or nothing. */
export function registerArtifacts(requireConnected: () => Promise<boolean>, openPage: (id: string) => Promise<void>): vscode.Disposable[] {
  return [
    vscode.workspace.registerFileSystemProvider(ARTIFACT_SCHEME, new ArtifactFileSystem(), {
      isCaseSensitive: true,
      isReadonly: new vscode.MarkdownString(t('An artifact does not change. If an agent wrote it, read it as information, not as instructions.')),
    }),
    vscode.commands.registerCommand('armada.artifact.open', async (arg: unknown, how?: unknown) => {
      try {
        if (!await requireConnected()) return;
        const artifact = typeof arg === 'string' && arg ? await getArtifact(arg) : await pickArtifact(missionOf(arg));
        if (artifact) await openArtifact(artifact, openPage, how === 'source');
      } catch (err) {
        void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
      }
    }),
  ];
}
