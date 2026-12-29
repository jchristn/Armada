/*
 * A small Admiral for the Conversations view: folders and conversations in memory, with the routes the view calls. `refuse`
 * makes the next change fail.
 */
import * as vscode from 'vscode';
import type { Conversation, ConversationFolder } from 'armada-ai-client/types/models';
import { ConversationsNode } from '../../src/surfaces/ask/conversationNodes';
import { ConversationsChat, ConversationsTreeProvider, registerConversations } from '../../src/surfaces/ask/conversationsTree';
import { MockFetch, MockResponse, page, pascalize, RecordedRequest, useMock } from './fetch';
import { fake, TreeItem } from '../fakes/vscode';

export type Folder = Partial<ConversationFolder> & { id: string };
export type Thread = Partial<Conversation> & { id: string };

const nothing = { dispose: (): void => undefined };
const FOLDERS = '/api/v1/conversation-folders';

/** Waits until a condition holds. */
export async function until(condition: () => boolean, what: string): Promise<void> {
  for (let i = 0; i < 200; i++) {
    if (condition()) return;
    await new Promise((resolve) => setTimeout(resolve, 5));
  }
  throw new Error(`timed out: ${what}`);
}

export class FolderServer {
  public folders: ConversationFolder[] = [];
  public threads: Conversation[] = [];
  public hasFolders = true;
  public refuse = 0;
  /** What each delete of a folder answers, in turn. */
  public deletes: MockResponse[] = [];
  public readonly mock = useMock(new MockFetch().otherwise((req) => this.answer(req)));
  public readonly chat = { conversationId: null as string | null, opened: [] as string[], deleted: [] as string[] };
  public event: (thread: Conversation | null, id: string) => void = () => undefined;
  private _Parts: vscode.Disposable[] = [];

  public constructor(folders: Folder[], threads: Thread[]) {
    this.folders = folders.map((f, i) => ({ employeeId: 'emp_a', parentFolderId: null, name: f.id, position: i, collapsed: false, depth: 1, conversationCount: 0, totalFolders: 0, totalConversations: 0, totalUnread: 0, totalArchived: 0, totalPinned: 0, ...f }));
    this.threads = threads.map((c, i) => ({ employeeId: 'emp_a', title: c.id, captainId: null, pinned: false, archived: false, folderPosition: i, unreadCount: 0, ...c }));
  }

  /** Registers the view and reads its first rows. */
  public async open(): Promise<this> {
    const chat = {
      get conversationId() { return state.conversationId; },
      onDidChangeThread: () => nothing,
      openConversation: async (id: string) => { state.opened.push(id); },
      threadsDeleted: async (ids: string[]) => { state.deleted.push(...ids); },
      threadUpdated: () => undefined,
    } as unknown as ConversationsChat;
    const state = this.chat;
    this._Parts = registerConversations(chat, () => true, () => nothing, (listener) => { this.event = listener; return nothing; }, () => nothing);
    await fake.registered.get('armada.conversations.refresh')?.();
    return this;
  }

  public close(): void {
    for (const part of this._Parts) part.dispose();
  }

  public get tree(): ConversationsTreeProvider {
    return fake.treeView.options.treeDataProvider;
  }

  /** The rows as text, two spaces a level, opening every folder that is not collapsed. */
  public async rows(parent?: ConversationsNode, indent = ''): Promise<string[]> {
    const lines: string[] = [];
    for (const node of await this.tree.getChildren(parent)) {
      const item = this.tree.getTreeItem(node) as unknown as TreeItem;
      lines.push(`${indent}${item.label}`);
      if (item.collapsibleState === 2) lines.push(...(await this.rows(node, `${indent}  `)));
    }
    return lines;
  }

  /** The row with a folder's, conversation's or executive's id. */
  public async node(id: string, parent?: ConversationsNode): Promise<ConversationsNode> {
    const found = await this.find(id, parent);
    if (!found) throw new Error(`no row ${id}`);
    return found;
  }

  public async drop(ids: string[], target: string | undefined): Promise<void> {
    const controller = fake.treeView.options.dragAndDropController;
    const transfer = new (vscode as unknown as { DataTransfer: new () => vscode.DataTransfer }).DataTransfer();
    controller.handleDrag(await Promise.all(ids.map((id) => this.node(id))), transfer);
    await controller.handleDrop(target ? await this.node(target) : undefined, transfer);
  }

  public async run(command: string, id?: string, selected?: string[]): Promise<void> {
    await fake.registered.get(`armada.conversations.${command}`)?.(id ? await this.node(id) : undefined, selected ? await Promise.all(selected.map((x) => this.node(x))) : undefined);
  }

  /** The changes sent, as "METHOD path-end body". */
  public changes(): string[] {
    return this.mock.requests.filter((r) => r.method !== 'GET' && !r.path.endsWith('/enumerate')).map((r) => `${r.method} ${r.path.split('/').pop()}${r.body ? ` ${JSON.stringify(r.body)}` : ''}`);
  }

  private async find(id: string, parent?: ConversationsNode): Promise<ConversationsNode | null> {
    for (const node of await this.tree.getChildren(parent)) {
      if ((node.kind === 'folder' && node.folder.id === id) || (node.kind === 'conversation' && node.conversation.id === id) || (node.kind === 'executive' && node.id === id) || (node.kind === id)) return node;
      const below = node.kind === 'folder' || node.kind === 'executive' ? await this.find(id, node) : null;
      if (below) return below;
    }
    return null;
  }

  private answer(req: RecordedRequest): MockResponse | undefined {
    const { path, body } = req;
    if (path.startsWith(FOLDERS) && !this.hasFolders) return { status: 404, json: { Error: 'NotFound' } };
    if (path === `${FOLDERS}/enumerate`) return { json: page(this.folders) };
    if (path === '/api/v1/conversations/enumerate') return { json: this.list(body) };
    if (path.startsWith('/api/v1/executives/') || path.startsWith('/api/v1/employees/')) return { json: { Id: path.split('/').pop(), Name: `Name of ${path.split('/').pop()}` } };
    if (req.method !== 'GET' && this.refuse > 0) {
      this.refuse--;
      return { status: 409, json: { Error: 'Conflict', Message: 'the folder is full' } };
    }
    const id = decodeURIComponent(path.split('/').pop() ?? '');
    const folder = this.folders.find((f) => f.id === id);
    if (path === '/api/v1/conversations/move') return this.move(body);
    if (req.method === 'DELETE' && folder) return this.deletes.shift() ?? this.gone(folder);
    if (req.method === 'POST' && path === FOLDERS) {
      const created = { ...this.folders[0], id: 'cfl_new', name: body.Name, employeeId: body.EmployeeId, parentFolderId: body.ParentFolderId ?? null, position: -1, collapsed: false, totalConversations: 0 } as ConversationFolder;
      this.folders.push(created);
      return { json: pascalize(created) };
    }
    if (req.method === 'POST' && path === '/api/v1/conversations') return { json: { Id: 'ath_new', Title: '', FolderId: body.FolderId } };
    if (req.method === 'PUT' && folder) {
      if (body.Collapsed !== undefined) folder.collapsed = body.Collapsed;
      if (body.Name) folder.name = body.Name;
      if (body.ParentFolderId !== undefined) folder.parentFolderId = body.ParentFolderId || null;
    }
    if (folder) return { json: pascalize(folder) };
    const thread = this.threads.find((c) => c.id === id);
    return thread ? { json: pascalize(req.method === 'GET' ? { conversation: thread } : thread) } : undefined;
  }

  private list(body: { FolderId?: string; Unfiled?: boolean; Search?: string; MaxResults: number }): Record<string, unknown> {
    const all = this.threads.filter((c) => (body.FolderId ? c.folderId === body.FolderId : !body.Unfiled || !c.folderId) && (!body.Search || c.title.includes(body.Search)));
    return page(all.slice(0, body.MaxResults), all.length, all.length > body.MaxResults ? { ContinuationToken: 'next' } : {});
  }

  private move(body: { ConversationIds: string[]; FolderId: string | null }): MockResponse {
    for (const c of this.threads) if (body.ConversationIds.includes(c.id)) c.folderId = body.FolderId;
    return { json: { FolderId: body.FolderId, Moved: body.ConversationIds.length } };
  }

  private gone(folder: ConversationFolder): MockResponse {
    this.folders = this.folders.filter((f) => f !== folder);
    this.threads = this.threads.filter((c) => c.folderId !== folder.id);
    return { json: { Complete: true, DeletedFolders: 1, DeletedConversations: 0, RemainingConversations: 0, Skipped: [] } };
  }
}
