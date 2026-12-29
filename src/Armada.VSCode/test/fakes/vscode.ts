/*
 * A minimal fake of the `vscode` module, so unit tests run under the plain Node test runner without launching VS Code.
 * test/setup.ts redirects `require('vscode')` here. Tests script user responses through `fake` and inspect what the
 * extension did through its records.
 */
/* eslint-disable @typescript-eslint/no-explicit-any */
import * as path from 'path';

type Responder = ((...args: any[]) => any) | any;

/** Scripted responses and call records. */
export const fake = {
  config: new Map<string, unknown>(),
  configUpdates: [] as Array<{ key: string; value: unknown }>,
  messages: [] as Array<{ level: 'info' | 'warning' | 'error'; text: string; options?: unknown; items: string[] }>,
  executed: [] as Array<{ command: string; args: unknown[] }>,
  registered: new Map<string, (...args: any[]) => any>(),
  availableCommands: [] as string[],
  clipboard: '',
  openedExternal: [] as string[],
  openExternalResult: true,
  documents: [] as Array<{ language?: string; content?: string; uri: Uri }>,
  writtenFiles: new Map<string, string>(),
  /** What each Save dialog answers. */
  saveDialog: [] as Responder[],
  workspaceFolders: [] as Array<{ uri: Uri; name: string; index: number }>,
  quickPick: [] as Responder[],
  progressCancelled: false,
  inputBox: [] as Responder[],
  warning: [] as Responder[],
  info: [] as Responder[],
  error: [] as Responder[],
  executeHandlers: new Map<string, (...args: any[]) => any>(),
  statusBarItems: [] as FakeStatusBarItem[],
  /** Editor tabs made, with what was posted to each. */
  webviewPanels: [] as any[],
  logLines: [] as string[],
  /** What was said for a moment in the status bar. */
  statusMessages: [] as string[],
  /** What each progress notification reported. */
  progress: [] as any[],
  treeViews: [] as string[],
  /** The last tree view made, as the extension left it. */
  treeView: undefined as any,
  /** The editor in front, or undefined. */
  activeTextEditor: undefined as any,
  /** The last value set for each context key through setContext. */
  contextKeys(): Map<string, unknown> {
    const map = new Map<string, unknown>();
    for (const e of this.executed) if (e.command === 'setContext') map.set(e.args[0] as string, e.args[1]);
    return map;
  },
  reset(): void {
    this.config.clear();
    this.configUpdates = [];
    this.messages = [];
    this.executed = [];
    this.registered.clear();
    this.availableCommands = [];
    this.clipboard = '';
    this.openedExternal = [];
    this.openExternalResult = true;
    this.documents = [];
    this.writtenFiles.clear();
    this.saveDialog = [];
    this.workspaceFolders = [];
    this.quickPick = [];
    this.progressCancelled = false;
    this.inputBox = [];
    this.warning = [];
    this.info = [];
    this.error = [];
    this.executeHandlers.clear();
    this.statusBarItems = [];
    this.webviewPanels = [];
    this.logLines = [];
    this.statusMessages = [];
    this.progress = [];
    this.treeView = undefined;
    this.activeTextEditor = undefined;
    this.treeViews = [];
  },
};

function respond(queue: Responder[], ...args: any[]): any {
  if (!queue.length) return undefined;
  const next = queue.shift();
  return typeof next === 'function' ? next(...args) : next;
}

export class Disposable {
  private readonly _Fn: () => void;
  public constructor(fn: () => void) {
    this._Fn = fn;
  }
  public dispose(): void {
    this._Fn();
  }
}

export class EventEmitter<T> {
  private readonly _Listeners = new Set<(e: T) => void>();
  public readonly event = (listener: (e: T) => void): Disposable => {
    this._Listeners.add(listener);
    return new Disposable(() => this._Listeners.delete(listener));
  };
  public fireCount = 0;
  public fire(e: T): void {
    this.fireCount++;
    for (const l of Array.from(this._Listeners)) l(e);
  }
  public dispose(): void {
    this._Listeners.clear();
  }
}

export class Uri {
  public readonly scheme: string;
  public readonly fsPath: string;
  public readonly path: string;
  private constructor(scheme: string, p: string) {
    this.scheme = scheme;
    this.path = p;
    this.fsPath = p;
  }
  public static file(p: string): Uri {
    return new Uri('file', path.resolve(p));
  }
  public static parse(value: string): Uri {
    const match = /^([a-zA-Z][\w+.-]*):(.*)$/.exec(value);
    const uri = new Uri(match ? match[1] : 'file', match ? match[2] : value);
    (uri as any)._Raw = value;
    return uri;
  }
  public static from(parts: { scheme: string; path: string }): Uri {
    return new Uri(parts.scheme, parts.path);
  }
  public static joinPath(base: Uri, ...parts: string[]): Uri {
    return new Uri(base.scheme, path.join(base.path, ...parts));
  }
  public toString(): string {
    return (this as any)._Raw ?? `${this.scheme}://${this.path}`;
  }
}

export enum TreeItemCollapsibleState { None = 0, Collapsed = 1, Expanded = 2 }
export enum FileType { Unknown = 0, File = 1, Directory = 2 }
export enum FilePermission { Readonly = 1 }

/** The errors a file system provider throws; `code` says which. */
export class FileSystemError extends Error {
  public constructor(public readonly code: string, about?: unknown) {
    super(String(about ?? code));
  }
  public static FileNotFound(about?: unknown): FileSystemError { return new FileSystemError('FileNotFound', about); }
  public static NoPermissions(about?: unknown): FileSystemError { return new FileSystemError('NoPermissions', about); }
  public static Unavailable(about?: unknown): FileSystemError { return new FileSystemError('Unavailable', about); }
}

export enum StatusBarAlignment { Left = 1, Right = 2 }
export enum QuickPickItemKind { Separator = -1, Default = 0 }

/** A status bar item that records what the extension shows. */
export class FakeStatusBarItem {
  public text = '';
  public tooltip: string | MarkdownString | undefined;
  public command: string | undefined;
  public name: string | undefined;
  public backgroundColor: ThemeColor | undefined;
  public visible = false;
  public constructor(public readonly id: string) {}
  public show(): void {
    this.visible = true;
  }
  public hide(): void {
    this.visible = false;
  }
  public dispose(): void {
    this.visible = false;
  }
}

/** In-memory Memento (globalState). */
export class FakeMemento {
  public readonly values = new Map<string, unknown>();
  public get<T>(key: string, defaultValue?: T): T | undefined {
    return this.values.has(key) ? (this.values.get(key) as T) : defaultValue;
  }
  public async update(key: string, value: unknown): Promise<void> {
    if (value === undefined) this.values.delete(key);
    else this.values.set(key, value);
  }
  public keys(): string[] {
    return Array.from(this.values.keys());
  }
}
export enum ViewColumn { Active = -1, Beside = -2, One = 1 }
export enum ConfigurationTarget { Global = 1, Workspace = 2, WorkspaceFolder = 3 }

export class ThemeIcon {
  public constructor(public readonly id: string, public readonly color?: ThemeColor) {}
}

export class ThemeColor {
  public constructor(public readonly id: string) {}
}

export class MarkdownString {
  public value: string;
  public constructor(value?: string, public readonly supportThemeIcons?: boolean) {
    this.value = value ?? '';
  }
  public appendMarkdown(text: string): MarkdownString {
    this.value += text;
    return this;
  }
}

export class DataTransferItem {
  public constructor(public readonly value: any) {}
}

/** What a drag carries. */
export class DataTransfer {
  private readonly _Items = new Map<string, DataTransferItem>();
  public get(mime: string): DataTransferItem | undefined {
    return this._Items.get(mime);
  }
  public set(mime: string, item: DataTransferItem): void {
    this._Items.set(mime, item);
  }
}

export class TreeItem {
  public id?: string;
  public accessibilityInformation?: { label: string };
  public description?: string;
  public tooltip?: string | MarkdownString;
  public iconPath?: ThemeIcon;
  public contextValue?: string;
  public command?: { command: string; title: string; arguments?: unknown[] };
  public constructor(public label: string, public collapsibleState?: TreeItemCollapsibleState) {}
}

export class FileDecoration {
  public propagate?: boolean;
  public constructor(public badge?: string, public tooltip?: string, public color?: ThemeColor) {}
}

function message(level: 'info' | 'warning' | 'error', queue: Responder[], text: string, ...rest: any[]): Promise<any> {
  let options: unknown;
  let items = rest;
  if (rest.length && rest[0] && typeof rest[0] === 'object' && !Array.isArray(rest[0])) {
    options = rest[0];
    items = rest.slice(1);
  }
  fake.messages.push({ level, text, options, items });
  return Promise.resolve(respond(queue, text, options, items));
}

export const ProgressLocation = { SourceControl: 1, Window: 10, Notification: 15 };

export const window = {
  showSaveDialog: async (options?: unknown) => respond(fake.saveDialog, options),
  get activeTextEditor() {
    return fake.activeTextEditor;
  },
  registerWebviewViewProvider: () => new Disposable(() => undefined),
  showInformationMessage: (text: string, ...rest: any[]) => message('info', fake.info, text, ...rest),
  showWarningMessage: (text: string, ...rest: any[]) => message('warning', fake.warning, text, ...rest),
  showErrorMessage: (text: string, ...rest: any[]) => message('error', fake.error, text, ...rest),
  showQuickPick: (items: any, options?: any) => Promise.resolve(items).then((resolved) => respond(fake.quickPick, resolved, options)),
  withProgress: (_options: any, task: (progress: any, token: any) => Promise<unknown>) => task({ report: (value: any) => fake.progress.push(value) }, { isCancellationRequested: fake.progressCancelled }),
  showInputBox: (options?: any) => Promise.resolve(respond(fake.inputBox, options)),
  setStatusBarMessage: (text: string) => {
    fake.statusMessages.push(text);
    return new Disposable(() => undefined);
  },
  showTextDocument: (doc: any) => Promise.resolve({ document: doc }),
  createOutputChannel: () => {
    const log = (level: string) => (line: string) => fake.logLines.push(`${level} ${line}`);
    return { appendLine: log('line'), info: log('info'), warn: log('warn'), error: log('error'), debug: log('debug'), trace: log('trace'), show: () => undefined, dispose: () => undefined };
  },
  createStatusBarItem: (id: string) => {
    const item = new FakeStatusBarItem(id);
    fake.statusBarItems.push(item);
    return item;
  },
  createTreeView: (id: string, options?: any) => {
    fake.treeViews.push(id);
    const expanded = new EventEmitter<{ element: any }>();
    const collapsed = new EventEmitter<{ element: any }>();
    fake.treeView = {
      badge: undefined, description: undefined, message: undefined, selection: [], options, dispose: () => undefined,
      onDidExpandElement: expanded.event, onDidCollapseElement: collapsed.event, expand: (element: any) => expanded.fire({ element }), collapse: (element: any) => collapsed.fire({ element }),
    };
    return fake.treeView;
  },
  registerFileDecorationProvider: () => new Disposable(() => undefined),
  createWebviewPanel: (_type: string, title: string) => {
    const posted: any[] = [];
    const panel = {
      title, visible: true, posted, reveal: () => undefined, onDidDispose: () => new Disposable(() => undefined), dispose: () => undefined,
      webview: { html: '', onDidReceiveMessage: () => new Disposable(() => undefined), postMessage: async (message: any) => posted.push(message) > 0 },
    };
    fake.webviewPanels.push(panel);
    return panel;
  },
  registerWebviewPanelSerializer: () => new Disposable(() => undefined),
};

export const commands = {
  registerCommand: (id: string, fn: (...args: any[]) => any) => {
    fake.registered.set(id, fn);
    return new Disposable(() => fake.registered.delete(id));
  },
  executeCommand: async (command: string, ...args: unknown[]) => {
    fake.executed.push({ command, args });
    const handler = fake.executeHandlers.get(command);
    return handler ? handler(...args) : undefined;
  },
  getCommands: async () => fake.availableCommands.slice(),
};

export const env = {
  clipboard: {
    writeText: async (text: string) => {
      fake.clipboard = text;
    },
    readText: async () => fake.clipboard,
  },
  openExternal: async (uri: Uri) => {
    fake.openedExternal.push(uri.toString());
    return fake.openExternalResult;
  },
};

interface TextProvider {
  provideTextDocumentContent: (uri: Uri) => string;
}
const providers = new Map<string, TextProvider>();

export const workspace = {
  asRelativePath: (uri: Uri) => uri.fsPath.replace(/^\/repo\//, ''),
  get workspaceFolders() {
    return fake.workspaceFolders;
  },
  getConfiguration: (section?: string) => ({
    get: <T>(key: string, defaultValue?: T): T => {
      const full = section ? `${section}.${key}` : key;
      return (fake.config.has(full) ? fake.config.get(full) : defaultValue) as T;
    },
    update: async (key: string, value: unknown) => {
      const full = section ? `${section}.${key}` : key;
      fake.config.set(full, value);
      fake.configUpdates.push({ key: full, value });
    },
  }),
  openTextDocument: async (options: { language?: string; content?: string } | Uri) => {
    if (options instanceof Uri) {
      const served = { language: 'plaintext', languageId: 'plaintext', content: providers.get(options.scheme)?.provideTextDocumentContent(options), uri: options };
      fake.documents.push(served);
      return served;
    }
    const doc = { language: options.language, content: options.content, uri: Uri.parse(`untitled:Untitled-${fake.documents.length + 1}`) };
    fake.documents.push(doc);
    return doc;
  },
  fs: {
    createDirectory: async () => undefined,
    writeFile: async (uri: Uri, data: Uint8Array) => {
      fake.writtenFiles.set(uri.fsPath, Buffer.from(data).toString('utf8'));
    },
  },
  onDidChangeWorkspaceFolders: () => new Disposable(() => undefined),
  onDidChangeConfiguration: () => new Disposable(() => undefined),
  registerTextDocumentContentProvider: (scheme: string, provider: TextProvider) => {
    providers.set(scheme, provider);
    return new Disposable(() => undefined);
  },
  onDidCloseTextDocument: () => new Disposable(() => undefined),
  registerFileSystemProvider: () => new Disposable(() => undefined),
  textDocuments: [] as unknown[],
};

export class Position {
  public constructor(public line: number, public character: number) {}
}

export class Range {
  public readonly start: Position;
  public readonly end: Position;
  public constructor(startLine: number, startCharacter: number, endLine: number, endCharacter: number) {
    this.start = new Position(startLine, startCharacter);
    this.end = new Position(endLine, endCharacter);
  }
}

export enum DiagnosticSeverity { Error = 0, Warning = 1, Information = 2, Hint = 3 }

export class Diagnostic {
  public source?: string;
  public code?: unknown;
  public constructor(public range: Range, public message: string, public severity: DiagnosticSeverity) {}
}

export const CodeActionKind = { QuickFix: 'quickfix' };

export class CodeAction {
  public command?: any;
  public diagnostics?: Diagnostic[];
  public constructor(public title: string, public kind?: unknown) {}
}

/** The problems shown, by file. */
export const problems = new Map<string, Diagnostic[]>();

export const languages = {
  setTextDocumentLanguage: async (document: { language?: string; languageId?: string }, language: string) => Object.assign(document, { language, languageId: language }),
  createDiagnosticCollection: () => ({
    set: (uri: Uri, items: Diagnostic[]) => { problems.set(uri.fsPath, items); },
    clear: () => problems.clear(),
    dispose: () => problems.clear(),
  }),
  registerCodeActionsProvider: () => new Disposable(() => undefined),
};

/** In-memory SecretStorage. */
export class FakeSecretStorage {
  public readonly values = new Map<string, string>();
  private readonly _Emitter = new EventEmitter<{ key: string }>();
  public readonly onDidChange = this._Emitter.event;
  public async get(key: string): Promise<string | undefined> {
    return this.values.get(key);
  }
  public async store(key: string, value: string): Promise<void> {
    this.values.set(key, value);
  }
  public async delete(key: string): Promise<void> {
    this.values.delete(key);
  }
  public async keys(): Promise<string[]> {
    return Array.from(this.values.keys());
  }
}
