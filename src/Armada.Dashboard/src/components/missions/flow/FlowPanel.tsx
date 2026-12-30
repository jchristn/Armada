import { useEffect, useRef, useState, type ReactNode } from 'react';
import { createPortal } from 'react-dom';
import { Link } from 'react-router-dom';
import { enumerateArtifacts, getMission, getMissionDiff, getMissionInstructions, getMissionLog, getMissionWaits, listHandoffArtifacts, listMissionSubmissions } from 'armada-ai-client';
import type { MissionFlow, MissionFlowRun, MissionFlowStage } from 'armada-ai-client/types/models';
import { flowOutcome, upstreamStage, type FlowEdge, type FlowGraph, type FlowNode, type FlowStats } from '../../../lib/missionFlow';
import { summarizeWaits, waitBreakdown } from '../../../lib/missionWaits';
import { FLOW_CHECK_TEXT, isBlockingFlowFinding, flowRunDetails, type FlowFinding } from '../../../lib/missionFlowDetails';
import { formatTokens } from '../../../lib/tokenUsage';
import { useLocale } from '../../../context/LocaleContext';
import CopyButton from '../../shared/CopyButton';
import DialogShell from '../../shared/DialogShell';
import DiffViewer from '../../shared/DiffViewer';
import LogViewer from '../../shared/LogViewer';
import Markdown from '../../shared/Markdown';
import type { VoyageLane } from '../../../lib/voyageFlow';
import FlowIcon from './FlowIcon';
import type { FlowWords } from './useFlowWords';

/** Findings listed in the panel; the mission page has the rest. */
const FINDINGS_SHOWN = 8;
const LOG_LINES = 500;

interface Loaded<T> { data: T | null; error: string | null; loading: boolean }

const messageOf = (error: unknown) => (error instanceof Error ? error.message : String(error));

/** Read one thing for the panel. It keeps what it has while it reads again, and its failure is its own. */
function useLoaded<T>(key: string | null, read: () => Promise<T>): Loaded<T> {
  const [state, setState] = useState<Loaded<T> & { subject: string | null }>({ data: null, error: null, loading: key !== null, subject: null });
  const readRef = useRef(read);
  readRef.current = read;
  // The part before the bar names what is read; the rest only says that it may have changed.
  const subject = key?.split('|')[0] ?? null;
  useEffect(() => {
    if (key === null) return undefined;
    let current = true;
    setState((previous) => ({ data: previous.subject === subject ? previous.data : null, error: null, loading: true, subject }));
    void (async () => {
      try {
        const data = await readRef.current();
        if (current) setState({ data, error: null, loading: false, subject });
      } catch (error) {
        if (current) setState((previous) => ({ ...previous, error: messageOf(error), loading: false }));
      }
    })();
    return () => { current = false; };
  }, [key, subject]);
  return state;
}

function Fact({ label, children }: { label: string; children: ReactNode }) {
  return <div className="mflow-panel-fact"><dt>{label}</dt><dd>{children}</dd></div>;
}

/** What is being read says so, and a failure to read is told apart from nothing recorded. */
function Reading({ of, words, empty, children }: { of: Loaded<unknown>; words: FlowWords; empty: boolean; children: ReactNode }) {
  if (of.error && !of.data) return <span className="mflow-panel-error">{words.t('Could not be read: {{message}}', { message: of.error })}</span>;
  if (of.loading && !of.data) return <span className="text-dim">{words.t('Loading...')}</span>;
  return empty ? <span className="text-dim">{words.unknown}</span> : <>{children}</>;
}

/** A section as plain text for the clipboard: prose as its markdown source, facts as "Label: value", buttons left out. */
export function sectionText(section: HTMLElement): string {
  const lines: string[] = [];
  const walk = (element: Element) => {
    if (element instanceof HTMLElement && element.dataset.copy !== undefined) { lines.push(element.dataset.copy); return; }
    if (element.tagName === 'BUTTON' || element.classList.contains('mflow-section-head')) return;
    if (element.classList.contains('mflow-panel-fact')) {
      const label = element.querySelector('dt')?.textContent?.trim() ?? '';
      const value = element.querySelector('dd');
      const parts: string[] = [];
      value?.childNodes.forEach((node) => {
        const text = node instanceof HTMLElement && node.dataset.copy !== undefined ? node.dataset.copy : node.textContent?.trim();
        if (text) parts.push(text);
      });
      lines.push(`${label}: ${parts.join(' ')}`);
      return;
    }
    if (['DL', 'DIV', 'SPAN'].includes(element.tagName) && element.children.length > 0 && !element.classList.contains('markdown')) { Array.from(element.children).forEach(walk); return; }
    const text = element.textContent?.trim();
    if (text) lines.push(text);
  };
  Array.from(section.children).forEach(walk);
  return lines.join('\n');
}

function Section({ name, title, children }: { name: string; title: string; children: ReactNode }) {
  const { t } = useLocale();
  const ref = useRef<HTMLElement>(null);
  return (
    <section ref={ref} className="mflow-panel-section" data-section={name}>
      <div className="mflow-section-head">
        <h5>{title}</h5>
        <CopyButton text="" read={() => (ref.current ? sectionText(ref.current) : '')} title={t('Copy {{section}} as text, with the brief and the summary as written.', { section: title })} />
      </div>
      {children}
    </section>
  );
}

/** Text an employee wrote, drawn as markdown; the clipboard gets the source. */
function Prose({ text, className = 'mflow-text' }: { text: string; className?: string }) {
  return <div className={className} data-i18n-skip="true" data-copy={text} tabIndex={0}><Markdown untrusted preserveLineBreaks>{text}</Markdown></div>;
}

function Findings({ findings, words }: { findings: readonly FlowFinding[]; words: FlowWords }) {
  const { t } = words;
  return (
    <>
      <ul className="mflow-findings">
        {findings.slice(0, FINDINGS_SHOWN).map((finding, index) => (
          <li key={index} className={isBlockingFlowFinding(finding) ? 'is-blocking' : undefined}>
            <strong>{t(isBlockingFlowFinding(finding) ? 'Blocking' : 'Not blocking')}</strong>{' '}
            <span data-i18n-skip="true">{finding.file && <code>{finding.file}{finding.line ? `:${finding.line}` : ''}</code>} {finding.summary}{finding.requiredFix ? ` ${finding.requiredFix}` : ''}</span>
          </li>
        ))}
      </ul>
      {findings.length > FINDINGS_SHOWN && <p className="text-dim">{t('{{count}} more on the mission page', { count: findings.length - FINDINGS_SHOWN })}</p>}
    </>
  );
}

/** The four sections of one run: what it was given, what it made, what it took and how it ended. */
function RunSections({ flow, stage, run, words, now }: { flow: MissionFlow; stage: MissionFlowStage; run: MissionFlowRun; words: FlowWords; now: number }) {
  const { t, unknown } = words;
  const { formatDateTime } = useLocale();
  const id = stage.missionId;
  const upstream = upstreamStage(flow, stage);
  const version = `${stage.status}:${stage.runCount}`;
  const mission = useLoaded(`${id}|${version}`, () => getMission(id));
  const submissions = useLoaded(`${id}|${version}`, () => listMissionSubmissions(id));
  const handoffs = useLoaded(`${id}|${version}`, () => listHandoffArtifacts(id, { maxResults: 100 }));
  const received = useLoaded(upstream ? `${upstream.missionId}|${upstream.status}:${upstream.runCount}` : null, () => listHandoffArtifacts(upstream!.missionId, { maxResults: 100 }));
  const waits = useLoaded(`${id}|${version}`, () => getMissionWaits(id));
  const artifacts = useLoaded(stage.artifactCount > 0 ? `${id}|${stage.artifactCount}` : null, () => enumerateArtifacts({ missionId: id, maxResults: 20 }));
  const [text, setText] = useState<{ title: string; content: string; markdown: boolean } | null>(null);
  const [diff, setDiff] = useState<{ rawDiff: string; loading: boolean; error?: string } | null>(null);

  const details = flowRunDetails(flow, stage, run, { mission: mission.data, submissions: submissions.data, handoffs: handoffs.data?.objects ?? null, received: received.data?.objects ?? null });
  const { isLast, upstreamHandoff, summary, findings, verdict, reason, brief, playbooks, checks } = details;
  const waited = waits.data ? summarizeWaits(waits.data.objects, now) : null;

  async function openText(title: string, markdown: boolean, read: () => Promise<string>) {
    setText({ title, content: t('Loading...'), markdown: false });
    try {
      setText({ title, content: (await read()) || unknown, markdown });
    } catch (error) {
      setText({ title, content: t('Could not be read: {{message}}', { message: messageOf(error) }), markdown: false });
    }
  }
  async function openDiff() {
    setDiff({ rawDiff: '', loading: true });
    try {
      const result = await getMissionDiff(id);
      setDiff({ rawDiff: result?.diff || '', loading: false, error: result?.error });
    } catch (error) {
      setDiff({ rawDiff: '', loading: false, error: messageOf(error) });
    }
  }

  return (
    <>
      <Section name="inputs" title={t('Inputs')}>
        <h6>{t('Brief')}</h6>
        <Reading of={mission} words={words} empty={!brief}><Prose text={brief ?? ''} /></Reading>
        <dl>
          <Fact label={t('Received from')}>
            {upstream
              ? <><Link to={`/missions/${encodeURIComponent(upstream.missionId)}#flow`} data-i18n-skip="true">{words.employee(upstream)}</Link>{upstream.submissionSummary ? <Prose text={upstream.submissionSummary} className="mflow-quote" /> : null}</>
              : t('The request')}
          </Fact>
          {upstream && (
            <Fact label={t('Handoff')}>
              <Reading of={received} words={words} empty={!upstreamHandoff}>
                {upstreamHandoff && [
                  upstreamHandoff.verdict ? <span key="v" data-i18n-skip="true">{upstreamHandoff.verdict}</span> : null,
                  upstreamHandoff.commitHash ? <code key="c">{upstreamHandoff.commitHash.slice(0, 7)}</code> : null,
                  upstreamHandoff.findings.length > 0 ? <span key="f">{t('{count, plural, one {# finding} other {# findings}}', { count: upstreamHandoff.findings.length })}</span> : null,
                  upstreamHandoff.requiredActions.length > 0 ? <span key="r">{t('{count, plural, one {# required action} other {# required actions}}', { count: upstreamHandoff.requiredActions.length })}</span> : null,
                  <span key="t" className="text-dim">{formatDateTime(upstreamHandoff.createdUtc)}</span>,
                ].filter(Boolean).flatMap((part, index) => (index > 0 ? [<span key={`s${index}`} aria-hidden="true">, </span>, part] : [part]))}
              </Reading>
            </Fact>
          )}
          <Fact label={t('Playbooks')}>
            <Reading of={mission} words={words} empty={false}>
              {playbooks.length === 0 ? t('None') : playbooks.map((playbook, index) => <span key={`${playbook.fileName}${index}`} className="mflow-chip" title={playbook.description ?? undefined} data-i18n-skip="true">{playbook.fileName}</span>)}
            </Reading>
          </Fact>
        </dl>
        <button type="button" className="btn btn-sm" onClick={() => void openText(t('Mission Instructions'), true, async () => (await getMissionInstructions(id)).content)}>{t('Instructions')}</button>
      </Section>

      <Section name="output" title={t('Output')}>
        <Reading of={submissions} words={words} empty={!summary}><Prose text={summary ?? ''} /></Reading>
        <dl>
          <Fact label={t('Commit')}>{details.commit ? <code data-i18n-skip="true">{details.commit.slice(0, 12)}</code> : unknown}</Fact>
          <Fact label={t('Change')}>{isLast && stage.diff ? <>{t('{count, plural, one {# file} other {# files}}', { count: stage.diff.files })} <span className="mflow-add">+{stage.diff.added}</span> <span className="mflow-remove">{'\u2212'}{stage.diff.removed}</span></> : unknown}</Fact>
          <Fact label={t('Artifacts')}>
            {stage.artifactCount === 0 ? t('None') : <Reading of={artifacts} words={words} empty={!artifacts.data?.objects.length}>
              {artifacts.data?.objects.map((artifact) => <Link key={artifact.id} className="mflow-chip" to={`/missions/${encodeURIComponent(id)}`} data-i18n-skip="true">{artifact.name}</Link>)}
            </Reading>}
          </Fact>
        </dl>
        <button type="button" className="btn btn-sm" onClick={() => void openDiff()}>{t('Diff')}</button>
      </Section>

      <Section name="telemetry" title={t('Telemetry')}>
        <dl>
          <Fact label={t('Started')}>{run.startedUtc ? formatDateTime(run.startedUtc) : unknown}</Fact>
          <Fact label={t('Ended')}>{run.endedUtc ? formatDateTime(run.endedUtc) : unknown}</Fact>
          <Fact label={t('Time')}>{words.duration(words.runTime(stage, run))}</Fact>
          <Fact label={t('Waits')}><Reading of={waits} words={words} empty={!waited || waited.byGate.length === 0}>{waited && waitBreakdown(waited, t)}</Reading></Fact>
          <Fact label={t('Runs')}>{stage.runCount}{stage.tierUpCount > 0 ? `, ${t('{count, plural, one {# tier-up} other {# tier-ups}}', { count: stage.tierUpCount })}` : ''}</Fact>
          <Fact label={t('Tokens in')}>{run.usage ? `${run.usage.estimated ? '~' : ''}${formatTokens(run.usage.inputTokens)}` : unknown}{run.usage && run.usage.cachedTokens > 0 ? ` (${t('{{tokens}} from cache', { tokens: formatTokens(run.usage.cachedTokens) })})` : ''}</Fact>
          <Fact label={t('Tokens out')}>{run.usage ? `${run.usage.estimated ? '~' : ''}${formatTokens(run.usage.outputTokens)}` : unknown}</Fact>
          <Fact label={t('Cost')}>{words.cost(run.usage) || unknown}</Fact>
          <Fact label={t('Captain')}><span data-i18n-skip={run.captainId ? 'true' : undefined}>{run.captainName ?? run.captainId ?? unknown}</span></Fact>
          <Fact label={t('Model')}><span data-i18n-skip={run.model ? 'true' : undefined}>{run.model ?? unknown}{run.runtime ? ` (${run.runtime})` : ''}</span></Fact>
        </dl>
        <button type="button" className="btn btn-sm" onClick={() => void openText(t('Log'), false, async () => (await getMissionLog(id, LOG_LINES)).log)}>{t('Log')}</button>
      </Section>

      <Section name="result" title={t('Result')}>
        <dl>
          <Fact label={t('Verdict')}><span data-i18n-skip={verdict ? 'true' : undefined}>{verdict ?? unknown}</span></Fact>
          {reason && <Fact label={t('Failure reason')}><span className="mflow-panel-error" data-i18n-skip="true">{reason}</span></Fact>}
          <Fact label={t('Checks')}>
            <Reading of={handoffs} words={words} empty={checks.length === 0}>
              {checks.map((check, index) => <span key={index} className="mflow-check">{t(FLOW_CHECK_TEXT[check.status])}{check.failedCommand ? <code>{check.failedCommand}</code> : null}</span>)}
            </Reading>
          </Fact>
          <Fact label={t('Findings')}><Reading of={submissions.data || !handoffs.data ? submissions : handoffs} words={words} empty={findings.length === 0}><Findings findings={findings} words={words} /></Reading></Fact>
          {isLast && stage.blackBoxEntryId && <Fact label={t('Black box')}><Link to={`/blackbox/${encodeURIComponent(stage.blackBoxEntryId)}`}>{t('Open the failure record')}</Link></Fact>}
        </dl>
      </Section>

      {/* At the top of the page, not inside the step dialog: there they join the dialog stack, so Escape closes only them. */}
      {createPortal(<>
        <LogViewer open={!!text} title={text?.title ?? ''} content={text?.content ?? ''} markdown={text?.markdown} completed onClose={() => setText(null)} />
        <DiffViewer open={!!diff} title={t('Diff: {{title}}', { title: stage.title })} rawDiff={diff?.rawDiff ?? ''} loading={diff?.loading} error={diff?.error} onClose={() => setDiff(null)} />
      </>, document.body)}
    </>
  );
}

/** The voyage that a request or a result stands for. */
export interface FlowPanelVoyage {
  lanes: readonly VoyageLane[];
  completedUtc: string | null;
}

/** Every mission of a voyage with how it ended and the way to its own flow. */
function MissionList({ voyage, words, whole }: { voyage: FlowPanelVoyage; words: FlowWords; whole?: boolean }) {
  const { t, unknown } = words;
  if (voyage.lanes.length === 0) return <p>{unknown}</p>;
  return (
    <ul className="mflow-missions">
      {voyage.lanes.map((lane) => {
        const { commit, prUrl, reason } = flowOutcome(lane.flow);
        return (
          <li key={lane.id} className={`tone-${lane.tone}`}>
            <Link to={`/missions/${encodeURIComponent(lane.id)}#flow`} data-i18n-skip="true">{lane.title}</Link>
            <span className="mflow-status"><FlowIcon tone={lane.tone} />{t(lane.status)}</span>
            {whole && commit && <code data-i18n-skip="true">{commit.slice(0, 7)}</code>}
            {whole && prUrl && <a href={prUrl} target="_blank" rel="noopener noreferrer">{t('Pull request')}</a>}
            {whole && lane.state === 'failed' && reason && <span className="mflow-panel-error" data-i18n-skip="true">{reason.split('\n', 1)[0]}</span>}
          </li>
        );
      })}
    </ul>
  );
}

/** What became of a voyage: every mission's end, and the numbers of all of them. */
function VoyageResultSections({ flow, graph, stats, words, voyage }: { flow: MissionFlow; graph: FlowGraph; stats: FlowStats; words: FlowWords; voyage: FlowPanelVoyage }) {
  const { t, unknown } = words;
  const { formatDateTime } = useLocale();
  const node = graph.nodes.find((candidate) => candidate.kind === 'result');
  const { missions } = graph.outcome;
  return (
    <>
      <Section name="inputs" title={t('Inputs')}><h6>{t('Brief')}</h6><Prose text={flow.request.brief ?? unknown} /></Section>
      <Section name="output" title={t('Output')}><MissionList voyage={voyage} words={words} whole /></Section>
      <Section name="telemetry" title={t('Telemetry')}>
        <dl>
          <Fact label={t('Asked')}>{formatDateTime(flow.request.createdUtc)}</Fact>
          <Fact label={t('Ended')}>{voyage.completedUtc ? formatDateTime(voyage.completedUtc) : unknown}</Fact>
          <Fact label={t('Elapsed')}>{words.duration(stats.elapsedMs)}</Fact>
          <Fact label={t('Working')}>{words.duration(stats.workingMs)}</Fact>
        </dl>
      </Section>
      <Section name="result" title={t('Result')}>
        <p><strong>{node ? t(node.status) : unknown}</strong></p>
        {missions && <p>{t('{{done}} of {{total}} missions done', missions)}</p>}
      </Section>
    </>
  );
}

function RequestSections({ flow, words, voyage }: { flow: MissionFlow; words: FlowWords; voyage?: FlowPanelVoyage }) {
  const { t, unknown } = words;
  const { formatDateTime } = useLocale();
  const { request } = flow;
  const first = flow.stages[0];
  const whole = useLoaded(first && request.briefLength > (request.brief?.length ?? 0) ? first.missionId : null, () => getMission(first.missionId));
  return (
    <>
      <Section name="inputs" title={t('Inputs')}>
        <dl>
          <Fact label={t('Asked by')}><span data-i18n-skip="true">{words.asker(request)}</span></Fact>
          {request.lineageId && <Fact label={t('Lineage')}><Link to={`/lineages/${encodeURIComponent(request.lineageId)}`}>{t('Open everything this request started')}</Link></Fact>}
          {flow.voyageId && <Fact label={t('Voyage')}><Link to={`/voyages/${encodeURIComponent(flow.voyageId)}`} data-i18n-skip="true">{flow.voyageTitle ?? flow.voyageId}</Link></Fact>}
        </dl>
      </Section>
      <Section name="output" title={t('Output')}>
        <h6>{t('Brief')}</h6>
        <Prose text={whole.data?.description ?? request.brief ?? unknown} />
        {whole.error && <span className="mflow-panel-error">{t('Could not be read: {{message}}', { message: whole.error })}</span>}
      </Section>
      <Section name="telemetry" title={t('Telemetry')}>
        <dl><Fact label={t('Asked')}>{formatDateTime(request.createdUtc)}</Fact><Fact label={t('Stages')}>{flow.stages.length}</Fact></dl>
      </Section>
      <Section name="result" title={t('Result')}>{voyage ? <MissionList voyage={voyage} words={words} /> : <p>{first ? t('Handed to {{name}}', { name: words.employee(first) }) : unknown}</p>}</Section>
    </>
  );
}

function ResultSections({ flow, graph, stats, words }: { flow: MissionFlow; graph: FlowGraph; stats: FlowStats; words: FlowWords }) {
  const { t, unknown } = words;
  const { formatDateTime } = useLocale();
  const { stage, commit, prUrl, reason } = graph.outcome;
  const node = graph.nodes.find((candidate) => candidate.kind === 'result');
  return (
    <>
      <Section name="inputs" title={t('Inputs')}>
        <dl><Fact label={t('Received from')}>{stage ? <Link to={`/missions/${encodeURIComponent(stage.missionId)}#flow`} data-i18n-skip="true">{words.employee(stage)}</Link> : unknown}</Fact></dl>
      </Section>
      <Section name="output" title={t('Output')}>
        <dl>
          <Fact label={t('Commit')}>{commit ? <code data-i18n-skip="true">{commit}</code> : unknown}</Fact>
          <Fact label={t('Branch')}><span data-i18n-skip={stage?.branchName ? 'true' : undefined}>{stage?.branchName ?? unknown}</span></Fact>
          {prUrl && <Fact label={t('Pull request')}><a href={prUrl} target="_blank" rel="noopener noreferrer" data-i18n-skip="true">{prUrl}</a></Fact>}
          <Fact label={t('Change')}>{stats.diff ? <>{t('{count, plural, one {# file} other {# files}}', { count: stats.diff.files })} <span className="mflow-add">+{stats.diff.added}</span> <span className="mflow-remove">{'\u2212'}{stats.diff.removed}</span></> : unknown}</Fact>
        </dl>
      </Section>
      <Section name="telemetry" title={t('Telemetry')}>
        <dl>
          <Fact label={t('Asked')}>{formatDateTime(flow.request.createdUtc)}</Fact>
          <Fact label={t('Ended')}>{stage?.completedUtc ? formatDateTime(stage.completedUtc) : unknown}</Fact>
          <Fact label={t('Elapsed')}>{words.duration(stats.elapsedMs)}</Fact>
          <Fact label={t('Working')}>{words.duration(stats.workingMs)}</Fact>
        </dl>
      </Section>
      <Section name="result" title={t('Result')}>
        <p><strong>{node ? t(node.status) : unknown}</strong></p>
        {reason && <p data-i18n-skip={stage?.failureReason === reason ? 'true' : undefined}>{stage?.failureReason === reason ? reason : t(reason)}</p>}
        {stage?.blackBoxEntryId && <Link to={`/blackbox/${encodeURIComponent(stage.blackBoxEntryId)}`}>{t('Open the failure record')}</Link>}
      </Section>
    </>
  );
}

interface FlowPanelProps {
  flow: MissionFlow;
  graph: FlowGraph;
  stats: FlowStats;
  node: FlowNode;
  /** Set when a handover is selected; the dialog then shows the step that handed it over. */
  edge: FlowEdge | null;
  words: FlowWords;
  now: number;
  onClose: () => void;
  /** Set on a voyage page: the request and the result are then those of the voyage. */
  voyage?: FlowPanelVoyage;
}

/** What is behind a node or an edge: inputs, output, telemetry and result, in a dialog that takes most of the window. */
export default function FlowPanel({ flow, graph, stats, node, edge, words, now, onClose, voyage }: FlowPanelProps) {
  const { t } = words;
  const target = edge ? graph.nodes.find((candidate) => candidate.id === edge.to) : null;
  const count = edge ? words.count(edge) : null;
  const duty = node.stage ? words.dutyOf(node.stage) : null;
  const name = words.title(node, flow);
  const title = edge && target ? t('{{from}} to {{to}}', { from: name, to: words.title(target, flow) }) : name;
  const subtitle = edge ? [words.cargo(edge), edge.detail, count].filter(Boolean).join(', ') : [duty !== name ? duty : null, node.kind === 'request' ? null : t(node.status), words.attempts(node)].filter(Boolean).join(', ');
  return (
    <DialogShell open title={title} subtitle={subtitle || undefined} onClose={onClose} className="mflow-panel mflow-modal">
      {node.stage && <p className="mflow-modal-link"><Link to={`/missions/${encodeURIComponent(node.stage.missionId)}`}>{t('Open the mission page of this stage')}</Link></p>}
      <div className="mflow-modal-grid">
        {node.kind === 'request' && <RequestSections flow={flow} words={words} voyage={voyage} />}
        {node.kind === 'result' && (voyage
          ? <VoyageResultSections flow={flow} graph={graph} stats={stats} words={words} voyage={voyage} />
          : <ResultSections flow={flow} graph={graph} stats={stats} words={words} />)}
        {node.stage && node.run && <RunSections key={node.id} flow={flow} stage={node.stage} run={node.run} words={words} now={now} />}
      </div>
    </DialogShell>
  );
}
