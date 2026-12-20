import { readFileSync } from 'fs';
import { join } from 'path';
import { fireEvent, screen, waitFor } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { StandingApproval } from 'armada-ai-client/types/models';
import catalog from '@armada-i18n/armada.json';
import { STANDING_ACT_TEXT, STANDING_SCOPE_TEXT } from '@dashboard/lib/standingApprovals';
import { StandingApprovalsTab } from '../screens/system/StandingApprovalsTab';
import { renderW4, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());
const api = client as jest.Mocked<typeof client>;
const page = <T,>(objects: T[]) => ({ objects, totalRecords: objects.length }) as never;
const approval = { id: 'sap_1', tenantId: 'default', scope: 'Employee', employeeId: 'emp_1', acts: ['StoreCommand'], reason: null, grantedByUserId: 'usr_1', grantedByServerAdmin: false, createdUtc: '2026-12-19T10:00:00Z', revokedUtc: null, revokedByUserId: null, lastUsedUtc: null, useCount: 0, active: true } as StandingApproval;

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.enumerateEmployees.mockResolvedValue(page([{ id: 'emp_1', name: 'Builder' }]));
});

it('says what auto-approve allows, lists one, and revokes it after a question', async () => {
  api.enumerateStandingApprovals.mockResolvedValue(page([approval]));
  api.revokeStandingApproval.mockResolvedValue({ ...approval, active: false });
  await renderW4(<StandingApprovalsTab />, 'tenantAdmin');
  expect(await screen.findByText(/approved at once in your name/)).toBeOnTheScreen();
  expect(await screen.findByText(/Store commands to run later on your hosts/)).toBeOnTheScreen();
  await fireEvent.press(screen.getByTestId('standing-approval-sap_1-swipe-revoke'));
  expect(api.revokeStandingApproval).not.toHaveBeenCalled();
  await fireEvent.press(await screen.findByTestId('standing-approval-confirm-confirm'));
  await waitFor(() => expect(api.revokeStandingApproval).toHaveBeenCalledWith('sap_1'));
});

it('has its words in every locale', () => {
  const text = readFileSync(join(__dirname, '..', 'screens', 'system', 'StandingApprovalsTab.tsx'), 'utf8');
  const keys = [...text.matchAll(/\bt\(\s*'((?:[^'\\]|\\.)*)'/g)].map((m) => m[1].replace(/\\'/g, "'"));
  keys.push(...Object.values(STANDING_ACT_TEXT), ...Object.values(STANDING_SCOPE_TEXT), 'Auto-approve');
  const locales = (catalog as unknown as { locales: Record<string, { terms?: Record<string, string>; phrases?: Record<string, string> }> }).locales;
  const missing = ['es', 'zh-Hans', 'zh-Hant', 'yue-Hant', 'ja', 'de', 'fr', 'it'].flatMap((code) => keys.filter((key) => !(locales[code]?.phrases?.[key] ?? locales[code]?.terms?.[key])).map((key) => `${code}: ${key}`));
  expect(missing).toEqual([]);
});
