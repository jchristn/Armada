import { render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';
import { clearInsights } from '../../lib/useInsights';
import { countValue, insightRow, insightsReport, insightTableOf } from '../../test/insightFixtures';

const api = vi.hoisted(() => ({ getInsights: vi.fn(), getInsightsDefinitions: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../lib/employees', () => ({ listWorkingEmployees: () => Promise.resolve([]) }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: false }) }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, locale: 'en' }) };
});

import UsageByEmployee from './UsageByEmployee';

const tokens = (count: number) => ({ tokens: countValue(count, 'tokens', 'Tokens') });

it('shows each employee and each team, the most first, for whole days, and says which filters it does not know', async () => {
  clearInsights();
  api.getInsightsDefinitions.mockResolvedValue([]);
  api.getInsights.mockResolvedValue(insightsReport('Cost', {}, [
    insightTableOf('by_employee', ['tokens'], [insightRow('emp_1', tokens(100), { name: 'Scout' }), insightRow('emp_2', tokens(4000), { name: 'Ranger' }), insightRow('emp_3', tokens(0), { name: 'Idle' })]),
    insightTableOf('by_subtree', ['tokens'], [insightRow('emp_9', tokens(4100), { name: 'Admiral' })]),
  ]));
  render(<MemoryRouter><UsageByEmployee range="month" captainId="cpt_1" narrowed turn={0} /></MemoryRouter>);
  const employees = within(await screen.findByRole('region', { name: 'Tokens by employee', busy: false }));
  await waitFor(() => expect(employees.getAllByRole('img').map((bar) => bar.getAttribute('aria-label'))).toEqual(['Ranger: 4,000', 'Scout: 100']));
  expect(screen.getByRole('img', { name: 'Admiral: 4,100' })).toBeInTheDocument();
  expect(api.getInsights).toHaveBeenCalledWith('Cost', { range: '30d', captainId: 'cpt_1' });
  expect(screen.getByText(/whole days: Dec 11 to Dec 17\. The model and Harbor filters do not change these two\./)).toBeInTheDocument();
});
