import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';
import { asPage } from '../../test/asPage';

const api = vi.hoisted(() => ({ enumerateToolServers: vi.fn(), grantToolServer: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t }) };
});

import GrantToolServerDialog from './GrantToolServerDialog';

const server = (id: string, effectClass: string) => ({ id, name: id, description: null, effectClass, environment: [], headers: [], hosts: ['admiral'], health: 'Healthy' });
const NONE: string[] = [];
const show = (granted = NONE) => { const onGranted = vi.fn(); render(<MemoryRouter><GrantToolServerDialog employee={{ id: 'emp_1', name: 'Ada' }} granted={granted} onClose={() => undefined} onGranted={onGranted} /></MemoryRouter>); return onGranted; };

describe('GrantToolServerDialog', () => {
  beforeEach(() => { vi.clearAllMocks(); api.enumerateToolServers.mockResolvedValue(asPage([server('index', 'ReadOnly'), server('tickets', 'Writes')])); api.grantToolServer.mockResolvedValue(undefined); });

  it('says what a shadow run refuses before a server that writes is given', async () => {
    const onGranted = show();
    await screen.findByRole('option', { name: 'tickets' });
    fireEvent.change(screen.getByLabelText('Tool server'), { target: { value: 'index' } });
    expect(screen.queryByText(/Shadow runs start without it/)).not.toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Tool server'), { target: { value: 'tickets' } });
    expect(screen.getByText(/Shadow runs start without it/)).toBeInTheDocument();
    expect(api.grantToolServer).not.toHaveBeenCalled();
    await userEvent.click(screen.getByRole('button', { name: 'I understand, give it' }));
    await waitFor(() => expect(onGranted).toHaveBeenCalled());
    expect(api.grantToolServer).toHaveBeenCalledWith('emp_1', 'tickets');
  });

  it('says so when there is nothing left to give', async () => {
    show(['index', 'tickets']);
    expect(await screen.findByText(/It has every tool server there is/)).toBeInTheDocument();
  });
});
