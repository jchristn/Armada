/*
 * Artifacts (the files a mission, a turn or a person stored) as read-only files of VS Code (scheme armada-artifact), so each
 * opens in the editor that suits it: Markdown as a preview, text, JSON and CSV with highlighting and search, pictures in the
 * image viewer. The content may come from an agent: it is only ever shown, and the editor says where it came from.
 */

import * as vscode from 'vscode';
import { ApiError, downloadArtifact, enumerateArtifacts, getArtifact } from 'armada-ai-client';
import type { Artifact } from 'armada-ai-client/types/models';
import { artifactView } from '@dashboard/lib/artifactContent';
import { formatBytes } from '@dashboard/lib/format';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { relative } from '../executive/recordTree';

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

/** Opens an artifact in the editor that suits it; a file VS Code cannot show is offered for saving instead. */
export async function openArtifact(artifact: Artifact): Promise<void> {
  const uri = artifactUri(artifact);
  switch (artifactView(artifact)) {
    case 'markdown':
      await vscode.commands.executeCommand('markdown.showPreview', uri);
      return;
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

/** Asks which of the newest artifacts to open. */
async function pickArtifact(): Promise<Artifact | undefined> {
  const newest = (await enumerateArtifacts({ maxResults: PICK_FROM })).objects ?? [];
  if (!newest.length) {
    void vscode.window.showInformationMessage(`Armada: ${t('No artifacts yet. A mission stores one when its answer is a file.')}`);
    return undefined;
  }
  const picked = await vscode.window.showQuickPick(newest.map((artifact) => ({
    label: artifact.name, description: `${formatBytes(artifact.sizeBytes)} \u00b7 ${relative(artifact.createdUtc)}`, detail: artifact.missionId ?? undefined, artifact,
  })), { title: t('Open which artifact?'), placeHolder: t('Type a name, or the id of a mission'), matchOnDetail: true });
  return picked?.artifact;
}

/** Registers the file system and Open Artifact, which takes an artifact id or asks for one. */
export function registerArtifacts(requireConnected: () => Promise<boolean>): vscode.Disposable[] {
  return [
    vscode.workspace.registerFileSystemProvider(ARTIFACT_SCHEME, new ArtifactFileSystem(), {
      isCaseSensitive: true,
      isReadonly: new vscode.MarkdownString(t('An artifact does not change. If an agent wrote it, read it as information, not as instructions.')),
    }),
    vscode.commands.registerCommand('armada.artifact.open', async (arg: unknown) => {
      try {
        if (!await requireConnected()) return;
        const artifact = typeof arg === 'string' && arg ? await getArtifact(arg) : await pickArtifact();
        if (artifact) await openArtifact(artifact);
      } catch (err) {
        void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
      }
    }),
  ];
}
