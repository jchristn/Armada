import type { MissionFlow, MissionFlowRequest, MissionFlowRun, MissionFlowStage, MissionFlowUsage } from 'armada-ai-client/types/models';
import { dutyName } from './duties';
import { formatDurationMs, type Translate } from './fleetActionLabels';
import { ROOT_KIND_TEXT } from './lineages';
import { FLOW_CARGO_TEXT, FLOW_COUNT_TEXT, FLOW_EDGE_TEXT, runSpan, type FlowEdge, type FlowNode } from './missionFlow';
import { baseTitle } from './missionTree';
import { formatTokens } from './tokenUsage';
import { formatCost } from './usageCost';

/**
 * The words of a mission's journey in the reader's language, for the dashboard's flowchart and the phone's flow. What was
 * not recorded says so. No React: each client passes its own translate function.
 */
export function flowWords(t: Translate, locale: string, now: number) {
  const unknown = t('Not recorded');
  const duration = (ms: number | null) => (ms === null ? unknown : formatDurationMs(t, locale, ms));
  const dutyOf = (stage: Pick<MissionFlowStage, 'duty'>) => (stage.duty ? dutyName(stage.duty, t) : null);
  const employee = (stage: MissionFlowStage) => stage.employeeName || dutyOf(stage) || t('Unassigned');
  const runTime = (stage: MissionFlowStage, run: MissionFlowRun) => {
    const span = runSpan(stage, run, now);
    return span ? span.to - span.from : null;
  };
  const tokens = (usage: MissionFlowUsage | null) => (usage ? `${usage.estimated ? '~' : ''}${formatTokens(usage.inputTokens + usage.outputTokens)}` : unknown);
  const cost = (usage: MissionFlowUsage | null) => formatCost(usage?.cost);
  const asker = (request: MissionFlowRequest) => request.employeeName || (request.rootKind && request.rootKind !== 'Person' ? t(ROOT_KIND_TEXT[request.rootKind as keyof typeof ROOT_KIND_TEXT] ?? request.rootKind) : request.userName) || unknown;
  const cargo = (edge: FlowEdge): string => {
    if (edge.kind !== 'forward') return t(FLOW_EDGE_TEXT[edge.kind]);
    if (edge.pending) return t('Not handed over yet');
    return edge.cargo ? t(FLOW_CARGO_TEXT[edge.cargo]) : t('Nothing handed over');
  };
  const count = (edge: FlowEdge): string | null => {
    const key = edge.cargo ? FLOW_COUNT_TEXT[edge.cargo] : undefined;
    // The server leaves out what it has not recorded, so the count can also be undefined.
    return key && (edge.count ?? null) !== null ? t(key, { count: edge.count }) : null;
  };
  const attempts = (node: FlowNode): string | null => (node.stage && node.run && node.stage.runCount > 1 ? t('Run {{number}} of {{count}}', { number: node.run.attempt, count: node.stage.runCount }) : null);
  const title = (node: FlowNode, flow: MissionFlow): string => {
    if (node.kind === 'request') return t('Request');
    if (node.kind === 'result') return t('Result');
    if (node.kind === 'more') return t('{count, plural, one {# more mission} other {# more missions}}', { count: node.moreCount ?? 0 });
    if (node.link) return baseTitle(node.link.title);
    if (node.mission) return node.mission.title;
    return node.stage ? employee(node.stage) : flow.title;
  };
  /** All a node says, in one sentence for a screen reader. */
  const sentence = (node: FlowNode, flow: MissionFlow): string => {
    const parts = [title(node, flow)];
    if (node.kind === 'request') return [...parts, asker(flow.request), flow.request.brief ?? unknown].join('. ');
    if (node.stage && node.run) {
      const duty = dutyOf(node.stage);
      if (duty && duty !== parts[0]) parts.push(duty);
      parts.push(t(node.status));
      if (node.round) parts.push(t('Rework {{round}}', { round: node.round }));
      const attempt = attempts(node);
      if (attempt) parts.push(attempt);
      if (node.run.captainName || node.run.captainId) parts.push(`${t('Captain')}: ${node.run.captainName ?? node.run.captainId}`);
      if (node.run.model) parts.push(`${t('Model')}: ${node.run.model}`);
      if (node.run.startedUtc || node.tone === 'done') {
        parts.push(`${t('Time')}: ${duration(runTime(node.stage, node.run))}`, `${t('Tokens')}: ${tokens(node.run.usage)}`);
        const price = cost(node.run.usage);
        if (price) parts.push(`${t('Cost')}: ${price}`);
      }
    } else {
      parts.push(t(node.status));
      if (node.mission?.branch) parts.push(t(node.mission.branch));
      if (node.mission?.collapsed) parts.push(...node.mission.steps.map((step) => t('{{name}}: {{status}}', { name: title(step, flow), status: t(step.status) })));
    }
    return parts.join('. ');
  };
  return { t, locale, unknown, duration, dutyOf, employee, runTime, tokens, cost, asker, cargo, count, attempts, title, sentence };
}

export type FlowWords = ReturnType<typeof flowWords>;
