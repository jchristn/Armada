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
const next = () => screen.getByRole('button', { name: 'Next' });
const back = () => screen.getByRole('button', { name: 'Back' });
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

describe('questions one by one', () => {
  const four = questionSet([DATABASE, PLATFORMS, SHIP, NAME]);
  const KEY = 'armada_ask_questions:cqs_1';
  const kept = () => JSON.parse(sessionStorage.getItem(KEY)!);

  function accept(set: ConversationQuestionSet) {
    vi.mocked(answerConversationQuestions).mockImplementation(async (_c, _s, given) => ({ questionSet: answered(set, given), messageId: 'amg_10', turnId: 'trn_1' }));
  }

  /** Answers the first questions of `four` and goes on after each, up to the question with this number. */
  function goTo(step: number) {
    const answers = [
      () => fireEvent.click(screen.getByRole('radio', { name: /SQLite/ })),
      () => fireEvent.click(screen.getByRole('checkbox', { name: 'macOS' })),
      () => fireEvent.change(other(group(/Ship today\?/)), { target: { value: 'Tomorrow' } }),
    ];
    answers.slice(0, step - 1).forEach((answer) => { answer(); fireEvent.click(next()); });
  }

  it('Q1: one question has no position, and one answer sends it', async () => {
    const set = questionSet();
    accept(set);
    render(<Host set={set} />);
    expect(screen.queryByText(/Question \d+ of \d+/)).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Next' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Back' })).not.toBeInTheDocument();
    expect(document.body).toHaveFocus();
    fireEvent.click(screen.getByRole('radio', { name: /SQLite/ }));
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [1], text: null }]));
    expect(answerConversationQuestions).toHaveBeenCalledTimes(1);
  });

  it('Q2: four questions come one at a time, Next waits for each answer, and one request sends all four', async () => {
    accept(four);
    render(<Host set={four} />);
    const shown = (name: RegExp) => {
      expect(screen.getAllByRole('group', { name: /^Question \d of 4/ })).toEqual([group(name)]);
      expect(document.querySelectorAll('fieldset')).toHaveLength(1);
      expect(screen.getByRole('button', { name: 'Dismiss' })).toBeEnabled();
      expect(screen.queryByText(/questions answered/)).not.toBeInTheDocument();
    };
    shown(/^Question 1 of 4 .*Which database\?/);
    // Nothing takes the focus when the card appears.
    expect(document.body).toHaveFocus();
    expect(back()).toBeDisabled();
    expect(next()).toBeDisabled();
    fireEvent.submit(next().closest('form')!);
    shown(/^Question 1 of 4/);
    const place = next();
    fireEvent.click(screen.getByRole('radio', { name: /SQLite/ }));
    fireEvent.click(next());

    shown(/^Question 2 of 4 .*Which platforms\?/);
    expect(group(/^Question 2 of 4/)).toHaveFocus();
    expect(next()).toBeDisabled();
    fireEvent.click(screen.getByRole('checkbox', { name: 'macOS' }));
    expect(next()).toBeEnabled();
    fireEvent.click(screen.getByRole('checkbox', { name: 'macOS' }));
    expect(next()).toBeDisabled();
    fireEvent.click(screen.getByRole('checkbox', { name: 'Linux' }));
    fireEvent.click(next());

    shown(/^Question 3 of 4 .*Ship today\?/);
    expect(group(/^Question 3 of 4/)).toHaveFocus();
    expect(next()).toBeDisabled();
    fireEvent.click(screen.getByRole('radio', { name: /No/ }));
    fireEvent.click(next());

    shown(/^Question 4 of 4 .*What is it called\?/);
    expect(group(/^Question 4 of 4/)).toHaveFocus();
    expect(screen.queryByRole('button', { name: 'Next' })).not.toBeInTheDocument();
    expect(send()).toBe(place);
    expect(send()).toBeDisabled();
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    expect(answerConversationQuestions).not.toHaveBeenCalled();
    fireEvent.click(send());
    expect(await screen.findByText('You answered these questions.')).toHaveFocus();
    expect(vi.mocked(answerConversationQuestions).mock.calls).toEqual([['ath_1', 'cqs_1', [
      { question: 1, choices: [1], text: null }, { question: 2, choices: [1], text: null }, { question: 3, choices: [2], text: null }, { question: 4, choices: [], text: 'Harbor' },
    ]]]);
    // A record shows all of them.
    ['Which database?', 'Which platforms?', 'Ship today?', 'What is it called?'].forEach((text) => expect(screen.getByText(text)).toBeInTheDocument());
  });

  it('Q3: Back from question 3 keeps every answer, and the changed one is sent', async () => {
    accept(four);
    render(<Host set={four} />);
    goTo(3);
    fireEvent.change(other(group(/Ship today\?/)), { target: { value: 'Tomorrow' } });
    fireEvent.click(back());
    expect(group(/^Question 2 of 4 .*Which platforms\?/)).toHaveFocus();
    expect(screen.getByRole('checkbox', { name: 'macOS' })).toBeChecked();
    fireEvent.click(back());
    expect(group(/^Question 1 of 4 .*Which database\?/)).toHaveFocus();
    expect(screen.getByRole('radio', { name: /SQLite/ })).toBeChecked();
    fireEvent.click(next());
    fireEvent.click(screen.getByRole('checkbox', { name: 'macOS' }));
    fireEvent.click(screen.getByRole('checkbox', { name: 'Windows' }));
    fireEvent.click(next());
    expect(other(group(/^Question 3 of 4/))).toHaveValue('Tomorrow');
    fireEvent.click(next());
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    fireEvent.click(send());
    await waitFor(() => expect(vi.mocked(answerConversationQuestions).mock.calls).toEqual([['ath_1', 'cqs_1', [
      { question: 1, choices: [1], text: null }, { question: 2, choices: [3], text: null }, { question: 3, choices: [], text: 'Tomorrow' }, { question: 4, choices: [], text: 'Harbor' },
    ]]]));
  });

  it('Q4: Dismiss on question 2 closes the set without an answer', async () => {
    vi.mocked(dismissConversationQuestions).mockResolvedValue({ ...four, state: 'Dismissed', closedByUserId: 'usr_1' });
    render(<Host set={four} />);
    goTo(2);
    fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByText('These questions were dismissed without an answer.')).toHaveFocus();
    expect(dismissConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1');
    expect(answerConversationQuestions).not.toHaveBeenCalled();
    // No result of an answer, so the page starts no turn.
    expect(changed.mock.calls).toEqual([[expect.objectContaining({ state: 'Dismissed' }), undefined]]);
    expect(sessionStorage).toHaveLength(0);
  });

  it.each([
    ['answered', answered(four, [{ question: 1, choices: [2] }, { question: 2, choices: [3] }, { question: 3, choices: [1] }, { question: 4, text: 'Dock' }], 'usr_2'), 'Somebody else answered these questions.'],
    ['dismissed', { ...four, state: 'Dismissed', closedByUserId: 'usr_2' }, 'These questions were dismissed without an answer.'],
    ['superseded', { ...four, state: 'Superseded', closedByUserId: 'usr_2' }, 'A message was written instead, so these questions are closed.'],
  ])('Q5: the set is %s elsewhere on question 2', (_name, closed, words) => {
    render(<Host set={four} />);
    goTo(2);
    close(closed as ConversationQuestionSet);
    expect(screen.getByText(words)).toHaveFocus();
    ['Which database?', 'Which platforms?', 'Ship today?', 'What is it called?'].forEach((text) => expect(screen.getByText(text)).toBeInTheDocument());
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    expect(answerConversationQuestions).not.toHaveBeenCalled();
    expect(dismissConversationQuestions).not.toHaveBeenCalled();
    expect(sessionStorage).toHaveLength(0);
  });

  it('Q6: a reload on question 3 goes on there, with the answers', async () => {
    accept(four);
    const { unmount } = render(<Host set={four} />);
    goTo(3);
    fireEvent.change(other(group(/Ship today\?/)), { target: { value: 'Tom' } });
    expect(kept()).toEqual({ step: 3, drafts: [{ choices: [1], text: '' }, { choices: [2], text: '' }, { choices: [], text: 'Tom' }, { choices: [], text: '' }] });
    unmount();
    render(<Host set={four} />);
    expect(other(group(/^Question 3 of 4 .*Ship today\?/))).toHaveValue('Tom');
    expect(document.body).toHaveFocus();
    fireEvent.click(next());
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [
      { question: 1, choices: [1], text: null }, { question: 2, choices: [2], text: null }, { question: 3, choices: [], text: 'Tom' }, { question: 4, choices: [], text: 'Harbor' },
    ]));
  });

  it('keeps the step of Next and Back alone, without another change', () => {
    const { unmount } = render(<Host set={four} />);
    goTo(3);
    expect(kept().step).toBe(3);
    fireEvent.click(back());
    expect(kept().step).toBe(2);
    unmount();
    render(<Host set={four} />);
    expect(screen.getByRole('checkbox', { name: 'macOS' })).toBeChecked();
  });

  it('loads answers kept in the old form, at question 1', () => {
    sessionStorage.setItem(KEY, JSON.stringify([{ choices: [2], text: '' }, { choices: [1, 3], text: 'soon' }, { choices: [], text: '' }, { choices: [], text: 'Harb' }]));
    render(<Host set={four} />);
    expect(within(group(/^Question 1 of 4/)).getByRole('radio', { name: /PostgreSQL/ })).toBeChecked();
    fireEvent.click(next());
    expect(screen.getAllByRole('checkbox').map((box) => (box as HTMLInputElement).checked)).toEqual([true, false, true]);
    expect(other(group(/^Question 2 of 4/))).toHaveValue('soon');
  });

  it('a failed request on the last question keeps every answer, and Back takes the message away', async () => {
    vi.mocked(answerConversationQuestions).mockRejectedValueOnce(new TypeError('Failed to fetch'));
    render(<Host set={four} />);
    goTo(4);
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    fireEvent.click(send());
    expect(await screen.findByRole('alert')).toHaveFocus();
    expect(within(group(/^Question 4 of 4/)).getByRole('textbox')).toHaveValue('Harbor');
    fireEvent.click(back());
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(group(/^Question 3 of 4/)).toHaveFocus();
    fireEvent.click(next());
    accept(four);
    fireEvent.click(send());
    expect(await screen.findByText('You answered these questions.')).toBeInTheDocument();
    expect(vi.mocked(answerConversationQuestions).mock.calls[1]).toEqual(vi.mocked(answerConversationQuestions).mock.calls[0]);
  });

  it('a double click on Next does not also send, where the last question has an answer already', async () => {
    accept(four);
    const user = userEvent.setup();
    render(<Host set={four} />);
    goTo(4);
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    fireEvent.click(back());
    await user.dblClick(next());
    expect(group(/^Question 4 of 4/)).toBeInTheDocument();
    expect(answerConversationQuestions).not.toHaveBeenCalled();
    fireEvent.click(send());
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledTimes(1));
  });

  it.each([
    ['null', 'null', 1],
    ['empty', '', 1],
    ['whitespace', '   ', 1],
    ['cut off', '{"step":3,"drafts":[', 1],
    ['a number', '7', 1],
    ['without answers', '{"step":3}', 1],
    ['with the answers of another number of questions', '{"step":2,"drafts":[{"choices":[1],"text":""}]}', 1],
    ['with an option that does not exist', '{"step":3,"drafts":[{"choices":[9],"text":""},{"choices":[1],"text":""},{"choices":[],"text":""},{"choices":[],"text":""}]}', 1],
    ['without a step', '{"drafts":[{"choices":[1],"text":""},{"choices":[1],"text":""},{"choices":[],"text":""},{"choices":[],"text":""}]}', 1],
    ['with a null step', '{"step":null,"drafts":[{"choices":[1],"text":""},{"choices":[1],"text":""},{"choices":[],"text":""},{"choices":[],"text":""}]}', 1],
    ['with step 0', '{"step":0,"drafts":[{"choices":[1],"text":""},{"choices":[1],"text":""},{"choices":[],"text":""},{"choices":[],"text":""}]}', 1],
    ['with a step past an unanswered question', '{"step":4,"drafts":[{"choices":[1],"text":""},{"choices":[],"text":"  "},{"choices":[1],"text":""},{"choices":[],"text":""}]}', 2],
    ['with a step past the end', '{"step":99,"drafts":[{"choices":[1],"text":""},{"choices":[1],"text":""},{"choices":[1],"text":""},{"choices":[],"text":""}]}', 4],
  ])('a kept entry that is %s opens a question that can be answered', (_name, entry, step) => {
    sessionStorage.setItem(KEY, entry);
    render(<Host set={four} />);
    expect(Array.from(document.querySelectorAll('fieldset'))).toEqual([group(new RegExp(`^Question ${step} of 4`))]);
    expect(screen.getByRole('button', { name: 'Dismiss' })).toBeEnabled();
  });

  it('while the answers are on their way nothing can be changed, left or sent again', async () => {
    let finish: () => void = () => undefined;
    vi.mocked(answerConversationQuestions).mockImplementation((_c, _s, given) => new Promise((resolve) => {
      finish = () => resolve({ questionSet: answered(four, given), messageId: 'amg_10', turnId: 'trn_1' });
    }));
    render(<Host set={four} />);
    goTo(4);
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    const form = send().closest('form')!;
    fireEvent.click(send());
    expect(screen.getByRole('button', { name: 'Sending...' })).toBeDisabled();
    expect(back()).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Dismiss' })).toBeDisabled();
    expect(group(/^Question 4 of 4/)).toBeDisabled();
    fireEvent.submit(form);
    fireEvent.click(back());
    expect(group(/^Question 4 of 4/)).toBeInTheDocument();
    expect(dismissConversationQuestions).not.toHaveBeenCalled();
    await act(async () => finish());
    expect(screen.getByText('You answered these questions.')).toHaveFocus();
    expect(answerConversationQuestions).toHaveBeenCalledTimes(1);
  });

  it('a failed Dismiss on question 2 stays there, with the answers, and can be tried again', async () => {
    vi.mocked(dismissConversationQuestions).mockRejectedValueOnce(new ApiError('The server is busy.', 503, null));
    render(<Host set={four} />);
    goTo(2);
    fireEvent.click(screen.getByRole('checkbox', { name: 'Linux' }));
    fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The server is busy.');
    expect(group(/^Question 2 of 4/)).toBeInTheDocument();
    expect(screen.getByRole('checkbox', { name: 'Linux' })).toBeChecked();
    expect(kept()).toMatchObject({ step: 2, drafts: [{ choices: [1] }, { choices: [1] }, {}, {}] });
    vi.mocked(dismissConversationQuestions).mockResolvedValue({ ...four, state: 'Dismissed', closedByUserId: 'usr_1' });
    fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }));
    expect(await screen.findByText('These questions were dismissed without an answer.')).toBeInTheDocument();
    expect(dismissConversationQuestions).toHaveBeenCalledTimes(2);
  });

  it('a set closed elsewhere before the event arrives is told after Send on the last question', async () => {
    const theirs = answered(four, [{ question: 1, choices: [2] }, { question: 2, choices: [3] }, { question: 3, choices: [1] }, { question: 4, text: 'Dock' }], 'usr_2');
    vi.mocked(answerConversationQuestions).mockRejectedValue(closedError());
    vi.mocked(enumerateConversationMessages).mockResolvedValue({ messages: [questionMessage(theirs)], hasMore: true });
    render(<Host set={four} />);
    goTo(4);
    fireEvent.change(screen.getByRole('textbox', { name: 'Your answer' }), { target: { value: 'Harbor' } });
    fireEvent.click(send());
    expect(await screen.findByText('Nothing was sent, because the questions were already closed. Somebody else answered these questions.')).toHaveFocus();
    expect(screen.getByText('Dock')).toBeInTheDocument();
    expect(screen.queryByText('Harbor')).not.toBeInTheDocument();
    expect(sessionStorage).toHaveLength(0);
  });

  it('Back works on a question without an answer, and what is half filled in stays', () => {
    render(<Host set={four} />);
    goTo(4);
    expect(send()).toBeDisabled();
    fireEvent.click(back());
    fireEvent.change(other(group(/^Question 3 of 4/)), { target: { value: '   ' } });
    expect(next()).toBeDisabled();
    fireEvent.click(back());
    expect(group(/^Question 2 of 4/)).toHaveFocus();
    fireEvent.click(next());
    expect(other(group(/^Question 3 of 4/))).toHaveValue('   ');
    expect(next()).toBeDisabled();
  });

  it('is filled in and sent with the keyboard alone', async () => {
    const set = questionSet([DATABASE, SHIP]);
    accept(set);
    const user = userEvent.setup();
    render(<Host set={set} />);
    await user.tab();
    await user.keyboard('[Space][ArrowDown]');
    expect(screen.getByRole('radio', { name: /PostgreSQL/ })).toBeChecked();
    next().focus();
    await user.keyboard('[Enter]');
    expect(group(/^Question 2 of 2/)).toHaveFocus();
    await user.tab();
    expect(screen.getByRole('radio', { name: /Yes/ })).toHaveFocus();
    await user.keyboard('[Space]');
    send().focus();
    await user.keyboard('[Enter]');
    await waitFor(() => expect(answerConversationQuestions).toHaveBeenCalledWith('ath_1', 'cqs_1', [{ question: 1, choices: [2], text: null }, { question: 2, choices: [1], text: null }]));
    expect(await screen.findByText('You answered these questions.')).toHaveFocus();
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
    const radios = () => screen.getAllByRole('radio') as HTMLInputElement[];
    const checked = () => radios().map((radio) => radio.checked);
    expect(radios()).toHaveLength(4);
    const first = radios()[0].name;
    fireEvent.click(radios()[0]);
    fireEvent.click(radios()[2]);
    expect(checked()).toEqual([true, false, true, false]);
    fireEvent.click(next());
    expect(checked()).toEqual([false, false, true, false]);
    fireEvent.click(radios()[1]);
    expect(new Set([first, ...radios().map((radio) => radio.name)]).size).toBe(3);
    fireEvent.click(back());
    expect(checked()).toEqual([true, false, true, false]);
    expect(JSON.parse(sessionStorage.getItem('armada_ask_questions:cqs_2')!)).toEqual({ drafts: [{ choices: [1], text: '' }], step: 1 });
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
