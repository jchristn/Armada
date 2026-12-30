import type { CSSProperties, MouseEvent } from 'react';
import { Link } from 'react-router-dom';
import type { MissionFlow } from 'armada-ai-client/types/models';
import type { FlowNode, FlowOutcome } from '../../../lib/missionFlow';
import type { FlowBox } from '../../../lib/missionFlowLayout';
import { avatarHue, initials } from '../../../lib/orgChartLayout';
import FlowIcon from './FlowIcon';
import type { FlowWords } from './useFlowWords';

/** Steps shown on the card of a collapsed mission; the rest are counted. */
const STEPS_SHOWN = 5;

/** What a word beside a mission's status means. */
const FLOW_BRANCH_HINT: Record<string, string> = {
  integration: 'Starts after every other mission in the voyage has settled.',
  'continues parent': 'Works on its parent mission\'s branch, after the parent finished.',
  'forks from parent': 'Starts a new branch from the head of its parent mission\'s branch.',
};

interface FlowNodeCardProps {
  flow: MissionFlow;
  node: FlowNode;
  box: FlowBox;
  outcome: FlowOutcome;
  words: FlowWords;
  viewed: boolean;
  selected: boolean;
  /** The one node that Tab reaches; the arrow keys move from there. */
  tabbable: boolean;
  /** A drag that ended on a card is not a click on it. */
  onSelect: (id: string) => void;
  onFocus: (id: string) => void;
}

/** One card of the journey. A run, the request and the result open the panel; a linked mission opens its own page. */
export default function FlowNodeCard({ flow, node, box, outcome, words, viewed, selected, tabbable, onSelect, onFocus }: FlowNodeCardProps) {
  const { t } = words;
  const common = {
    className: `mflow-node is-${node.kind} tone-${node.tone}${viewed ? ' is-viewed' : ''}${selected ? ' is-selected' : ''}`,
    style: { left: box.x, top: box.y, width: box.width, height: box.height } as CSSProperties,
    'data-flow-node': node.id,
    'data-tone': node.tone,
    'aria-label': words.sentence(node, flow) + (viewed ? `. ${t('This is the stage you are viewing.')}` : ''),
    tabIndex: tabbable ? 0 : -1,
    onFocus: () => onFocus(node.id),
  };

  if (node.kind === 'link' || node.kind === 'parent' || node.kind === 'more') {
    const relation = node.kind === 'parent' ? 'Parent mission' : (node.link?.kind ?? node.moreKind) === 'Slice' ? 'Other slice' : 'Child mission';
    const to = node.link ? `/missions/${encodeURIComponent(node.link.missionId)}#flow` : flow.voyageId ? `/voyages/${encodeURIComponent(flow.voyageId)}` : '/missions';
    return (
      <Link {...common} to={to} draggable={false} title={node.link ? node.link.title : t('Open the voyage with all of its missions.')}>
        <span className="mflow-kicker"><FlowIcon shape="link" />{t(relation)}</span>
        <span className="mflow-name" data-i18n-skip={node.link ? 'true' : undefined}>{words.title(node, flow)}</span>
        {node.link && <span className="mflow-status"><FlowIcon tone={node.tone} />{t(node.status)}</span>}
      </Link>
    );
  }

  if (node.kind === 'mission' && node.mission) {
    const { mission } = node;
    return (
      <Link {...common} className={`${common.className}${mission.collapsed ? ' is-collapsed' : ''}`} to={`/missions/${encodeURIComponent(mission.id)}#flow`} draggable={false} title={`${mission.title}\n${t('Open the flow of this mission.')}`}>
        <span className="mflow-name" data-i18n-skip="true">{mission.title}</span>
        <span className="mflow-line">
          <span className="mflow-status"><FlowIcon tone={node.tone} />{t(node.status)}</span>
          {mission.branch && <span className="mflow-attempt" title={t(FLOW_BRANCH_HINT[mission.branch] ?? mission.branch)}>{t(mission.branch)}</span>}
        </span>
        {mission.collapsed && (
          <span className="mflow-steps">
            {mission.steps.slice(0, STEPS_SHOWN).map((step) => (
              <span key={step.id} className={`mflow-step tone-${step.tone}`} data-tone={step.tone} title={t('{{name}}: {{status}}', { name: words.title(step, flow), status: t(step.status) })}>
                <FlowIcon tone={step.tone} /><span data-i18n-skip="true">{initials(words.title(step, flow))}</span>
              </span>
            ))}
            {mission.steps.length > STEPS_SHOWN && <span className="mflow-attempt">+{mission.steps.length - STEPS_SHOWN}</span>}
          </span>
        )}
      </Link>
    );
  }

  const select = (event: MouseEvent) => { event.preventDefault(); onSelect(node.id); };
  if (node.kind === 'request') {
    return (
      <button type="button" {...common} aria-pressed={selected} onClick={select} title={t('Who asked for this work, and the brief.')}>
        <span className="mflow-kicker"><FlowIcon shape="request" />{t('Request')}</span>
        <span className="mflow-name" data-i18n-skip="true">{words.asker(flow.request)}</span>
        <span className="mflow-brief" data-i18n-skip="true">{flow.request.brief ?? words.unknown}</span>
      </button>
    );
  }
  if (node.kind === 'result') {
    return (
      <button type="button" {...common} aria-pressed={selected} onClick={select} title={t('What became of the work.')}>
        <span className="mflow-kicker"><FlowIcon shape="result" />{t('Result')}</span>
        <span className="mflow-status is-large"><FlowIcon tone={node.tone} />{t(node.status)}</span>
        {outcome.reason && (outcome.reason === outcome.stage?.failureReason
          ? <span className="mflow-brief" data-i18n-skip="true">{outcome.reason.split('\n', 1)[0]}</span>
          : <span className="mflow-brief">{t(outcome.reason)}</span>)}
        {outcome.missions && <span className="mflow-brief">{t('{{done}} of {{total}} missions done', outcome.missions)}</span>}
        {outcome.commit && <span className="mflow-fact"><span>{t('Commit')}</span><span className="mono" data-i18n-skip="true">{outcome.commit.slice(0, 7)}</span></span>}
        {outcome.prUrl && <span className="mflow-fact"><span>{t('Pull request')}</span><span className="mono" data-i18n-skip="true">{outcome.prUrl.split('/').pop()}</span></span>}
      </button>
    );
  }

  const stage = node.stage!;
  const run = node.run!;
  const name = stage.employeeName;
  const duty = words.dutyOf(stage);
  const attempt = words.attempts(node);
  const started = !!run.startedUtc || node.tone === 'done' || node.tone === 'failed' || node.tone === 'returned';
  const price = words.cost(run.usage);
  const captain = [run.captainName ?? run.captainId, run.model].filter(Boolean).join(', ');
  return (
    <button type="button" {...common} aria-pressed={selected} aria-current={viewed ? 'step' : undefined} onClick={select} title={stage.title}>
      <span className="mflow-head">
        <span className={`org-card-avatar mflow-avatar${name ? '' : ' is-empty'}`} aria-hidden="true" data-i18n-skip="true"
          style={{ '--avatar-hue': avatarHue(stage.employeeId || name || '') } as CSSProperties}>{name ? initials(name) : '?'}</span>
        <span className="mflow-names">
          <span className="mflow-name" data-i18n-skip={name ? 'true' : undefined}>{name || t('Unassigned')}</span>
          {duty && <span className="mflow-duty">{duty}</span>}
        </span>
      </span>
      <span className="mflow-line">
        <span className="mflow-status"><FlowIcon tone={node.tone} />{t(node.status)}</span>
        {node.round ? <span className="mflow-chip" title={t('The work was sent back this many times before this run.')}>{t('Rework {{round}}', { round: node.round })}</span> : null}
      </span>
      {(captain || attempt) && (
        <span className="mflow-line">
          <span className="mflow-captain" data-i18n-skip="true">{captain}</span>
          {attempt && <span className="mflow-attempt">{attempt}</span>}
        </span>
      )}
      {started && (
        <span className="mflow-facts">
          <span className="mflow-fact"><span>{t('Time')}</span><span>{words.duration(words.runTime(stage, run))}</span></span>
          <span className="mflow-fact"><span>{t('Tokens')}</span><span>{words.tokens(run.usage)}{price ? `, ${price}` : ''}</span></span>
        </span>
      )}
    </button>
  );
}
