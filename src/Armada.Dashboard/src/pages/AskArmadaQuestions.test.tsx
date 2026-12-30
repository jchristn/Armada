import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { answerConversationQuestions, ApiError, enumerateConversationMessages, getConversation } from 'armada-ai-client';
import type { ConversationMessage, WebSocketMessage } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { DATABASE, questionMessage, questionSet } from '../test/questionSets';
import AskArmada from './AskArmada';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const none = async () => ({ success: true, totalRecords: 0, objects: [], totalMs: 1 });
  return {
    ...actual,
    enumerateConversations: vi.fn(none), enumerateConversationFolders: vi.fn(async () => { throw new actual.ApiError('Not found', 404, null); }),
    getConversation: vi.fn(), enumerateConversationMessages: vi.fn(), markConversationRead: vi.fn(async () => undefined),
    listCaptains: vi.fn(none), listHarbors: vi.fn(async () => []), getConversationActions: vi.fn(async () => []), getExecutiveReadiness: vi.fn(async () => null),
    enumerateArtifacts: vi.fn(none), answerConversationQuestions: vi.fn(),
  };
});
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en', formatDateTime: (v: string | null | undefined) => v ?? '', formatDate: (v: string | null | undefined) => v ?? '', formatRelativeTime: () => 'recently',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const handlers = new Set<(msg: WebSocketMessage) => void>();
const socket = { connected: true, reconnectCount: 0, subscribe: (handler: (msg: WebSocketMessage) => void) => { handlers.add(handler); return () => handlers.delete(handler); }, send: vi.fn() };
vi.mock('../context/WebSocketContext', () => ({ useWebSocket: () => socket }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1', tenantId: 'ten_1' } } }) }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }), useOptionalNotifications: () => null }));
vi.mock('../components/vessels/import/ImportWizard', () => ({ default: () => null }));

const text = (sequence: number, contentText: string): ConversationMessage => ({ id: `amg_${sequence}`, conversationId: 'ath_1', sequence, role: 'Assistant', kind: 'Text', contentText });
const open = questionSet();
const theirs = questionSet([DATABASE], { state: 'Answered', answers: [{ question: 1, choices: [1] }], closedByUserId: 'usr_2' });
const emit = (type: string, data: unknown) => act(() => { handlers.forEach((handler) => handler({ type, data })); });
const card = () => document.getElementById('ask-question-cqs_1');

function tree(path = '/conversations/ath_1') {
  return <MemoryRouter initialEntries={[path]}><Routes><Route path="/conversations/:conversationId" element={<AskArmada executiveId="emp_1" executiveName="Mira" onExecutive={() => undefined} />} /></Routes></MemoryRouter>;
}
function show(path?: string) {
  return render(tree(path));
}
function serve(messages: ConversationMessage[], openQuestions = messages.find((m) => m.questionSet?.state === 'Open')?.questionSet ?? null) {
  vi.mocked(getConversation).mockResolvedValue({ conversation: { id: 'ath_1', title: 'Release', employeeId: 'emp_1', captainId: null, pinned: false, archived: false }, openQuestions } as never);
  vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages, hasMore: false });
}

beforeEach(() => { localStorage.clear(); sessionStorage.clear(); handlers.clear(); vi.mocked(enumerateConversationMessages).mockReset(); vi.mocked(answerConversationQuestions).mockReset(); });

describe('questions in the open conversation', () => {
  it('appear when they are asked, keep the input while messages arrive, and close when somebody else answers', async () => {
    serve([text(1, 'Hello')]);
    show();
    await screen.findByText('Hello');
    emit('question.asked', { questionSetId: 'cqs_1', conversationId: 'ath_1', messageId: 'amg_9', state: 'Open', questionSet: open });
    emit('conversation.message', { conversationId: 'ath_1', message: questionMessage(open) });
    fireEvent.click(await screen.findByRole('radio', { name: /PostgreSQL/ }));
    expect(screen.getByText('Mira asks: Which database?')).toBeInTheDocument();
    fireEvent.change(screen.getByRole('textbox', { name: /^Other:/ }), { target: { value: 'half a sen' } });
    const radio = screen.getByRole('radio', { name: /PostgreSQL/ });
    emit('conversation.message', { conversationId: 'ath_1', message: text(10, 'The build is done.') });
    emit('conversation.message', { conversationId: 'ath_1', message: questionMessage(open) });
    expect(screen.getByRole('radio', { name: /PostgreSQL/ })).toBe(radio);
    expect(radio).toBeChecked();
    expect(screen.getByRole('textbox', { name: /^Other:/ })).toHaveValue('half a sen');
    emit('question.closed', { questionSetId: 'cqs_1', conversationId: 'ath_1', messageId: 'amg_9', state: 'Answered', questionSet: theirs });
    expect(screen.queryByRole('radio')).not.toBeInTheDocument();
    expect(card()).toHaveTextContent('Somebody else answered these questions.');
    expect(card()).toHaveTextContent('SQLite');
  });

  it('close when the person types a message instead', async () => {
    serve([questionMessage(open)]);
    show();
    await screen.findByRole('radio', { name: /PostgreSQL/ });
    emit('conversation.message', { conversationId: 'ath_1', message: questionMessage(questionSet([DATABASE], { state: 'Superseded', closedByUserId: 'usr_1' })) });
    expect(card()).toHaveTextContent('Superseded');
  });

  it.each([['Answered', theirs, 'Somebody else answered'], ['Dismissed', questionSet([DATABASE], { state: 'Dismissed' }), 'dismissed without an answer']])('are right after a reload: %s', async (_state, set, words) => {
    serve([questionMessage(set)]);
    show();
    await waitFor(() => expect(card()).toHaveTextContent(words));
    expect(screen.queryByRole('radio')).not.toBeInTheDocument();
  });

  it('are still filled in after a reload', async () => {
    serve([questionMessage(open)]);
    const first = show();
    fireEvent.click(await screen.findByRole('radio', { name: /SQLite/ }));
    first.unmount();
    show();
    expect(await screen.findByRole('radio', { name: /SQLite/ })).toBeChecked();
  });

  it('send the answer, which starts a turn', async () => {
    serve([questionMessage(open)]);
    const mine = { ...theirs, closedByUserId: 'usr_1' };
    vi.mocked(answerConversationQuestions).mockResolvedValue({ questionSet: mine, messageId: 'amg_10', turnId: 'trn_1' });
    show();
    fireEvent.click(await screen.findByRole('radio', { name: /SQLite/ }));
    fireEvent.click(screen.getByRole('button', { name: 'Send the answer' }));
    expect(await screen.findByText('You answered these questions.')).toHaveFocus();
    expect(await screen.findByRole('button', { name: 'Stop' })).toBeInTheDocument();
  });

  it('show the first answer after a 409, though the page never heard of it', async () => {
    serve([questionMessage(open)]);
    vi.mocked(answerConversationQuestions).mockRejectedValue(new ApiError('Closed', 409, { code: 'QuestionClosed' }));
    show();
    fireEvent.click(await screen.findByRole('radio', { name: /PostgreSQL/ }));
    serve([questionMessage(theirs)]);
    fireEvent.click(screen.getByRole('button', { name: 'Send the answer' }));
    await waitFor(() => expect(card()).toHaveTextContent('Nothing was sent, because the questions were already closed. Somebody else answered these questions.'));
  });
});

describe('questions beside the rest of the page', () => {
  it('are read as text by a page that got the message without its questions', async () => {
    serve([questionMessage(open, { questionSet: null })], null);
    show();
    expect(await screen.findByText(/Which database\?/)).toBeInTheDocument();
    expect(screen.queryByRole('radio')).not.toBeInTheDocument();
  });

  it('are asked and closed in other conversations without a change here', async () => {
    serve([questionMessage(open)]);
    show();
    await screen.findByRole('radio', { name: /PostgreSQL/ });
    const elsewhere = { ...theirs, id: 'cqs_2', conversationId: 'ath_2', messageId: 'amg_90' };
    emit('question.asked', { questionSetId: 'cqs_2', conversationId: 'ath_2', messageId: 'amg_90', state: 'Open', questionSet: { ...elsewhere, state: 'Open' } });
    emit('question.closed', { questionSetId: 'cqs_2', conversationId: 'ath_2', messageId: 'amg_90', state: 'Answered', questionSet: elsewhere });
    expect(screen.queryByText(/Mira asks:/)).not.toBeInTheDocument();
    expect(screen.queryByText('Somebody else answered these questions.')).not.toBeInTheDocument();
    expect(screen.getAllByRole('radio')).toHaveLength(2);
  });

  it('are read out when somebody else closes them, and only on the card when the person does', async () => {
    serve([questionMessage(open)]);
    show();
    await screen.findByRole('radio', { name: /PostgreSQL/ });
    const closed = (by: string) => ({ questionSetId: 'cqs_1', conversationId: 'ath_1', messageId: 'amg_9', state: 'Answered', questionSet: { ...theirs, closedByUserId: by } });
    const live = document.querySelector('.sr-only[aria-live="polite"]')!;
    emit('question.closed', closed('usr_1'));
    expect(live).not.toHaveTextContent('answered these questions');
    emit('question.closed', closed('usr_2'));
    expect(live).toHaveTextContent('Somebody else answered these questions.');
  });

  it('are brought up to date after the socket was away', async () => {
    serve([questionMessage(open)]);
    const page = show();
    await screen.findByRole('radio', { name: /PostgreSQL/ });
    serve([questionMessage(theirs), text(10, 'Then SQLite.')]);
    socket.reconnectCount = 1;
    try {
      page.rerender(tree());
      await waitFor(() => expect(card()).toHaveTextContent('Somebody else answered these questions.'));
      expect(screen.getByText('Then SQLite.')).toBeInTheDocument();
      expect(screen.queryByRole('radio')).not.toBeInTheDocument();
    } finally { socket.reconnectCount = 0; }
  });

  it('hold the page still while they are filled in, and let it follow new messages again after that', async () => {
    serve([questionMessage(open)]);
    show();
    const box = await screen.findByRole('textbox', { name: /^Other:/ });
    const list = document.querySelector('.ask-transcript') as HTMLElement;
    Object.defineProperty(list, 'scrollHeight', { configurable: true, value: 900 });
    list.scrollTop = 0;
    act(() => box.focus());
    emit('conversation.message', { conversationId: 'ath_1', message: text(10, 'One more thing.') });
    await screen.findByText('One more thing.');
    expect(list.scrollTop).toBe(0);
    act(() => box.blur());
    emit('conversation.message', { conversationId: 'ath_1', message: text(11, 'And another.') });
    await waitFor(() => expect(list.scrollTop).toBe(900));
  });
});

describe('a link from Needs You', () => {
  it('goes to the card, and loads back to it past newer messages', async () => {
    serve([], open);
    vi.mocked(enumerateConversationMessages).mockImplementation(async (_id, query) => {
      if (!query?.beforeSequence) return { messages: [text(41, 'Newest')], hasMore: true };
      return query.beforeSequence === 41 ? { messages: [text(20, 'Middle')], hasMore: true } : { messages: [questionMessage(open)], hasMore: true };
    });
    show('/conversations/ath_1?question=cqs_1');
    await waitFor(() => expect(card()).toHaveFocus());
    expect(screen.getByRole('group', { name: 'Questions from Mira' })).toHaveClass('is-highlighted');
    expect(enumerateConversationMessages).toHaveBeenCalledTimes(3);
  });

  it('does not search for questions that are closed, and stops when a page fails', async () => {
    serve([], null);
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: [text(41, 'Newest')], hasMore: true });
    const first = show('/conversations/ath_1?question=cqs_1');
    await screen.findByText('Newest');
    expect(enumerateConversationMessages).toHaveBeenCalledTimes(1);
    first.unmount();
    serve([], open);
    vi.mocked(enumerateConversationMessages).mockReset();
    vi.mocked(enumerateConversationMessages).mockResolvedValueOnce({ messages: [text(41, 'Newest')], hasMore: true }).mockRejectedValue(new Error('offline'));
    show('/conversations/ath_1?question=cqs_1');
    expect(await screen.findByText('offline')).toBeInTheDocument();
    expect(enumerateConversationMessages).toHaveBeenCalledTimes(2);
  });
});
