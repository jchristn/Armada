import * as vscode from 'vscode';
import { LiveMode } from '../transport/eventBus';
import { ConnectionManager, ConnectionState } from './connectionManager';
import { t, tf } from '../i18n';

/** Command the status bar item runs: a quick pick of connection actions. */
export const CONNECTION_ACTIONS_COMMAND = 'armada.showConnectionActions';

/** The host and port of an address ("127.0.0.1:17890"), or null when it cannot be read. */
function hostPort(baseUrl: string | undefined): string | null {
  try { return baseUrl ? new URL(baseUrl).host || null : null; } catch { return null; }
}

/** Text, icon and tooltip of the status bar item for a state. Pure, for tests. */
export function describeStatus(state: ConnectionState, live: LiveMode): { text: string; tooltip: string; warning: boolean } {
  const target = state.target;
  // A local Admiral by its address, so that two on one machine can be told apart; the tooltip says it is local.
  const where = target ? (target.kind === 'local' ? hostPort(target.baseUrl) ?? t('local') : target.label) : '';
  switch (state.phase) {
    case 'connected': {
      const lines = [
        `Armada: ${tf(target?.kind === 'local' ? 'Connected to {{baseUrl}} (local Admiral)' : 'Connected to {{baseUrl}} (remote Admiral)', { baseUrl: target?.baseUrl ?? '' })}`,
        target?.source ? tf('Found in {{source}}', { source: target.source }) : '',
        state.credentialOrigin ? tf('Credential: {{origin}}', { origin: state.credentialOrigin }) : '',
        state.serverVersion ? tf('Armada {{version}}, contract {{contract}}', { version: state.serverVersion, contract: state.contractVersion ?? t('unknown') }) : '',
        state.identity?.email ? [tf('Signed in as {{email}}', { email: `${state.identity.email}${state.identity.tenantName ? ` (${state.identity.tenantName})` : ''}` }), state.identity.globalAdmin ? t('global admin') : state.identity.tenantAdmin ? t('tenant admin') : ''].filter(Boolean).join(', ') : '',
        tf('Live updates: {{mode}}', { mode: live === 'websocket' ? 'WebSocket' : t(live) }),
        t('Click for connection actions.'),
      ];
      return { text: `$(plug) Armada: ${where}`, tooltip: lines.filter(Boolean).join('\n'), warning: false };
    }
    case 'connecting':
      return { text: `$(sync~spin) Armada: ${where || t('connecting')}`, tooltip: `Armada: ${target?.baseUrl ? tf('Connecting to {{baseUrl}}...', { baseUrl: target.baseUrl }) : t('Connecting to the Admiral...')}`, warning: false };
    case 'failed':
      return {
        text: `$(warning) Armada: ${state.failure?.summary ?? t('not connected')}`,
        tooltip: `Armada: ${state.failure?.message ?? t('not connected')}\n${t('Click for connection actions.')}`,
        warning: true,
      };
    default:
      return { text: '$(debug-disconnect) Armada', tooltip: `Armada: ${t('Not connected. Click for connection actions.')}`, warning: false };
  }
}

/** The status bar item that shows the connection state and target. */
export class ConnectionStatusBar implements vscode.Disposable {
  private readonly _Item: vscode.StatusBarItem;
  private readonly _Connection: ConnectionManager;
  private readonly _Subscriptions: vscode.Disposable[] = [];
  private _Live: LiveMode = 'stopped';

  /**
   * @throws Error when connection is missing.
   */
  public constructor(connection: ConnectionManager) {
    if (!connection) throw new Error('connection is required');
    this._Connection = connection;
    this._Item = vscode.window.createStatusBarItem('armada.connection', vscode.StatusBarAlignment.Left, 50);
        this._Item.command = CONNECTION_ACTIONS_COMMAND;
    this._Subscriptions.push(connection.onDidChange(() => this.update()));
    this.update();
    this._Item.show();
  }

  /** Called when the live mode changes. */
  public setLiveMode(mode: LiveMode): void {
    this._Live = mode;
    this.update();
  }

  /** Writes the state again in the display language (the catalog or armada.language changed). */
  public refresh(): void {
    this.update();
  }

  public dispose(): void {
    for (const s of this._Subscriptions) s.dispose();
    this._Item.dispose();
  }

  private update(): void {
    this._Item.name = t('Armada Connection');
    const view = describeStatus(this._Connection.state, this._Live);
    this._Item.text = view.text;
    this._Item.tooltip = view.tooltip;
    this._Item.backgroundColor = view.warning ? new vscode.ThemeColor('statusBarItem.warningBackground') : undefined;
  }
}

/** One entry of the connection actions quick pick. */
export interface ConnectionAction {
  label: string;
  description?: string;
  command: string;
}

/** The actions offered for a state, in order. Pure, for tests. */
export function connectionActions(state: ConnectionState): ConnectionAction[] {
  const actions: ConnectionAction[] = [];
  if (state.phase === 'connected') {
    actions.push({ label: `$(link-external) ${t('Open Dashboard')}`, description: state.target?.baseUrl, command: 'armada.openDashboard' });
    actions.push({ label: `$(plug) ${t('Connect to Another Admiral...')}`, command: 'armada.connect' });
    actions.push({ label: `$(refresh) ${t('Reconnect')}`, command: 'armada.reconnect' });
  } else {
    actions.push({ label: `$(plug) ${t('Connect...')}`, description: t('pick an Admiral found on this machine, or enter a URL'), command: 'armada.connect' });
    if (state.phase === 'failed' && state.target) actions.push({ label: `$(refresh) ${t('Retry')}`, description: state.target.baseUrl, command: 'armada.reconnect' });
  }
  if (state.phase === 'connected' || state.phase === 'failed') actions.push({ label: `$(debug-disconnect) ${t('Disconnect')}`, command: 'armada.disconnect' });
  actions.push({ label: `$(output) ${t('Show Output')}`, command: 'armada.showOutput' });
  actions.push({ label: `$(gear) ${t('Open Settings')}`, command: 'armada.openSettings' });
  return actions;
}

/** Shows the connection actions and runs the one picked. */
export async function showConnectionActions(connection: ConnectionManager): Promise<string | undefined> {
  const state = connection.state;
  const title = state.phase === 'connected'
    ? `Armada: ${tf('Connected to {{baseUrl}}', { baseUrl: state.target?.baseUrl ?? '' })}`
    : state.phase === 'failed' ? `Armada: ${state.failure?.message ?? t('not connected')}` : `Armada: ${t('Not connected')}`;
  const picked = await vscode.window.showQuickPick(connectionActions(state), { title, placeHolder: t('Connection actions') });
  if (!picked) return undefined;
  await vscode.commands.executeCommand(picked.command);
  return picked.command;
}
