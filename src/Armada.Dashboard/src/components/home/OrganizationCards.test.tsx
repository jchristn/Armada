import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';
import { clearInsights } from '../../lib/useInsights';
import { comparison, countValue, insightRow, insightsReport, insightTableOf, rateValue, ratioValue } from '../../test/insightFixtures';

const api = vi.hoisted(() => ({ getInsights: vi.fn(), enumerateSecrets: vi.fn(), enumerateFreezes: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, locale: 'en', formatRelativeTime: () => 'in 5 days' }) };
});

import OrganizationCards from './OrganizationCards';

const page = (objects: unknown[]) => ({ objects, totalRecords: objects.length });
const open = () => render(<MemoryRouter><OrganizationCards /></MemoryRouter>);

describe('OrganizationCards', () => {
  beforeEach(() => {
    clearInsights();
    api.getInsights.mockImplementation((view: string) => Promise.resolve(view === 'Attention'
      ? insightsReport('Attention', { attentionActs: countValue(6, 'attentionActs') }, [], [comparison('attentionActs', countValue(9, 'attentionActs'), countValue(6, 'attentionActs'), 'NotCompared'), comparison('attentionPerChange', ratioValue(9, 5, 1, 3), ratioValue(6, 5, 0.5, 2.5), 'NoMeasurableChange')])
      : insightsReport('People', { firstPassRate: rateValue(60, 80, 0.64, 0.83) }, [insightTableOf('by_employee', ['firstPassRate'], [insightRow('emp_1', { firstPassRate: rateValue(6, 20, 0.15, 0.52) }, { name: 'Scout' })])])));
    api.enumerateSecrets.mockResolvedValue(page([]));
    api.enumerateFreezes.mockResolvedValue(page([]));
  });

  it('puts this week beside last week and names who needs a look', async () => {
    open();
    expect(await screen.findByRole('link', { name: 'Attention this week 6 acts Last week: 9 For each shipped change: No measurable change yet' })).toHaveAttribute('href', '/insights?tab=attention');
    expect(await screen.findByText('Look at Scout')).toBeInTheDocument();
    expect(screen.queryByText('Frozen work')).toBeNull();
    expect(screen.queryByText('Keys that expire')).toBeNull();
  });

  it('shows what is frozen and the key that expires first, never one that is far away', async () => {
    const days = (count: number) => new Date(Date.now() + count * 86400000).toISOString();
    api.enumerateFreezes.mockResolvedValue(page([{ id: 'frz_1', reason: 'Too many rounds.' }]));
    api.enumerateSecrets.mockResolvedValue(page([{ id: 'sec_1', name: 'npm', expiresUtc: days(5) }, { id: 'sec_2', name: 'nuget', expiresUtc: days(60) }]));
    open();
    expect(await screen.findByText('1 freeze')).toBeInTheDocument();
    expect(screen.getByText('1 key')).toBeInTheDocument();
    expect(screen.getByText('First: npm, in 5 days')).toBeInTheDocument();
  });

  it('is left out when nothing can be read', async () => {
    api.getInsights.mockRejectedValue(new Error('no'));
    const { container } = open();
    await new Promise((done) => setTimeout(done, 20));
    expect(container).toBeEmptyDOMElement();
  });
});
