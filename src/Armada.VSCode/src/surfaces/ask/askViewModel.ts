/*
 * What the chat with an executive shows, built from the dashboard's conversation state (@dashboard/lib/askConversation, the
 * same reducer the dashboard's Ask page runs): messages with their Markdown rendered, tool calls, action proposals and
 * CLI permission requests awaiting a decision, and the reply being streamed. Pure, for tests.
 */

import { chatSourceLine } from '@dashboard/lib/chatAccount';
import { cliRequestForMessage, ConversationState, proposalForMessage, questionSetForMessage } from '@dashboard/lib/askConversation';
import { messageWriter } from '@dashboard/lib/askThreads';
import { toolCallsToEvents } from '@dashboard/lib/askFormat';
import { proposalRuleText, whoCanAnswerText, whyYouText } from '@dashboard/lib/approvals';
import type { ToolEvent } from '@dashboard/lib/toolEvents';
import type { ConversationMessage, CaptainChatMetrics } from 'armada-ai-client/types/models';
import { activeLocale, t, tf, TemplateParams } from '../../i18n';
import { humanize } from '../ops/presentation';
import { renderMarkdown } from './markdown';
import { QuestionsProgress, questionsView, QuestionsView } from './questionAnswers';
import { fixed } from '@dashboard/lib/numbers';

/** A tool call chip. */
export interface ToolChip {
  name: string;
  status: 'running' | 'success' | 'failed';
  detail: string;
}

/** A decision card (action proposal or CLI permission request). */
export interface DecisionCard {
  kind: 'proposal' | 'cli';
  id: string;
  title: string;
  detail: string;
  status: string;
  pending: boolean;
  /** Pending requests: who asks, what it recommends, why it needs you and why you are asked. */
  asker?: string;
  facts?: Array<{ label: string; text: string }>;
}

/** Who the chat is with and who looks at it. */
export interface ChatContext {
  /** The executive's name, which its replies show. */
  speaker: string;
  /** The signed-in user, for "why you are asked". */
  userId: string | null;
  /** Names of employees by id, for "who asks". */
  employeeName(id: string | null | undefined): string | null;
  /** Requests of the question cards, by set id. */
  questions?: Record<string, QuestionsProgress>;
}

const NO_CONTEXT: ChatContext = { speaker: 'Armada', userId: null, employeeName: () => null };

function translate(key: string, params?: TemplateParams): string {
  return params ? tf(key, params) : t(key);
}

/** One message as the chat shows it. */
export interface ChatMessage {
  id: string;
  role: 'user' | 'assistant' | 'system';
  kind: string;
  html: string;
  time: string;
  tools: ToolChip[];
  card?: DecisionCard;
  /** The questions an executive asks, in place of the text that lists them. */
  questions?: QuestionsView;
  local: boolean;
  /** Who wrote it, when several people write in the conversation. */
  writer: string | null;
  /** Where it was written, when that was Slack or Teams. */
  source?: string;
  /** Waits for the next answer. */
  queued?: boolean;
  /** The reply's telemetry, one line ("TTFT 1.2s · streaming 8.3s · 1,234 in · 567 out · 58 tok/s"), or empty. */
  metrics: string;
  /** The same telemetry, one item per line, for the tooltip. */
  metricsDetail: string;
}

/** Totals over the conversation's replies. */
export interface ChatTotals {
  replies: number;
  promptTokens: number;
  completionTokens: number;
  cachedTokens: number;
  costUsd: number;
  estimated: boolean;
}

/** Everything the chat webview renders. */
export interface ChatView {
  connected: boolean;
  conversationId: string | null;
  title: string;
  messages: ChatMessage[];
  streaming: { html: string; thinking: string; tools: ToolChip[] } | null;
  turnActive: boolean;
  /** Why the turn cannot start yet, or null. */
  waitDetail: string | null;
  error: string | null;
  hasMore: boolean;
  totals: ChatTotals;
  /** The totals as one line; empty before the first reply. */
  totalsText: string;
  /** What the page says while a reply is on its way ("VP of Product is working"). */
  working: string;
  /** The name its replies show. */
  speaker: string;
}

function chips(tools: ToolEvent[] | null | undefined): ToolChip[] {
  return (tools ?? []).map((tool) => ({ name: tool.name, status: tool.status, detail: [tool.arguments ? tool.arguments.slice(0, 400) : '', tool.result ? `→ ${tool.result.slice(0, 400)}` : ''].filter(Boolean).join('\n') }));
}

function role(message: ConversationMessage): ChatMessage['role'] {
  const value = String(message.role).toLowerCase();
  return value === 'user' ? 'user' : value === 'system' ? 'system' : 'assistant';
}

/** Builds the chat view from the conversation state. */
export function buildChatView(state: ConversationState, connected: boolean, error: string | null, context: ChatContext = NO_CONTEXT): ChatView {
  const messages: ChatMessage[] = state.messages.map((message) => {
    const view: ChatMessage = {
      id: message.id,
      role: role(message),
      kind: String(message.kind),
      html: renderMarkdown(message.contentText ?? ''),
      time: message.createdUtc ? new Date(message.createdUtc).toLocaleTimeString(timeLocale(), { hour: '2-digit', minute: '2-digit' }) : '',
      tools: chips(toolCallsToEvents(message.toolCalls)),
      writer: messageWriter(message, context.userId, t),
      local: message.isLocal === true,
      ...(message.chatSource ? { source: chatSourceLine(message.chatSource, translate) } : {}),
      queued: state.queuedMessageIds.includes(message.id),
      metrics: formatMetrics(message.metrics, message.durationMs, false),
      metricsDetail: formatMetrics(message.metrics, message.durationMs, true),
    };
    const set = view.kind === 'Question' ? questionSetForMessage(state, message) : null;
    if (set) {
      view.html = '';
      view.questions = questionsView(set, context.speaker, context.userId, context.questions?.[set.id]);
    }
    const proposal = proposalForMessage(state, message);
    if (proposal) {
      view.card = {
        kind: 'proposal',
        id: proposal.id,
        title: proposal.summaryText || proposal.toolName,
        detail: [proposal.argumentsText ?? '', proposal.resultText ? tf('Result: {{text}}', { text: proposal.resultText }) : '', proposal.errorText ? tf('Error: {{text}}', { text: proposal.errorText }) : ''].filter(Boolean).join('\n'),
        status: humanize(String(proposal.status)),
        pending: String(proposal.status).toLowerCase() === 'pending',
      };
      if (view.card.pending) {
        const asker = context.employeeName(proposal.employeeId);
        const facts: Array<{ label: string; text: string }> = [];
        if (proposal.reasonText) facts.push({ label: t('What it recommends, in its own words'), text: proposal.reasonText });
        if (proposal.reason) facts.push({ label: t('Why it needs you'), text: proposalRuleText(translate, proposal) });
        const why = whyYouText(translate, proposal.approvers, context.userId);
        if (why) facts.push({ label: t('Why you are asked'), text: why });
        const others = whoCanAnswerText(proposal.approvers, context.userId);
        if (others) facts.push({ label: t('Who can answer'), text: others });
        view.card.asker = asker && !others ? tf('{{name}} asks for your approval', { name: asker }) : t('Approval needed');
        view.card.facts = facts;
      }
    }
    const cli = cliRequestForMessage(state, message);
    if (cli) {
      view.card = {
        kind: 'cli',
        id: cli.id,
        title: `${cli.toolName}${cli.summaryText ? `: ${cli.summaryText}` : ''}`,
        detail: '',
        status: humanize(String(cli.status)),
        pending: String(cli.status).toLowerCase() === 'pending',
      };
    }
    return view;
  });
  const streaming = state.streaming && !state.streaming.finished
    ? { html: renderMarkdown(state.streaming.text), thinking: state.streaming.thinking.slice(-600), tools: chips(state.streaming.tools) }
    : null;
  const totals = totalsOf(state.messages);
  return {
    connected,
    conversationId: state.conversationId,
    title: state.thread?.title || (state.conversationId ? t('Conversation') : t('New conversation')),
    messages,
    streaming,
    turnActive: state.turnActive,
    waitDetail: state.waitDetail,
    error: error ?? state.turnError,
    hasMore: state.hasMore,
    totals,
    totalsText: totalsText(totals),
    working: tf('{{name}} is working', { name: context.speaker }),
    speaker: context.speaker,
  };
}

/** The locale numbers and times are written in: the display language when it is translated, else the system's for times. */
function timeLocale(): string[] {
  return activeLocale() === 'en' ? [] : [activeLocale()];
}

function seconds(ms: number | null | undefined): string {
  if (ms === null || ms === undefined || !Number.isFinite(ms)) return '';
  return ms < 1000 ? `${Math.round(ms)} ms` : `${fixed(ms / 1000, ms < 10000 ? 2 : 1)}s`;
}

function count(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : Math.round(value).toLocaleString(activeLocale() === 'en' ? 'en-US' : activeLocale());
}

/** One line (or, with detail, one item per line) of a reply's telemetry. Empty without metrics. */
export function formatMetrics(metrics: CaptainChatMetrics | null | undefined, durationMs: number | null | undefined, detail: boolean): string {
  if (!metrics && !durationMs) return '';
  const m = metrics ?? ({} as CaptainChatMetrics);
  const est = m.tokensEstimated ? '~' : '';
  // Each part: its short form, its name in the detail, and its value.
  const parts: Array<[short: string, name: string, value: string]> = [];
  const add = (short: string, name: string, value: string): void => {
    if (value) parts.push([short, name, value]);
  };
  add(t('TTFT {{value}}'), t('Time to first token'), seconds(m.timeToFirstTokenMs));
  if (m.timeToFirstTextMs !== undefined && m.timeToFirstTextMs !== null && m.timeToFirstTextMs !== m.timeToFirstTokenMs) add(t('first text {{value}}'), t('Time to first text'), seconds(m.timeToFirstTextMs));
  add(t('streaming {{value}}'), t('Streaming time'), seconds(m.streamingMs));
  add(t('total {{value}}'), t('Total time'), seconds(m.totalMs ?? durationMs ?? null));
  add(t('{{value}} in'), t('Prompt tokens'), count(m.promptTokens) && `${est}${count(m.promptTokens)}`);
  add(t('{{value}} out'), t('Completion tokens'), count(m.completionTokens) && `${est}${count(m.completionTokens)}`);
  add(t('{{value}} cached'), t('Cached tokens'), m.cachedTokens ? count(m.cachedTokens) : '');
  add(t('{{value}} tok/s'), t('Tokens per second'), m.tokensPerSecond ? (Math.round(m.tokensPerSecond * 10) / 10).toString() : '');
  add(t('cost {{value}}'), t('Cost'), m.costUsd ? cost(m.costUsd) : '');
  add(t('tools {{value}}'), t('Tool calls'), m.toolCallCount ? `${m.toolCallCount}${m.toolTimeMs ? ` (${seconds(m.toolTimeMs)})` : ''}` : '');
  if (!detail) return parts.map(([short, , value]) => short.replace('{{value}}', () => value)).join(' · ');
  const lines = parts.map(([, name, value]) => `${name}: ${value}`);
  if (m.tokensEstimated) lines.push(t('Token counts are estimated (~)'));
  return lines.join('\n');
}

function cost(usd: number): string {
  return `$${usd < 0.01 ? fixed(usd, 4) : fixed(usd, 3)}`;
}

/** "This conversation: 4 replies · 2,468 in · 1,134 out", in the display language. */
function totalsText(totals: ChatTotals): string {
  if (!totals.replies) return '';
  const est = totals.estimated ? '~' : '';
  return [
    tf('This conversation: {count, plural, one {# reply} other {# replies}}', { count: totals.replies }),
    tf('{{value}} in', { value: `${est}${count(totals.promptTokens)}` }),
    tf('{{value}} out', { value: `${est}${count(totals.completionTokens)}` }),
    totals.cachedTokens ? tf('{{value}} cached', { value: count(totals.cachedTokens) }) : '',
    totals.costUsd ? cost(totals.costUsd) : '',
  ].filter(Boolean).join(' · ');
}

function totalsOf(messages: ConversationMessage[]): ChatTotals {
  const totals: ChatTotals = { replies: 0, promptTokens: 0, completionTokens: 0, cachedTokens: 0, costUsd: 0, estimated: false };
  for (const message of messages) {
    const m = message.metrics;
    if (!m) continue;
    totals.replies++;
    totals.promptTokens += m.promptTokens ?? 0;
    totals.completionTokens += m.completionTokens ?? 0;
    totals.cachedTokens += m.cachedTokens ?? 0;
    totals.costUsd += m.costUsd ?? 0;
    totals.estimated = totals.estimated || m.tokensEstimated === true;
  }
  return totals;
}
