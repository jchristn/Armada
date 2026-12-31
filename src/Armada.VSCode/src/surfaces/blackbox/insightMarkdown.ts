/*
 * Markdown renderings of the black box insight results (timeline, attempt diff, overlap preview, resilience gaps). Pure: no `vscode`
 * import, every server value escaped for Markdown tables, so they are unit tested directly.
 */

import type {
  BlackBoxAttemptDiff,
  BlackBoxEntrySummary,
  BlackBoxResilienceGap,
  BlackBoxTimelinePage,
  BriefLintFinding,
  MissionOverlapPreview,
  MissionOverlapWarning,
  RoutingAdvice,
} from 'armada-ai-client/types/blackbox';
import type { EnumerationResult } from 'armada-ai-client/types/models';
import { entryLabel, formatDate } from '../../util/format';
import { t, tf } from '../../i18n';

/** Escapes a value for a Markdown table cell (pipes, newlines, HTML brackets and backticks). */
export function cell(value: unknown): string {
  const text = value === undefined || value === null || value === '' ? '-' : String(value);
  return text
    .replace(/\\/g, '\\\\')
    .replace(/\|/g, '\\|')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/`/g, '\\`')
    .replace(/\r?\n/g, ' ');
}

/** A Markdown code span (backticks inside are replaced, since a code span cannot escape them). */
export function code(value: unknown): string {
  return '`' + String(value ?? '').replace(/`/g, "'").replace(/\r?\n/g, ' ') + '`';
}

/** Escapes inline Markdown text outside tables. */
export function inline(value: unknown): string {
  return String(value ?? '').replace(/([\\`*_[\]<>#|])/g, '\\$1').replace(/\r?\n/g, ' ');
}

/** The combined timeline page as a Markdown table, with the page position and source counts. */
export function renderTimelineMarkdown(entry: BlackBoxEntrySummary, page: BlackBoxTimelinePage, pageNumber: number, pages: number): string {
  const lines: string[] = [`# ${tf('Black box timeline: {{entry}}', { entry: inline(entryLabel(entry)) })}`, ''];
  lines.push(tf('Entry {{id}}. Page {{page}} of {{pages}}, {{total}} events in all.', { id: code(entry.id), page: pageNumber, pages, total: page.totalRecords }));
  if (page.windowStartUtc || page.windowEndUtc) lines.push(tf('Window: {{from}} to {{to}}.', { from: inline(formatDate(page.windowStartUtc)), to: inline(formatDate(page.windowEndUtc)) }));
  if (page.truncated) lines.push('', `> ${t('Some sources were capped (200 items each, 1000 in all); older or newer events may be missing.')}`);
  lines.push('');
  if (!page.objects.length) {
    lines.push(`_${t('No timeline events were recorded for this entry.')}_`);
  } else {
    lines.push('| Time | Source | Kind | Message | Id |', '|---|---|---|---|---|');
    for (const item of page.objects) {
      lines.push(`| ${cell(formatDate(item.timestampUtc))} | ${cell(item.source)} | ${cell(item.kind)} | ${cell(item.message)} | ${cell(item.entityId)} |`);
    }
  }
  const sources = page.sources ?? [];
  if (sources.length) {
    lines.push('', '## Sources', '', '| Source | Events | Capped |', '|---|---|---|');
    for (const s of sources) lines.push(`| ${cell(s.source)} | ${cell(s.count)} | ${s.truncated ? 'yes' : 'no'} |`);
  }
  return lines.join('\n') + '\n';
}

/** One page of Armada resilience gaps as a Markdown table, most severe first, with the top proposed change of each. */
export function renderGapsMarkdown(page: EnumerationResult<BlackBoxResilienceGap>, pageNumber: number, pages: number): string {
  const lines: string[] = [`# ${t('Armada resilience gaps')}`, ''];
  lines.push(t('Failure modes in Armada\'s own handoff and landing that the black box triaged as Armada defects, grouped by fingerprint.'));
  lines.push(tf('Page {{page}} of {{pages}}, {{total}} failure modes in all.', { page: pageNumber, pages, total: page.totalRecords }), '');
  if (!page.objects.length) {
    lines.push(`_${t('No Armada resilience gaps were recorded.')}_`);
    return lines.join('\n') + '\n';
  }
  lines.push(`| ${[t('Severity'), t('Where'), t('Occurrences'), t('Self-healable'), t('Top proposed change'), t('Versions'), t('Newest entry')].join(' | ')} |`, '|---|---|---|---|---|---|---|');
  for (const g of page.objects) {
    const where = `${g.phase ?? '?'} / ${g.step ?? '?'}${g.failureKind ? ` (${g.failureKind})` : ''}`;
    const healable = `${g.selfHealable ?? 'Unknown'}${g.suspected ? ' (suspected)' : ''}`;
    lines.push(`| ${cell(g.severity)} | ${cell(where)} | ${cell(`${g.occurrences} (${tf('{{count}} open', { count: g.openCount ?? 0 })})`)} | ${cell(healable)} | ${cell(g.topProposedChange?.title)} | ${cell((g.armadaVersions ?? []).join(', '))} | ${cell(g.latestEntryId)} |`);
  }
  const details = page.objects.filter((g) => g.topProposedChange || g.detectionGap);
  if (details.length) {
    lines.push('', `## ${t('Proposed Armada changes')}`);
    for (const g of details) {
      lines.push('', `### ${inline(g.topProposedChange?.title ?? g.fingerprint)}`, '');
      lines.push(tf('Fingerprint {{fingerprint}}, newest entry {{entry}}.', { fingerprint: code(g.fingerprint), entry: `${code(g.latestEntryId ?? '?')}${g.latestMissionId ? ` (${code(g.latestMissionId)})` : ''}` }));
      if (g.detectionGap) lines.push('', tf('Detection gap: {{gap}}', { gap: inline(g.detectionGap) }));
      if (g.topProposedChange) {
        lines.push('', inline(g.topProposedChange.change));
        if (g.topProposedChange.acceptanceTest) lines.push('', tf('Acceptance test: {{test}}', { test: inline(g.topProposedChange.acceptanceTest) }));
      }
    }
  }
  return lines.join('\n') + '\n';
}

/** The attempt diff as a side-by-side Markdown table plus the files only each side changed. */
export function renderDiffMarkdown(diff: BlackBoxAttemptDiff, left: string, right: string): string {
  const leftHead = `${left}${diff.attempt ? ` (${tf('attempt {{number}}', { number: diff.attempt })})` : ''}`;
  const rightHead = `${right}${diff.otherAttempt ? ` (${tf('attempt {{number}}', { number: diff.otherAttempt })})` : ''}`;
  const lines: string[] = [`# ${t('Black box attempt diff')}`, ''];
  lines.push(tf('{{entry}} compared with {{other}}.', { entry: code(diff.entryId), other: code(diff.otherEntryId) }));
  lines.push(`${diff.sameMission ? t('Same mission') : t('Different missions')}; ${diff.sameFingerprint ? t('same failure fingerprint') : t('different failure fingerprints')}.`, '');
  const diffs = diff.differences ?? [];
  if (!diffs.length) {
    lines.push(`_${t('No recorded values differ between the two entries.')}_`);
  } else {
    lines.push(`## ${tf('Differences ({{count}})', { count: diff.differenceCount ?? diffs.length })}`, '');
    lines.push(`| ${t('Section')} | ${t('Field')} | ${cell(leftHead)} | ${cell(rightHead)} |`, '|---|---|---|---|');
    for (const d of diffs) lines.push(`| ${cell(d.section)} | ${cell(d.field)} | ${cell(d.value)} | ${cell(d.otherValue)} |`);
    if ((diff.differenceCount ?? diffs.length) > diffs.length) lines.push('', `_${tf('{{count}} more differences are not shown.', { count: (diff.differenceCount ?? 0) - diffs.length })}_`);
  }
  lines.push('', `## ${t('Changed files')}`, '');
  if (diff.changedFilesKnown === false) {
    lines.push(`_${t('The changed files are not known for one or both entries.')}_`);
  } else {
    lines.push(tf('{{count}} files changed in both.', { count: diff.filesInBothCount ?? 0 }), '');
    lines.push(...fileList(tf('Only in {{entry}}', { entry: leftHead }), diff.filesOnlyInEntry ?? [], diff.filesOnlyInEntryCount));
    lines.push(...fileList(tf('Only in {{entry}}', { entry: rightHead }), diff.filesOnlyInOther ?? [], diff.filesOnlyInOtherCount));
  }
  return lines.join('\n') + '\n';
}

/** The overlap preview and brief lint findings for a mission brief. */
export function renderOverlapMarkdown(preview: MissionOverlapPreview, vesselLabel: string, title: string): string {
  const warnings = preview.warnings ?? [];
  const lint = preview.briefLint?.findings ?? [];
  const lines: string[] = [`# ${tf('Mission overlap preview: {{vessel}}', { vessel: inline(vesselLabel) })}`, ''];
  if (title) lines.push(tf('Mission: {{title}}', { title: inline(title) }), '');
  lines.push(`${tf(preview.activeMissionsTruncated ? 'Compared with {{count}} active missions (the newest 200 only).' : 'Compared with {{count}} active missions.', { count: preview.activeMissionsCompared ?? 0 })} ${tf('{{count}} likely files ({{scoped}} scoped, {{named}} named in the brief).', { count: preview.likelyFileCount ?? 0, scoped: preview.scopedFileCount ?? 0, named: preview.briefPathCount ?? 0 })}`);
  if (preview.trackedFilesKnown === false) lines.push('', `> ${t('The vessel has no local repository on the Admiral, so brief paths could not be checked.')}`);
  if (preview.serializeOverlappingMissions) lines.push('', `> ${t('This vessel serializes overlapping missions: dispatch will chain the mission after the overlapping one.')}`);
  if (preview.suggestedDependsOnMissionId) lines.push('', tf('Suggested dependency: {{id}}.', { id: code(preview.suggestedDependsOnMissionId) }));
  if (preview.routingAdvice) lines.push('', `> ${routingLine(preview.routingAdvice)}`);
  lines.push('', `## ${tf('Overlap warnings ({{count}})', { count: preview.warningCount ?? warnings.length })}`, '');
  if (!warnings.length) lines.push(`_${t('No overlaps with active missions, reservations or hotspots.')}_`);
  else for (const w of warnings) lines.push(`- ${overlapLine(w)}`);
  lines.push('', `## ${tf('Brief lint warnings ({{count}})', { count: preview.briefLint?.findingCount ?? lint.length })}`, '');
  if (!lint.length) lines.push(preview.briefLint ? `_${t('The brief is clean.')}_` : `_${t('The server returned no lint result.')}_`);
  else for (const f of lint) lines.push(`- ${lintLine(f)}`);
  const likely = preview.likelyFiles ?? [];
  if (likely.length) {
    lines.push('', `## ${t('Likely files')}`, '');
    for (const f of likely) lines.push(`- ${code(f)}`);
  }
  return lines.join('\n') + '\n';
}

/** Where a mission was rerouted to, or who suits it better, as one line. */
export function routingLine(a: RoutingAdvice): string {
  return `**${a.action === 'Rerouted' ? t('Rerouted') : t('Better elsewhere')}**: ${inline(a.message)}`;
}

/** One overlap warning as one line. */
export function overlapLine(w: MissionOverlapWarning): string {
  const parts: string[] = [`**${inline(w.kind)}**: ${inline(w.message)}`];
  if (w.overlappingMissionId) parts.push(`(${code(w.overlappingMissionId)}${w.overlappingMissionStatus ? ` ${inline(w.overlappingMissionStatus)}` : ''})`);
  if (w.directory) parts.push(`in ${code(w.directory)}`);
  const files = w.files ?? [];
  if (files.length) parts.push(`${t('files')}: ${files.slice(0, 10).map((f) => code(f)).join(', ')}${(w.fileCount ?? files.length) > Math.min(10, files.length) ? ` ${tf('and {{count}} more', { count: (w.fileCount ?? files.length) - Math.min(10, files.length) })}` : ''}`);
  if (w.serialized) parts.push(`(${t('chained after it')})`);
  return parts.join(' ');
}

/** One brief lint finding as one line. */
export function lintLine(f: BriefLintFinding): string {
  const parts: string[] = [`**${inline(f.ruleId)}**: ${inline(f.message)}`];
  if (f.excerpt) parts.push(`("${inline(f.excerpt)}")`);
  if (f.suggestion) parts.push(tf('Suggestion: {{suggestion}}', { suggestion: inline(f.suggestion) }));
  return parts.join(' ');
}

function fileList(heading: string, files: string[], total: number | undefined): string[] {
  const count = total ?? files.length;
  const lines = [`### ${inline(heading)} (${count})`, ''];
  if (!files.length) lines.push('_None._');
  else for (const f of files) lines.push(`- ${code(f)}`);
  if (count > files.length) lines.push(`- _${tf('and {{count}} more', { count: count - files.length })}_`);
  lines.push('');
  return lines;
}
