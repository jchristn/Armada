import type { Captain, ConversationMessagePage, Vessel } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/** Pure parts of the setup wizard's last step, where the built-in executive answers a first question. Shared with mobile. */

/**
 * Agents that can host an executive: Armada can connect them to its tools for one conversation and hold what they want
 * to do until a person approves. The same list as CaptainThreadMcpPlanner.SupportsApprovalGating; Tui.System.Setup compares them.
 */
export const EXECUTIVE_RUNTIMES: readonly string[] = ['ClaudeCode', 'Codex', 'Gemini', 'Cursor', 'Mux', 'OpenCode', 'Pi', 'ApiEndpoint'];

export function canHostExecutive(captain: Pick<Captain, 'runtime'>): boolean {
  return EXECUTIVE_RUNTIMES.includes(captain.runtime);
}

/** Captains the wizard offers: idle and switched on, those that can host an executive first. */
export function setupCaptains(captains: Captain[]): Captain[] {
  const idle = captains.filter((captain) => String(captain.state || '').toLowerCase() === 'idle' && captain.active !== false);
  return [...idle.filter(canHostExecutive), ...idle.filter((captain) => !canHostExecutive(captain))];
}

/** The captain a new conversation starts with when the person has chosen none: one that can act for an executive, an idle one first, a quarantined one last. */
export function conversationCaptain(captains: Captain[]): Captain | undefined {
  const hosts = captains.filter((captain) => canHostExecutive(captain) && captain.active !== false);
  const state = (captain: Captain) => String(captain.state || '').toLowerCase();
  return hosts.find((captain) => state(captain) === 'idle') ?? hosts.find((captain) => state(captain) !== 'quarantined') ?? hosts[0] ?? captains[0];
}

/** A captain in the wizard's picker. */
export function setupCaptainLabel(captain: Captain, t: Translate): string {
  const facts = `${captain.name} (${captain.runtime}, ${t(String(captain.state))})`;
  return canHostExecutive(captain) ? facts : `${facts} - ${t('Missions only')}`;
}

/** Why a captain cannot be the one a person talks to. */
export function cannotHostText(captain: Pick<Captain, 'name' | 'runtime'>, t: Translate): string {
  return t('{{captain}} runs on {{runtime}}, which can work on missions but cannot answer your questions here: Armada has no way to make it ask you before it acts. Choose another captain, or create a new one.', { captain: captain.name, runtime: captain.runtime });
}

/** The suggested question. It names the repository's address, without any password in it, so that the agent finds it. */
export function firstQuestion(vessel: Pick<Vessel, 'name' | 'repoUrl'>, t: Translate): string {
  const address = (vessel.repoUrl ?? '').replace(/\/\/[^/@]*@/, '//');
  const name = address ? `${vessel.name} (${address})` : vessel.name;
  return t('Look at the vessel {{vessel}}. What is it, and what would you improve first? Answer in a few short sentences and do not change anything.', { vessel: name });
}

/** The suggested question when the person chose No Repository Yet: one the executive can answer without a repository. */
export function firstQuestionWithoutRepository(t: Translate): string {
  return t('I have no repository in Armada yet. What can you do for me, and what should I set up first? Answer in a few short sentences and do not change anything.');
}

export type FirstReply = { state: 'answered' | 'failed'; text: string } | null;

/** The reply to the message `messageId`, or null while there is none. Cards and progress notes are no reply. */
export function readFirstReply(page: ConversationMessagePage, messageId: string): FirstReply {
  const question = page.messages.find((message) => message.id === messageId);
  if (!question) return null;
  const later = page.messages.filter((message) => message.sequence > question.sequence).sort((a, b) => a.sequence - b.sequence);
  for (const message of later) {
    const text = (message.contentText ?? '').trim();
    if (message.kind === 'Error') return { state: 'failed', text };
    if (message.role === 'Assistant' && message.kind === 'Text' && text) return { state: 'answered', text };
  }

  return null;
}
