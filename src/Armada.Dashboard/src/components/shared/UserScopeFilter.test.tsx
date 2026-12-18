import { nextToken, pageOf } from '../../test/asPage';
import { render, screen, waitFor, within } from '@testing-library/react';
import UserScopeFilter from './UserScopeFilter';
import { listUsers } from 'armada-ai-client';

vi.mock('armada-ai-client', () => ({ listUsers: vi.fn() }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: true, isTenantAdmin: true }) }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text }) }));

describe('UserScopeFilter', () => {
  it('offers every user, not the first page of 10', async () => {
    const total = 1203;
    vi.mocked(listUsers).mockImplementation(async (params) => {
      const pageSize = Math.min(params?.maxResults ?? 10, 1000);
      const pageNumber = pageOf(params);
      const start = (pageNumber - 1) * pageSize;
      const objects = Array.from({ length: Math.max(0, Math.min(pageSize, total - start)) }, (_, i) => ({
        id: `usr_${start + i}`, tenantId: 'ten', email: `user${start + i}@example.com`, firstName: null, lastName: null,
      }));
      return { success: true, totalRecords: total, totalMs: 1, objects, continuationToken: nextToken(pageNumber, Math.ceil(total / pageSize)) } as never;
    });
    render(<UserScopeFilter value="" onChange={() => {}} />);
    const select = screen.getByRole('combobox', { name: 'View records for a specific user' });
    await waitFor(() => expect(within(select).getAllByRole('option')).toHaveLength(total + 1));
  });
});
