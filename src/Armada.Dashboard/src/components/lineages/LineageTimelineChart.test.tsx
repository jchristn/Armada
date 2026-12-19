import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ enumerateLineageTimeline: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  const value = { t, locale: 'en', formatDateTime: (utc: string) => utc };
  return { useLocale: () => value };
});

import LineageTimelineChart from './LineageTimelineChart';

const base = { lineageId: 'lin_1', state: 'Complete', hop: null, depth: null };
const ENTRIES = [
  { ...base, kind: 'Mission', id: 'msn_1', employeeId: 'emp_1', employeeName: 'Scout', label: 'Fix the build', hop: 2, startUtc: '2026-12-18T09:00:00Z', endUtc: '2026-12-18T09:30:00Z' },
  { ...base, kind: 'Guard', id: 'grd_1', employeeId: 'emp_1', employeeName: 'Scout', label: 'ReviewRounds', startUtc: '2026-12-18T09:40:00Z', endUtc: '2026-12-18T09:40:00Z' },
];
const open = () => render(<MemoryRouter><LineageTimelineChart lineageId="lin_1" /></MemoryRouter>);

it('draws a bar for a mission, a mark for a limit and the hand-over, names what it draws, and has a table', async () => {
  api.enumerateLineageTimeline.mockResolvedValue({ objects: ENTRIES, totalRecords: 2, totalPages: 1 });
  open();
  const picture = await screen.findByRole('img', { name: 'Who worked when' });
  expect(picture.querySelectorAll('g rect')).toHaveLength(1);
  expect(within(picture).getByText('2')).toBeInTheDocument();
  const legend = screen.getAllByRole('listitem').map((item) => item.textContent);
  expect(legend).toEqual(['Mission', 'Stopped by a limit', '1Handed over, with the hands so far']);
  await userEvent.click(screen.getByRole('button', { name: 'Table' }));
  expect(screen.getByRole('link', { name: 'Fix the build' })).toHaveAttribute('href', '/missions/msn_1');
  expect(screen.getByText('Limit: too many review rounds')).toBeInTheDocument();
  expect(screen.getByText('30 min 0 s')).toBeInTheDocument();
});

it('is left out of a lineage where nothing happened yet', async () => {
  api.enumerateLineageTimeline.mockResolvedValue({ objects: [], totalRecords: 0, totalPages: 0 });
  const { container } = open();
  await new Promise((done) => setTimeout(done, 20));
  expect(container).toBeEmptyDOMElement();
});
