import { useState } from 'react';
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { answerConversationQuestions, ApiError, dismissConversationQuestions, enumerateConversationMessages } from 'armada-ai-client';
import type { ConversationQuestionAnswerResult, ConversationQuestionSet } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';
import { DATABASE, NAME, PLATFORMS, questionMessage, questionSet, SHIP } from '../../test/questionSets';
import AskQuestionCard from './AskQuestionCard';

vi.mock('armada-ai-client', async (importOriginal) => ({
  ...await importOriginal<typeof import('armada-ai-client')>(),
  answerConversationQuestions: vi.fn(), dismissConversationQuestions: vi.fn(), enumerateConversationMessages: vi.fn(),
}));
const localeValue = { t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params) };
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));

const changed = vi.fn();
let close: (set: ConversationQuestionSet) => void = () => undefined;

/** Holds the set as the page does: what the card reports, or an event, replaces it. */
function Host({ set }: { set: ConversationQuestionSet }) {
  const [current, setCurrent] = useState(set);
  close = (next) => act(() => setCurrent(next));
  const onChanged = (next: ConversationQuestionSet, result?: ConversationQuestionAnswerResult) => { changed(next, result); setCurrent(next); };
  return <><AskQuestionCard message={questionMessage(set)} set={current} askedBy="Mira" me="usr_1" onChanged={onChanged} /><input aria-label="Message" /></>;
}

const answered = (set: ConversationQuestionSet, answers: ConversationQuestionSet['answers'], by = 'usr_1') => ({ ...set, state: 'Answered', answers, closedByUserId: by });
const send = () => screen.getByRole('button', { name: 'Send the answer' });
const group = (name: RegExp) => screen.getByRole('group', { name });
const other = (field: HTMLElement) => within(field).getByRole('textbox', { name: /^Other:/ });
const closedError = () => new ApiError('These questions no longer wait: they were answered.', 409, { code: 'QuestionClosed' });

beforeEach(() => { sessionStorage.clear(); changed.mockReset(); vi.mocked(answerConversationQuestions).mockReset(); vi.mocked(dismissConversationQuestions).mockReset(); vi.mocked(enumerateConversationMessages).mockReset(); });

describe('a question of each kind', () => {
  function answers(set: ConversationQuestionSet) {
    vi.mocked(answerConversationQuestions).mockImplementation(async (_c, _s, given) => ({ questionSet: answered(set, given), messageId: 'amg_10', turnId: 'trn_1' }));
  }

  it('single choice: radio buttons with details, the recommendation marked and not chosen', async () => {
    const set = questionSet();
    answers(set);
    render(<Host set={set} />);
    const field = group(/Which database\?/);
    expect(field.tagName).toBe('FIELDSET');
    const radios = within(field).getAllByRole('radio');
    expect(radios.map((radio) => (radio as HTMLInputElement).checked)).toEqual([false, false]);
    expect(within(field).getByRole('radio', { name: /PostgreSQL Recommended For several Admirals/ })).toBe(radios[1]);
    expect(within(field).getAllByText('Recommended')).toHaveLength(1);
    expect(send()).toBeDisabled();
    fireEvent.click(radios[0]);
    fireEvent.click(radios[1]);
    expect(radios[0]).not.toBeChecked();
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [2], text: null }]));
    expect(await screen.findByText('You answered these questions.')).toHaveFocus();
    expect(screen.getAllByRole('listitem').map((li) => li.textContent)).toEqual(['PostgreSQL']);
    expect(screen.queryByRole('radio')).not.toBeInTheDocument();
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });

  it('a single choice can be taken back, and the keyboard stays in the question', () => {
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getAllByRole('radio')[1]);
    fireEvent.click(screen.getByRole('button', { name: 'Clear the choice' }));
    expect(send()).toBeDisabled();
    expect(screen.getAllByRole('radio')[0]).toHaveFocus();
  });

  it('several choices: checkboxes, with words beside them', async () => {
    const set = questionSet([PLATFORMS]);
    answers(set);
    render(<Host set={set} />);
    const boxes = screen.getAllByRole('checkbox');
    boxes.forEach((box) => fireEvent.click(box));
    fireEvent.click(boxes[1]);
    fireEvent.change(other(group(/Which platforms\?/)), { target: { value: ' Linux first ' } });
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [1, 3], text: 'Linux first' }]));
    expect((await screen.findAllByRole('listitem')).map((li) => li.textContent)).toEqual(['Linux', 'Windows']);
    expect(screen.getByText('Linux first')).toBeInTheDocument();
  });

  it('yes or no: two choices', async () => {
    const set = questionSet([SHIP]);
    answers(set);
    render(<Host set={set} />);
    expect(screen.getAllByRole('radio')).toHaveLength(2);
    fireEvent.click(screen.getByRole('radio', { name: 'No' }));
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [2], text: null }]));
    expect((await screen.findByRole('listitem')).textContent).toBe('No');
  });

  it('open: a text box, and blanks are no answer', async () => {
    const set = questionSet([NAME]);
    answers(set);
    render(<Host set={set} />);
    expect(screen.queryByRole('radio')).not.toBeInTheDocument();
    const box = within(group(/What is it called\?/)).getByRole('textbox', { name: 'Your answer' });
    fireEvent.change(box, { target: { value: '   ' } });
    expect(send()).toBeDisabled();
    fireEvent.change(box, { target: { value: 'Harbor' } });
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [], text: 'Harbor' }]));
    expect(await screen.findByText('Harbor')).toBeInTheDocument();
  });

  it.each([['single', DATABASE], ['several', PLATFORMS], ['yes or no', SHIP]])('%s: Other alone is an answer', async (_name, question) => {
    const set = questionSet([question]);
    answers(set);
    render(<Host set={set} />);
    fireEvent.change(screen.getByRole('textbox', { name: /^Other:/ }), { target: { value: 'Ask Ada' } });
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [], text: 'Ask Ada' }]));
  });
});

describe('several questions on one card', () => {
  const four = questionSet([DATABASE, PLATFORMS, SHIP, NAME]);

  it('has one Send, which waits for the last answer', () => {
    render(<Host set={four} />);
    expect(screen.getAllByRole('button', { name: 'Send the answer' })).toHaveLength(1);
    const status = screen.getByRole('status');
    fireEvent.click(screen.getByRole('radio', { name: /SQLite/ }));
    fireEvent.click(screen.getByRole('checkbox', { name: 'macOS' }));
    fireEvent.change(other(group(/Ship today\?/)), { target: { value: 'Tomorrow' } });
    expect(send()).toBeDisabled();
    expect(status).toHaveTextContent('3 of 4 questions answered');
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    expect(send()).toBeEnabled();
    fireEvent.click(screen.getByRole('checkbox', { name: 'macOS' }));
    expect(send()).toBeDisabled();
  });

  it('is filled in and sent with the keyboard alone', async () => {
    const set = questionSet([DATABASE, SHIP]);
    vi.mocked(answerConversationQuestions).mockResolvedValue({ questionSet: answered(set, [{ question: 1, choices: [2] }, { question: 2, choices: [1] }]), messageId: 'amg_10' });
    const user = userEvent.setup();
    render(<Host set={set} />);
    await user.tab();
    await user.keyboard('[Space][ArrowDown]');
    expect(screen.getByRole('radio', { name: /PostgreSQL/ })).toBeChecked();
    screen.getByRole('radio', { name: /Yes/ }).focus();
    await user.keyboard('[Space]');
    send().focus();
    await user.keyboard('[Enter]');
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [2], text: null }, { question: 2, choices: [1], text: null }]));
    expect(await screen.findByText('You answered these questions.')).toHaveFocus();
  });

  it('keeps what was filled in when the card goes away and comes back', () => {
    const { unmount } = render(<Host set={four} />);
    fireEvent.click(screen.getByRole('checkbox', { name: 'Linux' }));
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harb' } });
    unmount();
    render(<Host set={four} />);
    expect(screen.getByRole('checkbox', { name: 'Linux' })).toBeChecked();
    expect(screen.getByRole('textbox', { name: 'Your answer' })).toHaveValue('Harb');
    close({ ...four, state: 'Dismissed' });
    expect(sessionStorage).toHaveLength(0);
  });
});

describe('closed without this answer', () => {
  it('dismisses, and says so', async () => {
    vi.mocked(dismissConversationQuestions).mockResolvedValue(questionSet([DATABASE], { state: 'Dismissed', closedByUserId: 'usr_1' }));
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByText('These questions were dismissed without an answer.')).toHaveFocus();
    expect(screen.getByText('Dismissed')).toBeInTheDocument();
    expect(answerConversationQuestions).not.toHaveBeenCalled();
    expect(changed).toHaveBeenCalledWith(expect.objectContaining({ state: 'Dismissed' }), undefined);
  });

  it('shows a superseded set as closed', () => {
    render(<Host set={questionSet([DATABASE], { state: 'Superseded', closedByUserId: 'usr_1' })} />);
    expect(screen.getByText('Superseded')).toBeInTheDocument();
    expect(screen.getByText(/A message was written instead/)).toBeInTheDocument();
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    expect(document.body).toHaveFocus();
  });

  it('shows the answer of whoever was first', async () => {
    const theirs = answered(questionSet(), [{ question: 1, choices: [1], text: 'It is enough' }], 'usr_2');
    vi.mocked(answerConversationQuestions).mockRejectedValue(closedError());
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: [questionMessage(theirs)], hasMore: true });
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('radio', { name: /PostgreSQL/ }));
    fireEvent.click(send());
    expect(await screen.findByText('Nothing was sent, because the questions were already closed. Somebody else answered these questions.')).toHaveFocus();
    expect(screen.getByRole('listitem')).toHaveTextContent('SQLite');
    expect(screen.getByText('It is enough')).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('says nothing special when the own answer had arrived after all', async () => {
    vi.mocked(answerConversationQuestions).mockRejectedValue(closedError());
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: [questionMessage(answered(questionSet(), [{ question: 1, choices: [2] }]))], hasMore: true });
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('radio', { name: /PostgreSQL/ }));
    fireEvent.click(send());
    expect((await screen.findByText(/You answered/)).textContent).toBe('You answered these questions.');
  });

  it.each([
    ['another conflict', new ApiError('The executive is retired.', 409, null), 'The executive is retired.'],
    ['a closed set that cannot be read', closedError(), 'These questions no longer wait: they were answered.'],
  ])('keeps the input after %s', async (_name, failure, text) => {
    vi.mocked(answerConversationQuestions).mockRejectedValue(failure);
    vi.mocked(enumerateConversationMessages).mockRejectedValue(new Error('offline'));
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('radio', { name: /PostgreSQL/ }));
    fireEvent.click(send());
    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(text);
    expect(alert).toHaveFocus();
    expect(screen.getByRole('radio', { name: /PostgreSQL/ })).toBeChecked();
    expect(send()).toBeEnabled();
  });

  it('moves the focus only of whoever was in the card when somebody else answers', () => {
    const theirs = answered(questionSet(), [{ question: 1, choices: [1] }], 'usr_2');
    const { unmount } = render(<Host set={questionSet()} />);
    act(() => other(group(/Which database\?/)).focus());
    close(theirs);
    expect(screen.getByText('Somebody else answered these questions.')).toHaveFocus();
    unmount();
    render(<Host set={questionSet()} />);
    act(() => other(group(/Which database\?/)).focus());
    act(() => screen.getByRole('textbox', { name: 'Message' }).focus());
    close(theirs);
    expect(screen.getByRole('textbox', { name: 'Message' })).toHaveFocus();
  });

  it('sends once while the first request runs', async () => {
    vi.mocked(answerConversationQuestions).mockReturnValue(new Promise(() => undefined));
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('radio', { name: /SQLite/ }));
    const form = send().closest('form')!;
    fireEvent.submit(form);
    fireEvent.submit(form);
    expect(await screen.findByRole('button', { name: 'Sending...' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Dismiss' })).toBeDisabled();
    expect(answerConversationQuestions).toHaveBeenCalledTimes(1);
  });
});

describe('when a request does not work out', () => {
  it.each([
    ['the server fails', new ApiError('The database is busy.', 500, null), 'The database is busy.'],
    ['the network is gone', new TypeError('Failed to fetch'), 'The questions could not be dismissed. Try again.'],
  ])('a dismissal keeps the card and the input when %s, and can be repeated', async (_name, failure, words) => {
    vi.mocked(dismissConversationQuestions).mockRejectedValueOnce(failure).mockResolvedValueOnce(questionSet([DATABASE], { state: 'Dismissed' }));
    render(<Host set={questionSet()} />);
    fireEvent.change(other(group(/Which database\?/)), { target: { value: 'half' } });
    fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByRole('alert')).toHaveTextContent(words);
    expect(other(group(/Which database\?/))).toHaveValue('half');
    expect(changed).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByText('These questions were dismissed without an answer.')).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('a dismissal that comes after an answer shows that answer', async () => {
    vi.mocked(dismissConversationQuestions).mockRejectedValue(closedError());
    // Answered by the same person on another device: the dismissal did not happen, so the card says so.
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: [questionMessage(answered(questionSet(), [{ question: 1, choices: [1] }]))], hasMore: false });
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByText('Nothing was sent, because the questions were already closed. You answered these questions.')).toHaveFocus();
    expect(screen.getByRole('listitem')).toHaveTextContent('SQLite');
  });

  it('an answer that failed is sent again with the same input, and the draft stays until then', async () => {
    const mine = answered(questionSet(), [{ question: 1, choices: [2] }]);
    vi.mocked(answerConversationQuestions).mockRejectedValueOnce(new TypeError('Failed to fetch')).mockResolvedValueOnce({ questionSet: mine, messageId: 'amg_10' });
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('radio', { name: /PostgreSQL/ }));
    fireEvent.click(send());
    expect(await screen.findByRole('alert')).toHaveTextContent('The answer was not saved. Try again.');
    expect(sessionStorage).toHaveLength(1);
    fireEvent.click(send());
    expect(await screen.findByText('You answered these questions.')).toBeInTheDocument();
    expect(vi.mocked(answerConversationQuestions).mock.calls[1]).toEqual(vi.mocked(answerConversationQuestions).mock.calls[0]);
    expect(sessionStorage).toHaveLength(0);
  });

  it('says that nothing was sent when the event of the first answer overtakes the 409', async () => {
    let refuse: (reason: unknown) => void = () => undefined;
    const theirs = answered(questionSet(), [{ question: 1, choices: [1] }], 'usr_2');
    vi.mocked(answerConversationQuestions).mockReturnValue(new Promise((_resolve, reject) => { refuse = reject; }));
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: [questionMessage(theirs)], hasMore: false });
    render(<Host set={questionSet()} />);
    fireEvent.click(screen.getByRole('radio', { name: /PostgreSQL/ }));
    fireEvent.click(send());
    close(theirs);
    expect(screen.getByText('Somebody else answered these questions.')).toBeInTheDocument();
    await act(async () => refuse(closedError()));
    expect(await screen.findByText('Nothing was sent, because the questions were already closed. Somebody else answered these questions.')).toBeInTheDocument();
    expect(screen.getByRole('listitem')).toHaveTextContent('SQLite');
  });

  it('works without browser storage', async () => {
    const get = vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('denied'); });
    const set = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('denied'); });
    try {
      render(<Host set={questionSet()} />);
      fireEvent.click(screen.getByRole('radio', { name: /SQLite/ }));
      expect(set).toHaveBeenCalled();
      expect(screen.getByRole('radio', { name: /SQLite/ })).toBeChecked();
      expect(send()).toBeEnabled();
    } finally { get.mockRestore(); set.mockRestore(); }
  });
});

describe('what each question belongs to', () => {
  it('keeps the choices of two single choices apart, and two cards too', () => {
    const second = questionSet([DATABASE], { id: 'cqs_2', messageId: 'amg_11' });
    render(<><Host set={questionSet([DATABASE, { ...DATABASE, question: 'Which one next year?' }])} /><AskQuestionCard message={questionMessage(second)} set={second} onChanged={changed} /></>);
    const radios = screen.getAllByRole('radio');
    expect(radios).toHaveLength(6);
    [0, 3, 4].forEach((index) => fireEvent.click(radios[index]));
    expect(radios.map((radio) => (radio as HTMLInputElement).checked)).toEqual([true, false, false, true, true, false]);
    expect(new Set(radios.map((radio) => (radio as HTMLInputElement).name)).size).toBe(3);
    expect(JSON.parse(sessionStorage.getItem('armada_ask_questions:cqs_2')!)).toEqual([{ choices: [1], text: '' }]);
  });

  it('shows markup in questions and answers as text', () => {
    const hostile = questionSet([{ question: '<img src=x onerror=alert(1)>', kind: 'SingleChoice', options: [{ label: '<b>one</b>', detail: '<script>x</script>' }, { label: 'two' }] }]);
    const { container } = render(<Host set={hostile} />);
    expect(screen.getByText('<b>one</b>')).toBeInTheDocument();
    close(answered(hostile, [{ question: 1, choices: [1], text: '<i>mine</i>' }]));
    expect(screen.getByText('<i>mine</i>')).toBeInTheDocument();
    expect(container.querySelector('img, b, script, i')).toBeNull();
  });
});
