import * as vscode from 'vscode';
import { FREEZES_PATH } from '@dashboard/lib/freezes';
import { t, tf } from '../../i18n';
import { ACTIVE_MISSION_STATUSES, OpsStore } from './opsStore';

/**
 * Status bar summary of live work: active missions (a spinner while they load), which opens Missions, and beside it a
 * warning while work is frozen, which opens the freezes. What waits for a person is AttentionStatusBar's.
 */
export class OpsStatusBar implements vscode.Disposable {
  private readonly _Item: vscode.StatusBarItem;
  private readonly _Frozen: vscode.StatusBarItem;
  private readonly _Store: OpsStore;
  private readonly _Subscription: { dispose(): void };

  /**
   * @throws Error when store is missing.
   */
  public constructor(store: OpsStore) {
    if (!store) throw new Error('store is required');
    this._Store = store;
    this._Item = vscode.window.createStatusBarItem('armada.ops', vscode.StatusBarAlignment.Left, 49);
    this._Item.command = { command: 'armada.page.open', title: t('Open Missions'), arguments: ['/missions'] };
    this._Frozen = vscode.window.createStatusBarItem('armada.frozen', vscode.StatusBarAlignment.Left, 48);
    this._Frozen.command = { command: 'armada.page.open', title: t('See freezes'), arguments: [FREEZES_PATH] };
    this._Frozen.backgroundColor = new vscode.ThemeColor('statusBarItem.warningBackground');
    this._Subscription = store.onDidChange(() => this.update());
    this.update();
  }

  public dispose(): void {
    this._Subscription.dispose();
    this._Item.dispose();
    this._Frozen.dispose();
  }

  private update(): void {
    this._Item.name = t('Armada Work');
    this._Frozen.name = t('Armada Freezes');
    this.updateFrozen();
    const state = this._Store.state('missions');
    if (state === 'loading') {
      this._Item.text = '$(loading~spin) Armada';
      this._Item.tooltip = t('Armada: loading missions...');
      this._Item.show();
      return;
    }
    if (state !== 'ready') {
      this._Item.hide();
      return;
    }
    const active = this._Store.missionsIn(ACTIVE_MISSION_STATUSES).length;
    this._Item.text = `$(pulse) ${active}`;
    this._Item.tooltip = `Armada: ${tf('{count, plural, one {# active mission} other {# active missions}}', { count: active })}\n${t('Click to open Missions.')}`;
    this._Item.show();
  }

  private updateFrozen(): void {
    const count = this._Store.state('freezes') === 'ready' ? this._Store.activeFreezes : 0;
    if (!count) {
      this._Frozen.hide();
      return;
    }
    this._Frozen.text = count === 1 ? `$(debug-pause) ${t('Frozen')}` : `$(debug-pause) ${tf('{{count}} freezes', { count })}`;
    const reason = this._Store.newestFreeze?.reason;
    this._Frozen.tooltip = [count === 1 ? t('Work is frozen.') : tf('{{count}} freezes hold work back.', { count }), reason ? tf('Reason: {{text}}', { text: reason }) : '', t('See what waits, who froze it and why.')].filter(Boolean).join('\n');
    this._Frozen.show();
  }
}
