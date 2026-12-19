import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { EmployeeRevision } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';
import { clearInsights } from '../../lib/useInsights';
import { comparison, rateValue } from '../../test/insightFixtures';

const api = vi.hoisted(() => ({ getEmployeeRevisionEffect: vi.fn(), getInsightsDefinitions: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, locale: 'en' }) };
});

import RevisionEffectSection from './RevisionEffectSection';

const revision = (number: number) => ({ id: `erv_${number}`, employeeId: 'emp_1', number }) as EmployeeRevision;

describe('RevisionEffectSection', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    clearInsights();
    api.getInsightsDefinitions.mockResolvedValue([{ id: 'firstPassRate', name: 'First-pass rate', text: '' }]);
    api.getEmployeeRevisionEffect.mockResolvedValue({ employeeId: 'emp_1', number: 3, previousNumber: 2, measures: [comparison('firstPassRate', rateValue(10, 40, 0.14, 0.4), rateValue(36, 40, 0.77, 0.96), 'Better')], trials: [] });
  });

  it('says whether the revision helped, with both values and the verdict in words', async () => {
    render(<RevisionEffectSection revision={revision(3)} />);
    expect(await screen.findByText('Yes. Better: First-pass rate.')).toBeInTheDocument();
    expect(screen.getByRole('row', { name: 'First-pass rate 10 of 40 (25%, 14 to 40) 36 of 40 (90%, 77 to 96) Better' })).toBeInTheDocument();
    expect(screen.getByRole('img', { name: /Before 10 of 40 .*After 36 of 40/ })).toBeInTheDocument();
  });

  it('compares with an earlier revision when asked', async () => {
    render(<RevisionEffectSection revision={revision(3)} />);
    await userEvent.selectOptions(await screen.findByLabelText('Compare with'), '1');
    await waitFor(() => expect(api.getEmployeeRevisionEffect).toHaveBeenLastCalledWith('emp_1', 3, 1));
  });

  it('asks for nothing for the first revision', () => {
    const { container } = render(<RevisionEffectSection revision={revision(1)} />);
    expect(container).toBeEmptyDOMElement();
    expect(api.getEmployeeRevisionEffect).not.toHaveBeenCalled();
  });
});
