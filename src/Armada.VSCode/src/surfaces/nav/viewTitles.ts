/*
 * The titles of Armada's views in armada.language. VS Code writes a view's contributed name (package.nls) in its own
 * display language, so with armada.language set to another one the section headers stayed in that language while
 * everything under them changed. Each view is titled again when the words in use change. No `vscode` import.
 */

import { activeLocale, keys, t } from '../../i18n';

/** The English name of each view (package.nls.json), by view id. */
export const VIEW_TITLE_TEXT = keys({
  armadaNeedsYou: 'Needs You',
  armadaAsk: 'Executives',
  armadaConversations: 'Conversations',
  armadaReports: 'Briefs and Reports',
  armadaStandingOrders: 'Standing Orders',
  armadaReleases: 'Releases',
  armadaOrganization: 'Organization',
  armadaMissions: 'Missions',
  armadaNav: 'Manage',
  armadaFailuresExplorer: 'Armada Failures',
});

/** A view whose title can be set: a tree view or a webview view. */
export interface TitledView {
  title?: string;
}

const _Views = new Map<string, TitledView>();

/**
 * The title of a view in the words in use. Undefined, so that VS Code shows the contributed name in its own
 * language, when a language other than English is in use and its catalog lacks the name.
 */
export function viewTitle(viewId: string): string | undefined {
  const english = (VIEW_TITLE_TEXT as Record<string, string>)[viewId];
  if (!english) return undefined;
  if (activeLocale() === 'en') return english;
  const translated = t(english);
  return translated !== english ? translated : undefined;
}

/**
 * Keeps a view's title in armada.language: titled now when words other than VS Code's own are in use, and again by
 * relabelViews. Returns the view.
 */
export function titleView<T extends TitledView>(viewId: string, view: T): T {
  _Views.set(viewId, view);
  view.title = viewTitle(viewId);
  return view;
}

/** Titles every view again (the catalog or armada.language changed). */
export function relabelViews(): void {
  for (const [viewId, view] of _Views) view.title = viewTitle(viewId);
}
