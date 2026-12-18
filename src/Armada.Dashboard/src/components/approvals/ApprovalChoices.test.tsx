import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ snoozeInboxItem: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc }) };
});

import ApprovalChoices from './ApprovalChoices';

const handlers = () => ({ onApprove: vi.fn().mockResolvedValue(undefined), onDeny: vi.fn().mockResolvedValue(undefined), onConfirm: vi.fn().mockResolvedValue(undefined) });

describe('ApprovalChoices', () => {
  beforeEach(() => vi.clearAllMocks());

  it('offers the four answers and approves once', async () => {
    const h = handlers();
    render(<ApprovalChoices itemId="prp_1" onApprove={h.onApprove} onDeny={h.onDeny} always={{ body: <p>Covers this</p>, ready: true, onConfirm: h.onConfirm }} />);
    for (const name of ['Approve', 'Deny', 'Approve and allow from now on', 'Snooze']) expect(screen.getByRole('button', { name })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Approve' }));
    expect(h.onApprove).toHaveBeenCalledTimes(1);
  });

  it('denies with the reason typed, and returns focus to Deny after cancel', async () => {
    const h = handlers();
    render(<ApprovalChoices itemId="prp_1" onApprove={h.onApprove} onDeny={h.onDeny} />);
    expect(screen.queryByRole('button', { name: 'Approve and allow from now on' })).not.toBeInTheDocument();
    const deny = screen.getByRole('button', { name: 'Deny' });
    await userEvent.click(deny);
    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }));
    await waitFor(() => expect(deny).toHaveFocus());
    await userEvent.click(deny);
    await userEvent.type(screen.getByLabelText('Reason (optional)'), 'Use the script');
    await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Deny' }));
    await waitFor(() => expect(h.onDeny).toHaveBeenCalledWith('Use the script'));
  });

  it('shows what allowing covers before it confirms', async () => {
    const h = handlers();
    render(<ApprovalChoices itemId="prp_1" onApprove={h.onApprove} onDeny={h.onDeny} always={{ body: <p>Covers this</p>, ready: true, onConfirm: h.onConfirm }} />);
    await userEvent.click(screen.getByRole('button', { name: 'Approve and allow from now on' }));
    expect(screen.getByText('Covers this')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Approve and allow' }));
    await waitFor(() => expect(h.onConfirm).toHaveBeenCalled());
    expect(h.onApprove).not.toHaveBeenCalled();
  });

  it('puts the request aside for the time chosen', async () => {
    const h = handlers();
    const onSnoozed = vi.fn();
    api.snoozeInboxItem.mockResolvedValue({ untilUtc: '2026-12-18T13:00:00Z' });
    render(<ApprovalChoices itemId="prp_1" onApprove={h.onApprove} onDeny={h.onDeny} onSnoozed={onSnoozed} />);
    await userEvent.click(screen.getByRole('button', { name: 'Snooze' }));
    await userEvent.click(screen.getByRole('button', { name: 'For one hour' }));
    await waitFor(() => expect(api.snoozeInboxItem).toHaveBeenCalledWith('prp_1', 60));
    expect(onSnoozed).toHaveBeenCalledWith('2026-12-18T13:00:00Z');
    expect(await screen.findByText('Put aside until 2026-12-18T13:00:00Z.')).toBeInTheDocument();
  });
});
