import type { VoyageCancelResult } from 'armada-ai-client/types/models';
import { translateTemplate } from '@dashboard/i18n/runtime';
import { voyageRemainder } from '../screens/operations/voyageRemainder';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const result = (more: Partial<VoyageCancelResult>) => ({ cancelledMissions: 1, notCancelledMissions: 0, firstNotCancelledReason: null, continuingMissions: 0, continuing: [], ...more }) as unknown as VoyageCancelResult;

it('names the missions that go on after a cancel, and is silent when everything stopped', () => {
  expect(voyageRemainder(t, result({}))).toBeNull();
  const said = voyageRemainder(t, result({ continuingMissions: 2, continuing: [{ id: 'msn_1', title: 'Wire the gate', status: 'InProgress' }] as never, notCancelledMissions: 1, firstNotCancelledReason: 'It is landing.' }));
  expect(said).toMatch(/^2 missions go on/);
  expect(said).toContain('\n- Wire the gate\nAnd one more.');
  expect(said).toContain('One waiting mission could not be cancelled. Try again. It is landing.');
});

it('adds up several cancels', () => {
  const one = result({ continuingMissions: 1, continuing: [{ id: 'msn_1', title: 'Wire the gate', status: 'InProgress' }] as never });
  const two = result({ continuingMissions: 2, continuing: [{ id: 'msn_2', title: '', status: 'Review' }] as never });
  expect(voyageRemainder(t, one, null, two)).toMatch(/^3 missions go on[\s\S]*\n- Wire the gate\n- msn_2\nAnd one more\.$/);
  expect(voyageRemainder(t, result({}), null)).toBeNull();
});
