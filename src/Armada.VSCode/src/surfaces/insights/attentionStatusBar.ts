import * as vscode from 'vscode';
import type { InsightsReport } from 'armada-ai-client/types/models';
import { APPROVAL_KINDS } from '@dashboard/lib/inboxKinds';
import { attentionAnswer, waitingAnswer } from '@dashboard/lib/insightAnswers';
import type { InboxItem } from 'armada-ai-client/types/models';
import { t, tf, TemplateParams } from '../../i18n';
import type { OpsStore } from '../ops/opsStore';

/** The Needs You view (package.json contributes.views.armada). */
const NEEDS_YOU_FOCUS = 'armadaNeedsYou.focus';

/** How old the numbers of the week may get while the list changes. */
export const ATTENTION_MAX_AGE_MS = 60_000;

const RANGE = '7d';

const words = (text: string, params?: TemplateParams): string => (params ? tf(text, params) : t(text));

/** True for an item that waits for a person's answer (an approval), not a problem or a notice. */
export function waitsForAnswer(item: Pick<InboxItem, 'tier' | 'kind'>): boolean {
  return item.tier ? item.tier === 'Decision' : APPROVAL_KINDS.has(item.kind);
}

/**
 * How many items need you, as many as the Needs You view lists. Pointing at it tells how many wait for an answer, which has
 * waited the longest, and how often people had to act this week against the week before. Hidden while nothing waits.
 */
export class AttentionStatusBar implements vscode.Disposable {
  private readonly _Item: vscode.StatusBarItem;
  private readonly _Store: OpsStore;
  private readonly _Read: () => Promise<InsightsReport>;
  private readonly _Subscription: { dispose(): void };
  private _Report: InsightsReport | undefined;
  private _Key = '';
  private _ReadAt = 0;

  /**
   * @throws Error when store or read is missing.
   */
  public constructor(store: OpsStore, read: () => Promise<InsightsReport>) {
    if (!store) throw new Error('store is required');
    if (!read) throw new Error('read is required');
    this._Store = store;
    this._Read = read;
    this._Item = vscode.window.createStatusBarItem('armada.attention', vscode.StatusBarAlignment.Left, 48.5);
    this._Item.command = { command: NEEDS_YOU_FOCUS, title: t('Open Needs You') };
    this._Subscription = store.onDidChange((domain) => { if (domain === 'inbox') void this.refresh(); });
    this.update();
  }

  public dispose(): void {
    this._Subscription.dispose();
    this._Item.dispose();
  }

  /** Shows the count at once, then reads the week's numbers when they are old or the list is another one. */
  public async refresh(): Promise<void> {
    const items = this._Store.state('inbox') === 'ready' ? this._Store.inbox : [];
    const key = items.map((item) => item.id ?? item.entityId).join('|');
    if (key !== this._Key) this._Report = undefined;
    this.update();
    if (!items.length || (key === this._Key && Date.now() - this._ReadAt < ATTENTION_MAX_AGE_MS)) return;
    this._Key = key;
    this._ReadAt = Date.now();
    // A help only: without it the count and the list still show.
    const report = await this._Read().catch(() => undefined);
    if (key !== this._Key) return;
    this._Report = report;
    this.update();
  }

  private update(): void {
    this._Item.name = t('Armada Needs You');
    const items = this._Store.state('inbox') === 'ready' ? this._Store.inbox : [];
    if (!items.length) {
      this._Item.hide();
      return;
    }
    const answers = items.filter(waitsForAnswer).length;
    const others = items.length - answers;
    const lines = [
      answers ? tf('{count, plural, one {# request waits for your answer} other {# requests wait for your answer}}', { count: answers }) : '',
      others ? tf('{count, plural, one {# other item needs you} other {# other items need you}}', { count: others }) : '',
      this._Report ? waitingAnswer(words, this._Report, items).answer : '',
      this._Report ? `${t('Last 7 days')}: ${attentionAnswer(words, this._Report, RANGE).answer}` : '',
      t('Click to open Needs You.'),
    ].filter(Boolean);
    this._Item.text = `$(bell-dot) ${items.length}`;
    this._Item.tooltip = `Armada: ${lines.join('\n')}`;
    this._Item.accessibilityInformation = { label: lines.join('. ') };
    this._Item.show();
  }
}
