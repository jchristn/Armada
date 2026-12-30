import { answerConversationQuestions, configureClient, dismissConversationQuestions } from 'armada-ai-client';
import { DATABASE, questionMessage, questionSet } from '../test/questionSets';
import { answersOf, isQuestionClosedError, readQuestionSet } from './conversationQuestions';

/** The card's requests through the real client, with the bodies the Admiral sends: only fetch is replaced. */
const sent: { method: string; url: string; body: unknown }[] = [];
let reply: { status: number; body: unknown };

beforeEach(() => {
  sent.length = 0;
  configureClient({ checkContract: false });
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    sent.push({ method: init?.method ?? 'GET', url: String(url), body: init?.body ? JSON.parse(String(init.body)) : null });
    return new Response(JSON.stringify(reply.body), { status: reply.status, headers: { 'Content-Type': 'application/json' } });
  }));
});
afterEach(() => { vi.unstubAllGlobals(); configureClient({ checkContract: true }); });

const caught = (request: Promise<unknown>) => request.then(() => { throw new Error('was not refused'); }, (err: unknown) => err);

describe('questions on the wire', () => {
  it('sends the filled in drafts as the documented request, without a text where none was written', async () => {
    reply = { status: 200, body: { QuestionSet: { Id: 'cqs_1', State: 'Answered', Answers: [{ Question: 1, Choices: [2], Text: null }] }, MessageId: 'amg_10', TurnId: null, QueuePosition: 1 } };
    const result = await answerConversationQuestions('ath_1', 'cqs_1', answersOf([{ choices: [2], text: '  ' }, { choices: [], text: ' own ' }]));
    expect(sent).toHaveLength(1);
    expect(sent[0]).toMatchObject({ method: 'POST', body: { Answers: [{ Question: 1, Choices: [2] }, { Question: 2, Choices: [], Text: 'own' }] } });
    expect(sent[0].url).toMatch(/\/api\/v1\/conversations\/ath_1\/questions\/cqs_1\/answer$/);
    expect(result).toMatchObject({ questionSet: { id: 'cqs_1', state: 'Answered', answers: [{ question: 1, choices: [2] }] }, queuePosition: 1 });
  });

  it.each([['answer', () => answerConversationQuestions('ath_1', 'cqs_1', [])], ['dismiss', () => dismissConversationQuestions('ath_1', 'cqs_1')]])('knows the 409 of closed questions from its body: %s', async (_act, request) => {
    reply = { status: 409, body: { Error: 'Conflict', Message: 'These questions were answered.', Data: { Code: 'QuestionClosed' } } };
    expect(isQuestionClosedError(await caught(request()))).toBe(true);
    reply = { status: 409, body: { Error: 'Conflict', Message: 'The executive is retired.', Data: null } };
    expect(isQuestionClosedError(await caught(request()))).toBe(false);
    expect(sent.map((call) => call.url.split('/').pop())).toEqual([_act, _act]);
  });

  it('reads the closed set with the message that shows it', async () => {
    reply = { status: 200, body: { Messages: [{ Id: 'amg_9', Sequence: 9, Kind: 'Question', QuestionSet: { Id: 'cqs_1', State: 'Answered', ClosedByUserId: 'usr_2', Questions: [{ Question: DATABASE.question, Kind: 'SingleChoice', Options: [] }], Answers: [{ Question: 1, Choices: [1], Text: 'theirs' }] } }], HasMore: true } };
    const closed = await readQuestionSet(questionMessage(questionSet()), 'cqs_1');
    expect(closed).toMatchObject({ state: 'Answered', closedByUserId: 'usr_2', answers: [{ choices: [1], text: 'theirs' }] });
  });
});
