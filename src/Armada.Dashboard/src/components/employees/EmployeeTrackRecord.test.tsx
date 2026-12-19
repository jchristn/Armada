import { render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getEmployeeTrackRecord } from 'armada-ai-client';
import type { Employee, EmployeeTrackRecordReport, ReviewerDetection } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';
import EmployeeTrackRecord from './EmployeeTrackRecord';

vi.mock('armada-ai-client', async (importOriginal) => ({ ...(await importOriginal<typeof import('armada-ai-client')>()), getEmployeeTrackRecord: vi.fn() }));
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en', formatDateTime: (v: string) => v, formatRelativeTime: () => 'yesterday',
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const auth = vi.hoisted(() => ({ isAdmin: false, isTenantAdmin: true }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => auth }));

const judge = { id: 'emp_1', name: 'Judge', duties: ['Judge'], status: 'Active', runtimeKind: 'Captain', currentRevisionId: 'erv_2' } as unknown as Employee;
const row = (over: Partial<ReviewerDetection> = {}): ReviewerDetection => ({
  employeeId: 'emp_1', duty: 'Judge', captainId: 'cpt_1', modelIdentity: 'model:gpt-6.1', revisionId: 'erv_1', defectiveChanges: 8, cleanChanges: 8, unreviewed: 2, falseFindings: 0,
  detectionRate: { count: 15, of: 15, rate: 1, lower: 0.796, upper: 1 }, falsePositiveRate: { count: 0, of: 0, rate: null, lower: null, upper: null },
  firstReviewUtc: '2026-12-01T00:00:00Z', lastReviewUtc: '2026-12-02T00:00:00Z', ...over,
});
const report = (over: Partial<EmployeeTrackRecordReport> = {}): EmployeeTrackRecordReport => ({
  employeeId: 'emp_1', employeeName: 'Judge', records: [], detection: [], findings: { raised: 0, upheld: 0, notUpheld: 0, unsettled: 0 }, precision: { count: 0, of: 0, rate: null, lower: null, upper: null }, ...over,
});
const show = (employee = judge) => render(<MemoryRouter><EmployeeTrackRecord employee={employee} captainName={() => 'Ada'} /></MemoryRouter>);

describe('EmployeeTrackRecord', () => {
  beforeEach(() => { auth.isTenantAdmin = true; vi.mocked(getEmployeeTrackRecord).mockResolvedValue(report()); });

  it('says in words that nothing was measured, and offers to measure', async () => {
    show();
    expect(await screen.findByText('Nobody has measured yet how well this employee catches defects.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Measure it' })).toBeInTheDocument();
    expect(screen.queryByText('0%')).toBeNull();
  });

  it('shows a range for few samples, what is missing, and that the definition changed since', async () => {
    vi.mocked(getEmployeeTrackRecord).mockResolvedValue(report({ detection: [row()], findings: { raised: 4, upheld: 2, notUpheld: 1, unsettled: 1 }, precision: { count: 2, of: 4, rate: 0.5, lower: 0.15, upper: 0.85 } }));
    show();
    const table = await screen.findByRole('table', { name: 'Track record' });
    expect(within(table).getByText('80% to 100%')).toBeInTheDocument();
    expect(within(table).getByText('15 of 15, too few to be sure')).toBeInTheDocument();
    expect(within(table).getByText('Not measured')).toBeInTheDocument();
    expect(within(table).getByText('Earlier definition')).toBeInTheDocument();
    expect(within(table).getByRole('link', { name: 'Ada' })).toHaveAttribute('href', '/captains/cpt_1');
    expect(screen.getByText('Changes without an answer: 2. They count in neither number.')).toBeInTheDocument();
    expect(screen.getByText('15% to 85%')).toBeInTheDocument();
    expect(screen.getByText('Not settled yet: 1. Until then they count as not held up.')).toBeInTheDocument();
  });

  it('offers no measurement to somebody without the right, or for an employee that checks nothing', async () => {
    auth.isTenantAdmin = false;
    const { unmount } = show();
    await screen.findByText(/Nobody has measured/);
    expect(screen.queryByRole('button', { name: 'Measure it' })).toBeNull();
    unmount();
    auth.isTenantAdmin = true;
    show({ ...judge, duties: ['Build'] } as Employee);
    expect(await screen.findByText('This employee has finished no work yet, so there is nothing to show.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Measure it' })).toBeNull();
  });
});
