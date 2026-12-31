import * as vscode from 'vscode';
import { diffBlackBoxEntries, enumerateBlackBoxResilienceGaps, getBlackBoxTimeline, listMissionBlackBoxEntries, previewMissionOverlap } from 'armada-ai-client';
import { pageAt, pageCount } from 'armada-ai-client/paging';
import type { BlackBoxAttemptDiff, BlackBoxEntrySummary, BlackBoxResilienceGap, BlackBoxTimelinePage, MissionOverlapPreview } from 'armada-ai-client/types/blackbox';
import type { EnumerationResult, Vessel } from 'armada-ai-client/types/models';
import { describeError, needsConnection } from '../../transport/errors';
import { listAllVessels } from '../../transport/hostClient';
import { entryLabel, formatAge } from '../../util/format';
import { BlackBoxStore } from './blackBoxStore';
import { CommandConnection } from './blackBoxCommands';
import { renderDiffMarkdown, renderGapsMarkdown, renderOverlapMarkdown, renderTimelineMarkdown } from './insightMarkdown';
import { keys, t, tf } from '../../i18n';
import { showReadOnlyText } from '../readOnlyText';

/** Timeline events per page. */
export const TIMELINE_PAGE_SIZE = 100;

/** Resilience gaps per page (the server caps it at 50). */
export const GAPS_PAGE_SIZE = 25;

/** Navigation buttons offered after a timeline page. */
export const TIMELINE_NEXT = keys({ next: 'Next Page' }).next;
export const TIMELINE_PREVIOUS = keys({ previous: 'Previous Page' }).previous;

const enterOtherLabel = (): string => `$(edit) ${t('Enter another entry id (bbx_...)...')}`;

/** A vessel to preview against: a full vessel, or only the id the caller passed. */
export type VesselRef = Pick<Vessel, 'id'> & Partial<Pick<Vessel, 'name' | 'repoUrl'>>;

/** Outcome of "Preview Mission Overlap", for callers and tests. */
export type OverlapOutcome = 'shown' | 'clean' | 'noVessel' | 'cancelled' | 'failed';

/** Dependencies of the insight commands. */
export interface InsightCommandDeps {
  /**
   * The active connection.
   * @throws NotConnectedError when there is none.
   */
  requireConnection(): CommandConnection;
  store: BlackBoxStore;
  /** Resolves a command argument (tree node, entry, id) to an entry, prompting when needed (BlackBoxCommands.pickEntry). */
  pickEntry(arg: unknown, title: string): Promise<BlackBoxEntrySummary | undefined>;
}

/** Black box forensics and prevention commands (timeline, attempt diff, overlap preview). Never throw. */
export class InsightCommands {
  private readonly _Deps: InsightCommandDeps;

  /**
   * @throws Error when deps is missing.
   */
  public constructor(deps: InsightCommandDeps) {
    if (!deps) throw new Error('deps is required');
    this._Deps = deps;
  }

  /** Armada: Show Black Box Timeline. Opens one Markdown page per timeline page; offers next and previous pages. */
  public async showTimeline(arg?: unknown): Promise<BlackBoxTimelinePage[]> {
    const shown: BlackBoxTimelinePage[] = [];
    await this.guard(async () => {
      const entry = await this._Deps.pickEntry(arg, t('Show Black Box Timeline'));
      if (!entry) return;
      this._Deps.requireConnection();
      let pageNumber = 1;
      for (let guard = 0; guard < 1000; guard++) {
        const page = await getBlackBoxTimeline(entry.id, { order: 'CreatedAscending', ...pageAt(pageNumber, TIMELINE_PAGE_SIZE) });
        const pages = pageCount(page.totalRecords, TIMELINE_PAGE_SIZE);
        shown.push(page);
        await this.openMarkdown(renderTimelineMarkdown(entry, page, pageNumber, pages));
        const buttons: string[] = [];
        if (pageNumber > 1) buttons.push(t(TIMELINE_PREVIOUS));
        if (pageNumber < pages) buttons.push(t(TIMELINE_NEXT));
        if (!buttons.length) return;
        const choice = await vscode.window.showInformationMessage(`Armada: ${tf('Timeline page {{pageNumber}} of {{pages}} for {{entry}}.', { pageNumber, pages, entry: entryLabel(entry) })}`, ...buttons);
        if (choice === t(TIMELINE_NEXT)) pageNumber += 1;
        else if (choice === t(TIMELINE_PREVIOUS)) pageNumber -= 1;
        else return;
      }
    }, undefined);
    return shown;
  }

  /** Armada: Show Resilience Gaps. Opens one Markdown page per page of gaps (filtered to the open repository's vessel when
   * exactly one matches); offers next and previous pages. */
  public async showResilienceGaps(): Promise<Array<EnumerationResult<BlackBoxResilienceGap>>> {
    const shown: Array<EnumerationResult<BlackBoxResilienceGap>> = [];
    await this.guard(async () => {
      this._Deps.requireConnection();
      const vessels = Array.from(new Map(this._Deps.store.matches.map((m) => [m.vessel.id, m.vessel])).values());
      const vesselId = vessels.length === 1 ? vessels[0].id : undefined;
      let pageNumber = 1;
      for (let guard = 0; guard < 1000; guard++) {
        const page = await enumerateBlackBoxResilienceGaps({ vesselId, ...pageAt(pageNumber, GAPS_PAGE_SIZE) });
        const pages = pageCount(page.totalRecords, GAPS_PAGE_SIZE);
        shown.push(page);
        await this.openMarkdown(renderGapsMarkdown(page, pageNumber, pages));
        const buttons: string[] = [];
        if (pageNumber > 1) buttons.push(t(TIMELINE_PREVIOUS));
        if (pageNumber < pages) buttons.push(t(TIMELINE_NEXT));
        if (!buttons.length) return;
        const choice = await vscode.window.showInformationMessage(`Armada: ${tf('Resilience gaps page {{pageNumber}} of {{pages}}.', { pageNumber, pages })}`, ...buttons);
        if (choice === t(TIMELINE_NEXT)) pageNumber += 1;
        else if (choice === t(TIMELINE_PREVIOUS)) pageNumber -= 1;
        else return;
      }
    }, undefined);
    return shown;
  }

  /** Armada: Compare Black Box Attempts. Picks an entry and another attempt (or any entry id) and opens the diff. */
  public async compareAttempts(arg?: unknown, otherId?: string): Promise<BlackBoxAttemptDiff | undefined> {
    return this.guard(async () => {
      const entry = await this._Deps.pickEntry(arg, t('Compare Black Box Attempts'));
      if (!entry) return undefined;
      this._Deps.requireConnection();
      let other = otherId?.trim() || undefined;
      let otherLabel = other ?? '';
      if (!other) {
        let attempts: BlackBoxEntrySummary[] = [];
        if (entry.missionId) {
          try {
            attempts = (await listMissionBlackBoxEntries(entry.missionId)).objects.filter((e) => e.id !== entry.id);
          } catch {
            attempts = [];
          }
        }
        type Item = vscode.QuickPickItem & { entry?: BlackBoxEntrySummary };
        const items: Item[] = [
          ...attempts.map((e) => ({
            label: tf('Attempt {{number}}', { number: e.attempt ?? '?' }),
            description: [e.failureKind, e.step, formatAge(e.createdUtc)].filter(Boolean).join(', '),
            detail: e.id,
            entry: e,
          })),
          { label: enterOtherLabel(), alwaysShow: true },
        ];
        const picked = attempts.length
          ? await vscode.window.showQuickPick(items, { title: tf('Compare {{entry}} with', { entry: entryLabel(entry) }), placeHolder: t('Pick another attempt of this mission, or enter an entry id') })
          : { label: enterOtherLabel() } as Item;
        if (!picked) return undefined;
        if (picked.entry) {
          other = picked.entry.id;
          otherLabel = `${picked.entry.id}`;
        } else {
          const typed = await vscode.window.showInputBox({
            title: tf('Compare {{entry}} with', { entry: entryLabel(entry) }),
            prompt: attempts.length ? t('Black box entry id (bbx_...)') : t('This mission has no other attempts. Enter any black box entry id (bbx_...) to compare with.'),
            ignoreFocusOut: true,
            validateInput: (v) => (!v.trim() ? t('Enter an entry id') : v.trim() === entry.id ? t('Pick a different entry') : undefined),
          });
          if (!typed || !typed.trim()) return undefined;
          other = typed.trim();
          otherLabel = other;
        }
      }
      const diff = await diffBlackBoxEntries(entry.id, other);
      await this.openMarkdown(renderDiffMarkdown(diff, entry.id, otherLabel));
      return diff;
    }, undefined);
  }

  /**
   * Armada: Preview Mission Overlap. Resolves the open repository's vessel (as the Failures view does, by remote URL),
   * asks for a title and brief, and shows the overlap and brief lint warnings. Nothing is dispatched.
   */
  public async previewOverlap(arg?: unknown): Promise<OverlapOutcome> {
    return this.guard<OverlapOutcome>(async () => {
      this._Deps.requireConnection();
      const vessel = await this.pickVessel(typeof arg === 'string' ? arg : undefined);
      if (vessel === null) return 'noVessel';
      if (!vessel) return 'cancelled';
      const title = await vscode.window.showInputBox({ title: tf('Preview Mission Overlap: {{name}}', { name: vessel.name ?? vessel.id }), prompt: t('Mission title (optional)'), ignoreFocusOut: true });
      if (title === undefined) return 'cancelled';
      const brief = await vscode.window.showInputBox({
        title: tf('Preview Mission Overlap: {{name}}', { name: vessel.name ?? vessel.id }),
        prompt: t('Mission brief: what the mission should do (name the files or directories it will touch)'),
        ignoreFocusOut: true,
        validateInput: (v) => (!v.trim() && !title.trim() ? t('Enter a brief') : undefined),
      });
      if (brief === undefined) return 'cancelled';
      if (!brief.trim() && !title.trim()) return 'cancelled';
      const preview: MissionOverlapPreview = await previewMissionOverlap(vessel.id, { title: title.trim() || null, description: brief.trim() || null });
      await this.openMarkdown(renderOverlapMarkdown(preview, vessel.name ?? vessel.id, title.trim()));
      const overlaps = preview.warningCount ?? preview.warnings?.length ?? 0;
      const lint = preview.briefLint?.findingCount ?? preview.briefLint?.findings?.length ?? 0;
      if (preview.routingAdvice) void vscode.window.showWarningMessage(`Armada: ${preview.routingAdvice.message}`);
      if (!overlaps && !lint) {
        if (preview.routingAdvice) return 'shown';
        void vscode.window.showInformationMessage(`Armada: ${tf('No overlap or brief lint warnings for this mission on {{name}}.', { name: vessel.name ?? vessel.id })}`);
        return 'clean';
      }
      void vscode.window.showWarningMessage(`Armada: ${tf('{{name}}: {{overlaps}}, {{lint}}.', { name: vessel.name ?? vessel.id, overlaps: tf('{count, plural, one {# overlap warning} other {# overlap warnings}}', { count: overlaps }), lint: tf('{count, plural, one {# brief lint warning} other {# brief lint warnings}}', { count: lint }) })}`);
      return 'shown';
    }, 'failed');
  }

  /**
   * The vessel to preview against: an explicit id, the single matched workspace vessel, a pick among several matches,
   * or a pick among every vessel when none matches. Null when the server has no vessels; undefined when cancelled.
   */
  private async pickVessel(vesselId?: string): Promise<VesselRef | null | undefined> {
    const store = this._Deps.store;
    if (vesselId && vesselId.trim()) {
      const id = vesselId.trim();
      return store.vessels.find((v) => v.id === id) ?? { id };
    }
    if (!store.matches.length) await store.refresh();
    const matched = Array.from(new Map(store.matches.map((m) => [m.vessel.id, m.vessel])).values());
    if (matched.length === 1) return matched[0];
    let candidates = matched;
    let placeHolder = t('Several vessels match the open folders; pick one');
    if (!candidates.length) {
      candidates = store.vessels.length ? store.vessels : await listAllVessels(this._Deps.requireConnection().tenant);
      placeHolder = t('No vessel matches the open repository (by git remote URL); pick one');
    }
    if (!candidates.length) {
      void vscode.window.showWarningMessage(`Armada: ${t('No vessels are registered on this Armada server, so there is nothing to compare the mission with.')}`);
      return null;
    }
    const picked = await vscode.window.showQuickPick(
      candidates.map((v) => ({ label: v.name ?? v.id, description: v.id, detail: v.repoUrl ?? undefined, vessel: v })),
      { title: `Armada: ${t('Preview Mission Overlap')}`, placeHolder, matchOnDescription: true, matchOnDetail: true },
    );
    return picked?.vessel;
  }

  private async openMarkdown(content: string): Promise<void> {
    await showReadOnlyText(content, 'markdown');
  }

  private async guard<T>(fn: () => Promise<T>, fallback: T): Promise<T> {
    try {
      return await fn();
    } catch (err) {
      const message = describeError(err);
      if (needsConnection(err)) {
        void vscode.window.showErrorMessage(`Armada: ${message}`, t('Connect')).then((choice) => {
          if (choice === t('Connect')) void vscode.commands.executeCommand('armada.connect');
        });
      } else {
        void vscode.window.showErrorMessage(`Armada: ${message}`);
      }
      return fallback;
    }
  }
}
