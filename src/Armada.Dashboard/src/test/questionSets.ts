import type { ConversationMessage, ConversationQuestion, ConversationQuestionSet } from 'armada-ai-client/types/models';

/** Question sets for the tests of the question card. */
export const DATABASE: ConversationQuestion = {
  question: 'Which database?', kind: 'SingleChoice', header: 'Storage', recommendation: 2,
  options: [{ label: 'SQLite' }, { label: 'PostgreSQL', detail: 'For several Admirals' }],
};
export const PLATFORMS: ConversationQuestion = { question: 'Which platforms?', kind: 'MultiChoice', options: [{ label: 'Linux' }, { label: 'macOS' }, { label: 'Windows' }] };
export const SHIP: ConversationQuestion = { question: 'Ship today?', kind: 'YesNo', options: [], recommendation: 1 };
export const NAME: ConversationQuestion = { question: 'What is it called?', kind: 'OpenText', options: [] };

export function questionSet(questions: ConversationQuestion[] = [DATABASE], extra: Partial<ConversationQuestionSet> = {}): ConversationQuestionSet {
  return { id: 'cqs_1', conversationId: 'ath_1', messageId: 'amg_9', employeeId: 'emp_1', state: 'Open', questions, answers: [], createdUtc: '2026-12-29T12:00:00Z', ...extra };
}

export function questionMessage(set: ConversationQuestionSet = questionSet(), extra: Partial<ConversationMessage> = {}): ConversationMessage {
  return { id: set.messageId, conversationId: set.conversationId, sequence: 9, role: 'Assistant', kind: 'Question', contentText: '1. Which database?', questionSet: set, ...extra };
}
