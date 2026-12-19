import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';

vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), enumerateLineages: () => Promise.resolve({ objects: [], totalRecords: 0, pageSize: 25, pageNumber: 1, totalPages: 0 }) }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => undefined }));
vi.mock('../../lib/useEmployeeNames', () => ({ useEmployeeNames: () => () => null }));
vi.mock('../../lib/useUserNames', () => ({ useUserNames: () => () => null }));

vi.mock('../../context/LocaleContext', () => {
  const value = { t: (text: string) => text, locale: 'en', formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc };
  return { useLocale: () => value };
});

import LineageList from './LineageList';

it('opens the lineage whose ID was pasted from a log line', async () => {
  render(<MemoryRouter><Routes><Route path="/" element={<LineageList />} /><Route path="/lineages/:id" element={<p>The page of a lineage</p>} /></Routes></MemoryRouter>);
  await userEvent.type(screen.getByRole('textbox', { name: 'Open a lineage by its ID' }), ' lin_abc {Enter}');
  expect(await screen.findByText('The page of a lineage')).toBeInTheDocument();
});
