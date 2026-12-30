import { forwardRef, useEffect, useImperativeHandle, useLayoutEffect, useRef, useState, type ReactNode } from 'react';
import type { Proposal, ConversationMessage, TrackedWork, TrackedWorkSnapshot, CliPermissionRequest, CliPermissionResolution, ConversationQuestionAnswerResult, ConversationQuestionSet } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import Markdown from '../shared/Markdown';
import ChatToolChips from '../shared/ChatToolChips';
import AskMessageView from './AskMessageView';
import AskWorkCard from './AskWorkCard';
import { awaitsReply, cliRequestForMessage, proposalForMessage, questionSetForMessage, showsTurnError, workCardHosts, type StreamingTurn } from '../../lib/askConversation';
import { messageWriter } from '../../lib/askThreads';
import { permissionDeniedExplanation } from '../../lib/cliPermissions';

export interface AskMessageListHandle {
  /** Scroll the live card for a tracked item into view; false when it is not rendered. */
  scrollToWork: (workId: string) => boolean;
  /** Scroll to the card of a question set and go on there with the keyboard; false when it is not rendered. */
  scrollToQuestions: (setId: string) => boolean;
  scrollToBottom: () => void;
}

interface AskMessageListProps {
  messages: ConversationMessage[];
  proposals: Record<string, Proposal>;
  trackedWork: TrackedWork[];
  snapshots: Record<string, TrackedWorkSnapshot>;
  hasMore: boolean;
  loadingOlder: boolean;
  onLoadOlder: () => void;
  streaming: StreamingTurn | null;
  turnActive: boolean;
  /** Messages that wait for the next answer. */
  queuedMessageIds?: string[];
  /** The turn cannot start yet. The page says why above the message box, so nothing is said here. */
  waiting?: boolean;
  /** Rotating "waiting" message while the captain has not produced text yet. */
  waitingText: string;
  captainName: string | null;
  /** The employee the conversation is with. */
  speakerName?: string | null;
  captainNames: Record<string, string>;
  /** The signed-in person, to tell their messages from the others' in a shared conversation. */
  me?: string | null;
  onProposalDecided: (proposal: Proposal | null) => void;
  highlightedWorkId: string | null;
  emptyState: ReactNode;
  turnError: string | null;
  /** Latest CLI permission requests of this thread, by id. */
  cliPermissions?: Record<string, CliPermissionRequest>;
  onCliDecided?: (request: CliPermissionRequest) => void;
  /** Latest question sets of this conversation, by id. */
  questionSets?: Record<string, ConversationQuestionSet>;
  onQuestionsChanged?: (set: ConversationQuestionSet, result?: ConversationQuestionAnswerResult) => void;
  /** The thread's resolved CLI tool permission policy (explains refused tool calls). */
  cliResolution?: CliPermissionResolution | null;
}

const LOAD_OLDER_THRESHOLD_PX = 80;

/**
 * The scrolling transcript. Follows new content while the reader is at the bottom, loads older pages when the
 * reader scrolls to the top (keeping their place), and hosts each tracked item's live card on the message
 * that started it.
 */
const AskMessageList = forwardRef<AskMessageListHandle, AskMessageListProps>(function AskMessageList(props, ref) {
  const {
    messages, proposals, trackedWork, snapshots, hasMore, loadingOlder, onLoadOlder, streaming, turnActive, waitingText,
    captainName, speakerName, captainNames, me, onProposalDecided, highlightedWorkId, emptyState, turnError,
    cliPermissions, onCliDecided, cliResolution, queuedMessageIds, waiting, questionSets, onQuestionsChanged,
  } = props;
  const { t } = useLocale();
  const deniedNote = permissionDeniedExplanation(t, cliResolution);
  const cliState = { cliPermissions: cliPermissions ?? {} };
  const scrollRef = useRef<HTMLDivElement>(null);
  const stickRef = useRef(true);
  const prependRef = useRef<{ height: number; top: number; firstSeq: number | null } | null>(null);
  const hostsRef = useRef<Record<string, string>>({});
  const highlightTimerRef = useRef<number | null>(null);
  // The card that was scrolled to, by the id of its work or question set.
  const [revealedId, setRevealedId] = useState<string | null>(null);

  // A card stays on the message that first hosted it while that message is loaded, so loading older messages
  // (which can contain the message that started the work) does not move a card out from under the reader.
  const hosts = workCardHosts(messages);
  const loadedIds = new Set(messages.map((m) => m.id));
  for (const [workId, messageId] of Object.entries(hostsRef.current)) {
    if (loadedIds.has(messageId)) hosts[workId] = messageId;
  }
  hostsRef.current = hosts;
  // A proposal shown as a confirm card on its ActionProposal message is not repeated on the ActionResult.
  const proposalHosts = new Set(
    messages.filter((m) => m.kind === 'ActionProposal').map((m) => m.proposalId ?? m.proposal?.id).filter((id): id is string => !!id),
  );
  const workById = new Map(trackedWork.map((w) => [w.id, w]));
  const firstSeq = messages.length > 0 ? messages[0].sequence : null;

  useEffect(() => () => {
    if (highlightTimerRef.current !== null) window.clearTimeout(highlightTimerRef.current);
  }, []);

  /** Scroll a tracked item's live card into view and flash it; false when the card is not rendered. */
  function revealWork(workId: string): boolean {
    return reveal(document.getElementById(`ask-work-${workId}`), workId);
  }

  function revealQuestions(setId: string): boolean {
    const el = document.getElementById(`ask-question-${setId}`);
    if (!reveal(el, setId)) return false;
    el?.focus({ preventScroll: true });
    return true;
  }

  function reveal(el: HTMLElement | null, id: string): boolean {
    const container = scrollRef.current;
    if (!container || !el) return false;
    const offset = el.getBoundingClientRect().top - container.getBoundingClientRect().top;
    stickRef.current = false;
    container.scrollTop += offset - 24;
    setRevealedId(id);
    if (highlightTimerRef.current !== null) window.clearTimeout(highlightTimerRef.current);
    highlightTimerRef.current = window.setTimeout(() => {
      highlightTimerRef.current = null;
      setRevealedId((current) => (current === id ? null : current));
    }, 2000);
    return true;
  }

  useImperativeHandle(ref, () => ({
    scrollToWork: revealWork,
    scrollToQuestions: revealQuestions,
    scrollToBottom: () => {
      const container = scrollRef.current;
      if (!container) return;
      stickRef.current = true;
      container.scrollTop = container.scrollHeight;
    },
  }), []);

  // Follow new content (messages, streamed text, card growth) only while the reader is at the bottom.
  useEffect(() => {
    const el = scrollRef.current;
    if (!el) return undefined;
    // Whoever fills in a question card stays where they are, also when a message arrives or the card itself changes.
    const pin = () => { if (stickRef.current && !document.activeElement?.closest('.ask-question-form')) el.scrollTop = el.scrollHeight; };
    pin();
    if (typeof MutationObserver === 'undefined') return undefined;
    const observer = new MutationObserver(pin);
    observer.observe(el, { childList: true, subtree: true, characterData: true });
    // The notice above the message box takes height from the transcript.
    const resize = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(pin);
    resize?.observe(el);
    return () => { observer.disconnect(); resize?.disconnect(); };
  }, []);

  // After older messages are prepended, keep the reader on the message they were looking at.
  useLayoutEffect(() => {
    const el = scrollRef.current;
    const saved = prependRef.current;
    if (!el || !saved || saved.firstSeq === firstSeq) return;
    el.scrollTop = saved.top + (el.scrollHeight - saved.height);
    prependRef.current = null;
  }, [firstSeq]);

  function onScroll() {
    const el = scrollRef.current;
    if (!el) return;
    stickRef.current = el.scrollHeight - el.scrollTop - el.clientHeight < 140;
    if (el.scrollTop < LOAD_OLDER_THRESHOLD_PX && hasMore && !loadingOlder) requestOlder();
  }

  function requestOlder() {
    const el = scrollRef.current;
    if (el) prependRef.current = { height: el.scrollHeight, top: el.scrollTop, firstSeq };
    onLoadOlder();
  }

  function cardFor(message: ConversationMessage): ReactNode {
    const workId = message.trackedWorkId ?? message.trackedWork?.id ?? null;
    if (!workId || hosts[workId] !== message.id) return null;
    const work = workById.get(workId) ?? message.trackedWork ?? null;
    return <AskWorkCard work={work} snapshot={snapshots[workId] ?? work?.snapshot ?? null} highlighted={highlightedWorkId === workId || revealedId === workId} />;
  }

  const showThinking = !waiting && awaitsReply(turnActive, streaming);

  return (
    <div ref={scrollRef} className="ask-transcript" onScroll={onScroll} tabIndex={0} aria-label={t('Conversation messages')}>
      {hasMore && (
        <div className="ask-load-older">
          <button type="button" className="btn btn-sm" onClick={requestOlder} disabled={loadingOlder} title={t('Show older messages in this conversation.')}>
            {loadingOlder ? t('Loading earlier messages...') : t('Load earlier messages')}
          </button>
        </div>
      )}

      {messages.length === 0 && !streaming && !turnActive ? (
        <div className="ask-transcript-empty">{emptyState}</div>
      ) : (
        messages.map((message) => {
          const workId = message.trackedWorkId ?? message.trackedWork?.id ?? null;
          const card = cardFor(message);
          const questionSet = message.kind === 'Question' ? questionSetForMessage({ questionSets: questionSets ?? {} }, message) : null;
          const resolved = proposalForMessage({ proposals }, message);
          const proposal = resolved && message.kind === 'ActionResult' && proposalHosts.has(resolved.id) ? null : resolved;
          return (
            <AskMessageView
              key={message.id}
              message={message}
              queued={!!queuedMessageIds?.includes(message.id)}
              proposal={proposal}
              writer={messageWriter(message, me, t)}
              speakerName={speakerName}
              captainName={(message.captainId && captainNames[message.captainId]) || captainName}
              onProposalDecided={onProposalDecided}
              workCard={card}
              cliRequest={message.kind === 'CliPermission' ? cliRequestForMessage(cliState, message) : null}
              onCliDecided={onCliDecided}
              questionSet={questionSet}
              questionsHighlighted={!!questionSet && revealedId === questionSet.id}
              onQuestionsChanged={onQuestionsChanged}
              me={me}
              permissionDeniedNote={deniedNote}
              onShowWork={workId && !card ? () => { revealWork(workId); } : undefined}
            />
          );
        })
      )}

      {streaming && (streaming.text || streaming.tools.length > 0 || streaming.thinking) && (
        <article className="ask-msg ask-msg-assistant is-streaming" aria-busy={!streaming.finished}>
          <ChatToolChips
            tools={streaming.tools}
            runningLabel={t('running…')}
            argumentsLabel={t('Arguments')}
            resultLabel={t('Result')}
            noDetailsLabel={t('No details available.')}
            permissionDeniedNote={deniedNote}
            permissionDeniedLabel={t('Refused for lack of permission')}
          />
          <div className="ask-bubble ask-bubble-assistant">
            <div className="ask-bubble-head text-dim"><span title={speakerName && captainName ? t('Written by the captain {{name}}.', { name: captainName }) : undefined}>{speakerName || captainName || t('Captain')}</span></div>
            {streaming.thinking && (
              <details className="chat-thinking" open={!streaming.finished}>
                <summary className="text-dim" title={t('Show the reasoning the captain wrote before its reply. Shown because Show thinking is on.')}>{streaming.finished ? t('Thinking') : t('Thinking…')}</summary>
                <div className="ask-thinking-text">{streaming.thinking}</div>
              </details>
            )}
            {streaming.text && <Markdown>{streaming.text}</Markdown>}
          </div>
        </article>
      )}

      {showThinking && <div key={waitingText} className="text-dim ask-thinking ask-waiting" role="status">{waitingText || t('Thinking...')}</div>}
      {showsTurnError(messages, turnError, turnActive) && (
        <div className="ask-msg ask-msg-error" role="alert">
          <div className="ask-msg-error-text">{t('The captain turn failed: {{reason}}', { reason: turnError })}</div>
        </div>
      )}
    </div>
  );
});

export default AskMessageList;
