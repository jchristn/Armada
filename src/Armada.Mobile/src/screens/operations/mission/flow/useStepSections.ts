import { enumerateArtifacts, getMission, getMissionWaits, listHandoffArtifacts, listMissionSubmissions } from 'armada-ai-client';
import type { MissionFlow, MissionFlowRun, MissionFlowStage } from 'armada-ai-client/types/models';
import { FLOW_CHECK_TEXT, flowRunDetails, isBlockingFlowFinding } from '@dashboard/lib/missionFlowDetails';
import { upstreamStage, type FlowGraph, type FlowNode, type FlowStats } from '@dashboard/lib/missionFlow';
import type { FlowWords } from '@dashboard/lib/missionFlowWords';
import { summarizeWaits, waitBreakdown } from '@dashboard/lib/missionWaits';
import { formatTokens } from '@dashboard/lib/tokenUsage';
import { useQuery, type QueryState } from '../../../../data/useQuery';
import type { IconName } from '../../../../components/ui';
import type { FlowBlock } from './flowItems';

/** A page the step sheet opens over its sections. */
export type FlowPageKind = 'instructions' | 'diff' | 'log';

export interface FlowSectionAction {
  key: FlowPageKind;
  label: string;
  icon: IconName;
}

export type FlowSectionName = 'inputs' | 'output' | 'telemetry' | 'result';

/** One section of the step sheet, as data: what it shows is what its copy control copies. */
export interface FlowSectionModel {
  name: FlowSectionName;
  title: string;
  blocks: FlowBlock[];
  actions: FlowSectionAction[];
}

/** Findings listed in the sheet; the mission screen has the rest. */
export const FINDINGS_SHOWN = 8;

const NONE = Promise.resolve(null);

/** What a value reads while its source is read, when the source failed, or when nothing was recorded. */
function readingOf(query: Pick<QueryState<unknown>, 'data' | 'error' | 'loading'>, words: FlowWords): string | null {
  if (query.error && !query.data) return words.t('Could not be read: {{message}}', { message: query.error });
  if (query.loading && !query.data) return words.t('Loading...');
  return null;
}

const diffText = (diff: { files: number; added: number; removed: number }, words: FlowWords) =>
  `${words.t('{count, plural, one {# file} other {# files}}', { count: diff.files })} +${diff.added} \u2212${diff.removed}`;

/** The four sections of one run: what it was given, what it made, what it took and how it ended. */
export function useRunSections(flow: MissionFlow, stage: MissionFlowStage, run: MissionFlowRun, words: FlowWords, now: number, formatDateTime: (utc: string | null | undefined) => string): FlowSectionModel[] {
  const { t, unknown } = words;
  const id = stage.missionId;
  const version = `${stage.status}:${stage.runCount}`;
  const mission = useQuery(() => getMission(id), [id, version]);
  const submissions = useQuery(() => listMissionSubmissions(id), [id, version]);
  const handoffs = useQuery(() => listHandoffArtifacts(id, { maxResults: 100 }), [id, version]);
  const upstreamId = upstreamStage(flow, stage)?.missionId ?? null;
  const received = useQuery(() => (upstreamId ? listHandoffArtifacts(upstreamId, { maxResults: 100 }) : NONE), [upstreamId, version]);
  const waits = useQuery(() => getMissionWaits(id), [id, version]);
  const artifacts = useQuery(() => (stage.artifactCount > 0 ? enumerateArtifacts({ missionId: id, maxResults: 20 }) : NONE), [id, stage.artifactCount]);

  const details = flowRunDetails(flow, stage, run, { mission: mission.data, submissions: submissions.data, handoffs: handoffs.data?.objects ?? null, received: received.data?.objects ?? null });
  const { upstream, upstreamHandoff } = details;
  const waited = waits.data ? summarizeWaits(waits.data.objects, now) : null;

  const inputs: FlowBlock[] = [];
  const briefReading = readingOf(mission, words);
  inputs.push(details.brief ? { kind: 'prose', label: t('Brief'), text: details.brief } : { kind: 'fact', label: t('Brief'), value: briefReading ?? unknown });
  inputs.push({ kind: 'fact', label: t('Received from'), value: upstream ? words.employee(upstream) : t('The request') });
  if (upstream?.submissionSummary) inputs.push({ kind: 'prose', label: t('Summary of {{name}}', { name: words.employee(upstream) }), text: upstream.submissionSummary });
  if (upstream) {
    const handed = upstreamHandoff ? [
      upstreamHandoff.verdict,
      upstreamHandoff.commitHash?.slice(0, 7),
      upstreamHandoff.findings.length > 0 ? t('{count, plural, one {# finding} other {# findings}}', { count: upstreamHandoff.findings.length }) : null,
      upstreamHandoff.requiredActions.length > 0 ? t('{count, plural, one {# required action} other {# required actions}}', { count: upstreamHandoff.requiredActions.length }) : null,
      formatDateTime(upstreamHandoff.createdUtc),
    ].filter(Boolean).join(', ') : readingOf(received, words) ?? unknown;
    inputs.push({ kind: 'fact', label: t('Handoff'), value: handed });
  }
  inputs.push({ kind: 'fact', label: t('Playbooks'), value: readingOf(mission, words) ?? (details.playbooks.length === 0 ? t('None') : details.playbooks.map((playbook) => playbook.fileName).join(', ')) });

  const output: FlowBlock[] = [];
  output.push(details.summary ? { kind: 'prose', label: t('Summary'), text: details.summary } : { kind: 'fact', label: t('Summary'), value: readingOf(submissions, words) ?? unknown });
  output.push({ kind: 'fact', label: t('Commit'), value: details.commit ? details.commit.slice(0, 12) : unknown });
  output.push({ kind: 'fact', label: t('Change'), value: details.isLast && stage.diff ? diffText(stage.diff, words) : unknown });
  output.push({ kind: 'fact', label: t('Artifacts'), value: stage.artifactCount === 0 ? t('None') : readingOf(artifacts, words) ?? (artifacts.data?.objects.map((artifact) => artifact.name).join(', ') || unknown) });

  const usage = run.usage;
  const telemetry: FlowBlock[] = [
    { kind: 'fact', label: t('Started'), value: run.startedUtc ? formatDateTime(run.startedUtc) : unknown },
    { kind: 'fact', label: t('Ended'), value: run.endedUtc ? formatDateTime(run.endedUtc) : unknown },
    { kind: 'fact', label: t('Time'), value: words.duration(words.runTime(stage, run)) },
    { kind: 'fact', label: t('Waits'), value: readingOf(waits, words) ?? (waited && waited.byGate.length > 0 ? waitBreakdown(waited, t) : unknown) },
    { kind: 'fact', label: t('Runs'), value: `${stage.runCount}${stage.tierUpCount > 0 ? `, ${t('{count, plural, one {# tier-up} other {# tier-ups}}', { count: stage.tierUpCount })}` : ''}` },
    { kind: 'fact', label: t('Tokens in'), value: usage ? `${usage.estimated ? '~' : ''}${formatTokens(usage.inputTokens)}${usage.cachedTokens > 0 ? ` (${t('{{tokens}} from cache', { tokens: formatTokens(usage.cachedTokens) })})` : ''}` : unknown },
    { kind: 'fact', label: t('Tokens out'), value: usage ? `${usage.estimated ? '~' : ''}${formatTokens(usage.outputTokens)}` : unknown },
    { kind: 'fact', label: t('Cost'), value: words.cost(usage) || unknown },
    { kind: 'fact', label: t('Captain'), value: run.captainName ?? run.captainId ?? unknown },
    { kind: 'fact', label: t('Model'), value: run.model ? `${run.model}${run.runtime ? ` (${run.runtime})` : ''}` : unknown },
  ];

  const findingsReading = readingOf(submissions.data || !handoffs.data ? submissions : handoffs, words);
  const findings = details.findings.slice(0, FINDINGS_SHOWN).map((finding) => {
    const where = finding.file ? `\`${finding.file}${finding.line ? `:${finding.line}` : ''}\` ` : '';
    return `- **${t(isBlockingFlowFinding(finding) ? 'Blocking' : 'Not blocking')}** ${where}${finding.summary ?? ''}${finding.requiredFix ? ` ${finding.requiredFix}` : ''}`;
  });
  if (details.findings.length > FINDINGS_SHOWN) findings.push(t('{{count}} more on the mission page', { count: details.findings.length - FINDINGS_SHOWN }));
  const result: FlowBlock[] = [{ kind: 'fact', label: t('Verdict'), value: details.verdict ?? unknown }];
  if (details.reason) result.push({ kind: 'fact', label: t('Failure reason'), value: details.reason });
  result.push({
    kind: 'fact',
    label: t('Checks'),
    value: readingOf(handoffs, words) ?? (details.checks.length > 0 ? details.checks.map((check) => `${t(FLOW_CHECK_TEXT[check.status])}${check.failedCommand ? ` ${check.failedCommand}` : ''}`).join(', ') : unknown),
  });
  result.push(findings.length > 0 ? { kind: 'prose', label: t('Findings'), text: findings.join('\n') } : { kind: 'fact', label: t('Findings'), value: findingsReading ?? unknown });

  return [
    { name: 'inputs', title: t('Inputs'), blocks: inputs, actions: [{ key: 'instructions', label: t('Instructions'), icon: 'reader-outline' }] },
    { name: 'output', title: t('Output'), blocks: output, actions: flow.vesselId ? [{ key: 'diff', label: t('Diff'), icon: 'git-compare-outline' }] : [] },
    { name: 'telemetry', title: t('Telemetry'), blocks: telemetry, actions: [{ key: 'log', label: t('Log'), icon: 'document-text-outline' }] },
    { name: 'result', title: t('Result'), blocks: result, actions: [] },
  ];
}

/** The sections of the request: who asked, and the brief it handed to the first stage. */
export function useRequestSections(flow: MissionFlow, words: FlowWords, formatDateTime: (utc: string | null | undefined) => string): FlowSectionModel[] {
  const { t, unknown } = words;
  const { request } = flow;
  const first = flow.stages[0];
  const cut = !!first && request.briefLength > (request.brief?.length ?? 0);
  const whole = useQuery(() => (cut ? getMission(first.missionId) : NONE), [cut, first?.missionId]);
  const brief = whole.data?.description ?? request.brief;
  const inputs: FlowBlock[] = [{ kind: 'fact', label: t('Asked by'), value: words.asker(request) }];
  if (flow.voyageId) inputs.push({ kind: 'fact', label: t('Voyage'), value: flow.voyageTitle ?? flow.voyageId });
  return [
    { name: 'inputs', title: t('Inputs'), blocks: inputs, actions: [] },
    { name: 'output', title: t('Output'), blocks: [brief ? { kind: 'prose', label: t('Brief'), text: brief } : { kind: 'fact', label: t('Brief'), value: readingOf(whole, words) ?? unknown }], actions: [] },
    { name: 'telemetry', title: t('Telemetry'), blocks: [{ kind: 'fact', label: t('Asked'), value: formatDateTime(request.createdUtc) }, { kind: 'fact', label: t('Stages'), value: String(flow.stages.length) }], actions: [] },
    { name: 'result', title: t('Result'), blocks: [{ kind: 'fact', label: t('Result'), value: first ? t('Handed to {{name}}', { name: words.employee(first) }) : unknown }], actions: [] },
  ];
}

/** The sections of the result: what became of the work. */
export function resultSections(flow: MissionFlow, graph: FlowGraph, stats: FlowStats, words: FlowWords, formatDateTime: (utc: string | null | undefined) => string): FlowSectionModel[] {
  const { t, unknown } = words;
  const { stage, commit, prUrl, reason } = graph.outcome;
  const node = graph.nodes.find((candidate) => candidate.kind === 'result');
  const output: FlowBlock[] = [
    { kind: 'fact', label: t('Commit'), value: commit ?? unknown },
    { kind: 'fact', label: t('Branch'), value: stage?.branchName ?? unknown },
  ];
  if (prUrl) output.push({ kind: 'fact', label: t('Pull request'), value: prUrl });
  output.push({ kind: 'fact', label: t('Change'), value: stats.diff ? diffText(stats.diff, words) : unknown });
  const result: FlowBlock[] = [{ kind: 'fact', label: t('Status'), value: node ? t(node.status) : unknown }];
  if (reason) result.push({ kind: 'fact', label: t('Failure reason'), value: stage?.failureReason === reason ? reason : t(reason) });
  return [
    { name: 'inputs', title: t('Inputs'), blocks: [{ kind: 'fact', label: t('Received from'), value: stage ? words.employee(stage) : unknown }], actions: [] },
    { name: 'output', title: t('Output'), blocks: output, actions: [] },
    {
      name: 'telemetry',
      title: t('Telemetry'),
      blocks: [
        { kind: 'fact', label: t('Asked'), value: formatDateTime(flow.request.createdUtc) },
        { kind: 'fact', label: t('Ended'), value: stage?.completedUtc ? formatDateTime(stage.completedUtc) : unknown },
        { kind: 'fact', label: t('Elapsed'), value: words.duration(stats.elapsedMs) },
        { kind: 'fact', label: t('Working'), value: words.duration(stats.workingMs) },
      ],
      actions: [],
    },
    { name: 'result', title: t('Result'), blocks: result, actions: [] },
  ];
}

/** Whether a node is a run with its stage, which the run sections need. */
export const isRunNode = (node: FlowNode): node is FlowNode & { stage: MissionFlowStage; run: MissionFlowRun } => node.kind === 'run' && !!node.stage && !!node.run;
