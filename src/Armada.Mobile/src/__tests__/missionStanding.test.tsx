import AsyncStorage from '@react-native-async-storage/async-storage';
import { screen } from '@testing-library/react-native';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import * as client from 'armada-ai-client';
import type { Mission, MissionAssignmentBlocker, MissionStanding } from 'armada-ai-client/types/models';
import { LocaleProvider } from '../i18n/LocaleContext';
import { MissionDetail } from '../screens/operations/MissionDetail';
import { PREF_KEYS } from '../storage/prefs';
import { page } from '../test/operationsClient';
import { setMockParams } from '../test/routerMock';
import { renderScreen } from '../test/screen';
import catalog from './support/catalog';

jest.mock('armada-ai-client', () => ({
  ...require('../test/operationsClient').operationsClientMockFactory(),
  listCheckRuns: jest.fn(async () => ({ objects: [], totalRecords: 0 })),
  listDeployments: jest.fn(async () => ({ objects: [], totalRecords: 0 })),
}));
jest.mock('expo-router', () => require('../test/routerMock').routerMockFactory());

const api = client as jest.Mocked<typeof client>;
const NO_STAGE = 'None of the {{count}} stages after it can run.';
const MERGE = 'Merge the pull request: {{url}}';
/** The shipped German with two of the server's sentences, so the test does not depend on which ones the catalog has. */
const withSentences: I18nCatalog = {
  ...catalog,
  locales: { de: { ...catalog.locales.de, phrases: { ...catalog.locales.de.phrases, [NO_STAGE]: 'Keine der {{count}} Stufen danach kann laufen.', [MERGE]: 'Pull Request mergen: {{url}}' } } },
};
const german = (key: string) => catalog.locales.de.phrases![key];

/** What the server sends for a finished stage whose follower was cancelled. */
const CANCELLED_FOLLOWER: MissionStanding = {
  reason: 'The stage after it was cancelled.', reasonKey: 'The stage after it was cancelled.', reasonParams: null,
  nextStep: 'Restart that stage, or cancel this one', nextStepKey: 'Restart that stage, or cancel this one', nextStepParams: null,
  command: 'armada mission restart msn_2',
};

function mission(overrides: Partial<Mission> = {}): Mission {
  return {
    id: 'msn_1', tenantId: null, userId: null, voyageId: 'vyg_1', vesselId: 'vsl_1', captainId: null, title: 'Build it', status: 'WorkProduced',
    priority: 100, parentMissionId: null, employeeName: null, dependsOnMissionId: null, branchName: 'armada/msn_1', dockId: null,
    processId: null, prUrl: null, commitHash: null, failureReason: null, requiresReview: false, reviewDenyAction: 'RetryStage',
    reviewComment: null, reviewedByUserId: null, reviewRequestedUtc: null, reviewedUtc: null, createdUtc: '2026-10-07T10:00:00Z',
    startedUtc: null, completedUtc: null, totalRuntimeMs: null, lastUpdateUtc: '2026-10-07T10:00:00Z', description: 'Do the thing',
    mode: 'Implementation', diffSnapshot: null, ...overrides,
  };
}

function blocker(overrides: Partial<MissionAssignmentBlocker> = {}): MissionAssignmentBlocker {
  return {
    reason: 'CaptainConcurrencyLimit', summary: 'The captain has no free slots.', untilUtc: null, dependsOnMissionId: null,
    blockingMissionIds: [], captains: [], computedUtc: '', advice: [], ...overrides,
  };
}

async function show(shown: Mission, locale = 'en') {
  await AsyncStorage.setItem(PREF_KEYS.locale, JSON.stringify(locale));
  api.getMission.mockResolvedValue(shown);
  await renderScreen(<LocaleProvider serverUrl={null} bundledCatalog={() => withSentences}><MissionDetail id="msn_1" /></LocaleProvider>);
  await screen.findByTestId('mission-overview');
}

beforeEach(async () => {
  await AsyncStorage.clear();
  setMockParams({});
  api.listVessels.mockResolvedValue(page([{ id: 'vsl_1', name: 'api' }] as never));
  api.listCaptains.mockResolvedValue(page([]));
  api.getMissionLandingPreview.mockResolvedValue(null as never);
});

describe('the reason and the next step of a mission', () => {
  it('says why a finished stage rests when the stage after it was cancelled', async () => {
    await show(mission({ standing: CANCELLED_FOLLOWER }));
    expect(screen.getByTestId('mission-standing-reason')).toHaveTextContent('ReasonThe stage after it was cancelled.');
    expect(screen.getByTestId('mission-standing-next')).toHaveTextContent('Next stepRestart that stage, or cancel this one');
    expect(screen.getByTestId('mission-standing-command')).toHaveTextContent('armada mission restart msn_2');
    expect(screen.getByTestId('mission-description')).toHaveTextContent('Do the thing');
  });

  it('shows only the next step when there is no reason and no command', async () => {
    await show(mission({ status: 'InProgress', standing: { nextStep: 'The captain works on it' } }));
    expect(screen.getByTestId('mission-standing-next')).toHaveTextContent('Next stepThe captain works on it');
    expect(screen.queryByTestId('mission-standing-reason')).toBeNull();
    expect(screen.queryByTestId('mission-standing-command')).toBeNull();
  });

  it('does not repeat the summary of the assignment blocker', async () => {
    await show(mission({
      status: 'Pending', assignmentBlocker: blocker(),
      standing: { reason: 'The captain has no free slots.', nextStep: 'Starts when a captain takes it', nextStepKey: 'Starts when a captain takes it' },
    }));
    expect(screen.getAllByText('The captain has no free slots.')).toHaveLength(1);
    expect(screen.queryByTestId('mission-standing-reason')).toBeNull();
    expect(screen.getByTestId('mission-standing-next')).toHaveTextContent('Next stepStarts when a captain takes it');
  });

  it('shows no second card when the blocker already gives the reason and the advice', async () => {
    await show(mission({
      status: 'Pending', assignmentBlocker: blocker({ advice: [{ text: 'Review this captain capacity.', action: null }] }),
      standing: { reason: 'The captain has no free slots.', nextStep: 'Review this captain capacity.' },
    }));
    expect(screen.getByTestId('mission-assignment-blocker')).toBeTruthy();
    expect(screen.getAllByText('Review this captain capacity.')).toHaveLength(1);
    expect(screen.queryByTestId('mission-standing')).toBeNull();
  });

  it('keeps the reason when the blocker is not shown for the status', async () => {
    await show(mission({
      status: 'Blocked', assignmentBlocker: blocker(),
      standing: { reason: 'The captain has no free slots.', nextStep: 'See the mission' },
    }));
    expect(screen.queryByTestId('mission-assignment-blocker')).toBeNull();
    expect(screen.getByTestId('mission-standing-reason')).toHaveTextContent('ReasonThe captain has no free slots.');
  });

  it.each([['a finished mission', null], ['an older server', undefined]])('shows nothing new for %s', async (_name, standing) => {
    await show(mission({ status: 'Complete', standing }));
    expect(screen.getByTestId('mission-description')).toBeTruthy();
    expect(screen.queryByTestId('mission-standing')).toBeNull();
    expect(screen.queryByText('Next step')).toBeNull();
  });

  it('translates the labels and both sentences, with their values', async () => {
    await show(mission({
      standing: {
        reason: 'None of the 2 stages after it can run.', reasonKey: NO_STAGE, reasonParams: { count: '2' },
        nextStep: 'Merge the pull request: https://git.test/1', nextStepKey: MERGE, nextStepParams: { url: 'https://git.test/1' },
      },
    }), 'de');
    expect(await screen.findByText('Keine der 2 Stufen danach kann laufen.')).toBeTruthy();
    expect(screen.getByText('Pull Request mergen: https://git.test/1')).toBeTruthy();
    expect(screen.getByText(german('Reason'))).toBeTruthy();
    expect(screen.getByText(german('Next step'))).toBeTruthy();
  });

  it('shows the English text for a key it does not know', async () => {
    await show(mission({
      standing: { reason: 'A newer reason for 3 stages.', reasonKey: 'standing.newer.{{count}}', reasonParams: { count: '3' }, nextStep: 'A newer next step.', nextStepKey: 'standing.newer.next' },
    }), 'de');
    expect(await screen.findByText(german('Next step'))).toBeTruthy();
    expect(screen.getByText('A newer reason for 3 stages.')).toBeTruthy();
    expect(screen.getByText('A newer next step.')).toBeTruthy();
    expect(screen.queryByText(/standing\.newer/)).toBeNull();
  });
});
