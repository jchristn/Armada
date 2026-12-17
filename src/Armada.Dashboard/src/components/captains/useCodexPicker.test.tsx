import { useState } from 'react';
import { fireEvent, render, screen } from '@testing-library/react';
import { listCodexModels } from '../../api/client';
import { useCodexPicker } from './useCodexPicker';

vi.mock('../../api/client', () => ({ listCodexModels: vi.fn() }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ locale: 'en', t: (text: string) => text }) }));

const models = [
  { id: 'one', displayName: 'First', efforts: ['medium', 'xhigh', 'persistent'], defaultEffort: 'medium' },
  { id: 'two', displayName: 'Second', efforts: ['high'], defaultEffort: 'high' },
];

function Harness({ loginId = '', runtime = 'Codex' }) {
  const [form, setForm] = useState({ model: 'one', reasoningEffort: 'Persistent' });
  const picker = useCodexPicker(true, { runtime, loginId, ...form });
  if (!picker.active) return null;
  return <>
    {picker.modelField(setForm)}
    {picker.effortField(reasoningEffort => setForm({ ...form, reasoningEffort }))}
    <button disabled={picker.blocked}>Save</button>
  </>;
}

beforeEach(() => { vi.mocked(listCodexModels).mockReset(); });

it('loads existing values and clears unsupported effort after changing model', async () => {
  vi.mocked(listCodexModels).mockResolvedValue({ models });
  render(<Harness loginId="demo" />);
  await screen.findByText('First');
  expect(listCodexModels).toHaveBeenCalledWith('demo', '', expect.any(AbortSignal));
  expect(screen.getByLabelText('Reasoning effort')).toHaveValue('Persistent');
  expect(screen.getByText('xhigh').getAttribute('value')).toBe('XHigh');
  fireEvent.change(screen.getByLabelText('Model'), { target: { value: 'two' } });
  expect(screen.getByLabelText('Reasoning effort')).toHaveValue('');
  expect(screen.queryByText('persistent')).toBeNull();
  fireEvent.change(screen.getByLabelText('Reasoning effort'), { target: { value: 'High' } });
  expect(screen.getByLabelText('Reasoning effort')).toHaveValue('High');
  expect(screen.getByText('Save')).toBeEnabled();
});

it('supports retry and skips other runtimes', async () => {
  vi.mocked(listCodexModels).mockRejectedValueOnce(new Error()).mockResolvedValue({ models });
  const view = render(<Harness runtime="ClaudeCode" />);
  expect(listCodexModels).not.toHaveBeenCalled();
  view.rerender(<Harness />);
  fireEvent.click(await screen.findByText('Retry'));
  await screen.findByText('First');
  expect(screen.getByText('Save')).toBeEnabled();
});

it('discards a late response from an earlier login', async () => {
  let finish!: (response: { models: typeof models }) => void;
  vi.mocked(listCodexModels)
    .mockImplementationOnce(() => new Promise(resolve => { finish = resolve; }))
    .mockResolvedValue({ models: [models[1]] });
  const view = render(<Harness loginId="old" />);
  view.rerender(<Harness loginId="new" />);
  await screen.findByText('Second');
  expect(vi.mocked(listCodexModels).mock.calls[0][2]?.aborted).toBe(true);
  finish({ models: [models[0]] });
  await Promise.resolve();
  expect(screen.queryByText('First')).toBeNull();
  expect(screen.getByText('Save')).toBeDisabled();
});
