/** AG-11.11: a failed mission's card on the phone names the vessel and the employee, as the dashboard's does. */
import { screen } from '@testing-library/react-native';
import type { InboxItem } from 'armada-ai-client/types/models';
import { ApprovalCard } from '../components/approvals/ApprovalCard';
import { renderScreen } from '../test/screen';

jest.mock('armada-ai-client', () => ({
  ...require('../test/operationsClient').operationsClientMockFactory(),
}));
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());

const FAILED = {
  id: 'msn_9', kind: 'failed', tier: 'Problem', severity: 'Warning', title: 'Failed: Add tests', detail: 'The tests failed.', entityType: 'mission', entityId: 'msn_9',
  href: '/missions/msn_9', options: ['restart'], vesselId: 'vsl_1', vesselName: 'storefront', employeeId: 'emp_1', employeeName: 'Software Engineer',
} as unknown as InboxItem;

describe('a failed mission card', () => {
  it('names its vessel and employee', async () => {
    await renderScreen(<ApprovalCard item={FAILED} onChanged={jest.fn()} />);
    expect(screen.getByText('Vessel storefront · Employee Software Engineer')).toBeTruthy();
  });

  it('says nothing more when the item names neither', async () => {
    await renderScreen(<ApprovalCard item={{ ...FAILED, vesselName: null, employeeName: null } as unknown as InboxItem} onChanged={jest.fn()} />);
    expect(screen.queryByText(/^Vessel /)).toBeNull();
  });
});
