import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import type { Release } from 'armada-ai-client/types/models';

const api = vi.hoisted(() => ({ getReleaseRun: vi.fn(), listPublishIntents: vi.fn(), getReleaseWorkflow: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1' } }, isAdmin: true, isTenantAdmin: true }) }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../../lib/useRegistries', () => ({ useRegistries: () => [] }));
vi.mock('../../lib/useUserNames', () => ({ useUserNames: () => () => null }));
vi.mock('../../lib/useEmployeeNames', () => ({ useEmployeeNames: () => () => null }));
vi.mock('./ReleasePropagations', () => ({ default: () => null }));
vi.mock('./ReleaseRecord', () => ({ default: () => null }));
vi.mock('../approvals/ReleaseApprovalCard', () => ({ default: ({ approvalId }: { approvalId: string }) => <div>card {approvalId}</div> }));

import ReleasePipeline from './ReleasePipeline';

describe('ReleasePipeline', () => {
  it('shows the card the release waits for, not the settled one of an old link', async () => {
    api.getReleaseRun.mockResolvedValue({ releaseId: 'rel_1', stage: 'ApproveVersion', state: 'WaitingForPerson', approvalId: 'rap_new', packages: [], conditions: [] });
    api.listPublishIntents.mockResolvedValue({ objects: [], totalRecords: 0, totalPages: 1 });
    render(<MemoryRouter><ReleasePipeline release={{ id: 'rel_1', vesselId: 'vsl_1' } as Release} approvalId="rap_old" /></MemoryRouter>);
    expect(await screen.findByText('card rap_new')).toBeInTheDocument();
    expect(screen.queryByText('card rap_old')).not.toBeInTheDocument();
  });
});
