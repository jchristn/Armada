import { readFileSync } from 'fs';
import { join } from 'path';
import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import catalog from '@armada-i18n/armada.json';
import * as client from 'armada-ai-client';
import type { InboxItem, PackageRegistry, Propagation, PublishIntent, ReleaseApproval, ReleaseRun } from 'armada-ai-client/types/models';
import * as releases from '@dashboard/lib/releases';
import { REGISTRY_PERMANENCE_TEXT, REGISTRY_WITHDRAWAL_TEXT, TAG_PERMANENCE_TEXT } from '@dashboard/lib/registries';
import { RELEASE_SERVER_SENTENCES } from '@dashboard/lib/releaseAnswer';
import { decideApproval } from '../approvals/actions';
import { readItemState } from '../approvals/decisions';
import { NeedsYouScreen } from '../screens/NeedsYouScreen';
import { ApprovalCard, InterventionCard } from '../components/approvals/ApprovalCard';
import { CATEGORY_TEXT } from '../push/categoryLabels';
import { ACTIONABLE_KINDS, parsePushData } from '../push/payload';
import { ReleaseProgress } from '../screens/delivery/ReleaseProgress';
import { emit, page, renderW4, renderW4Routes, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());

const api = client as jest.Mocked<typeof client>;
const NOW = '2026-12-18T10:00:00Z';

const line = (ordinal: number, kind: ReleaseApproval['lines'][number]['kind'], label: string, detail: string | null = null, reference: string | null = null) => ({ approvalId: 'rap_1', ordinal, kind, label, detail, reference });

function approval(over: Partial<ReleaseApproval> = {}): ReleaseApproval {
  return {
    id: 'rap_1', tenantId: 'ten_1', releaseId: 'rel_1', vesselId: 'vsl_1', kind: 'Version', state: 'Open', currentVersion: '1.4.2', proposedVersion: '1.5.0', proposedBump: 'Minor', reason: '1 feature was added and nothing breaks callers.',
    firstRelease: false, permanenceNote: 'NuGet: the server says so.', createdUtc: NOW, lastUpdateUtc: NOW,
    lines: [
      line(0, 'Alternative', '1.4.3', 'x', 'Patch'), line(1, 'Alternative', '1.5.0', 'x', 'Minor'), line(2, 'Alternative', '2.0.0', 'x', 'Major'), line(3, 'Package', 'Acme.Widgets', 'nuget.org (NuGet)', 'reg_1'),
      line(4, 'File', 'src/Acme.csproj'), line(5, 'Feature', 'feat: blue widgets'), ...Array.from({ length: 7 }, (_, i) => line(6 + i, 'Fix', `fix: number ${i}`)), line(20, 'Note', 'More changes', '12 more changes are not listed here.'),
    ],
    ...over,
  };
}

const registry = { id: 'reg_1', name: 'nuget.org', kind: 'NuGet' } as PackageRegistry;

function run(over: Partial<ReleaseRun> = {}): ReleaseRun {
  return {
    releaseId: 'rel_1', tenantId: 'ten_1', userId: 'usr_1', vesselId: 'vsl_1', stage: 'Publish', state: 'Running', dryRun: false, proposedVersion: '1.5.0', approvedVersion: '1.5.0', publishAttempts: 0, publishConsent: false, confirmAttempts: 0,
    createdUtc: NOW, lastUpdateUtc: NOW, stageEnteredUtc: NOW, message: null, packages: [{ releaseId: 'rel_1', ordinal: 0, registryId: 'reg_1', package: 'Acme.Widgets', fileName: 'a.nupkg', sizeBytes: 1, verified: true }], ...over,
  } as ReleaseRun;
}

const ITEM = { kind: 'release_approval', severity: 'Warning', title: 'Release of Widgets', detail: 'Approve it', entityType: 'release_approval', entityId: 'rap_1', id: 'rap_1', href: '/releases/rel_1?approval=rap_1' } as InboxItem;

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.listRegistries.mockResolvedValue(page([registry]) as never);
  api.listPublishIntents.mockResolvedValue(page([]) as never);
  api.listPropagations.mockResolvedValue(page([]) as never);
  api.getReleaseWorkflow.mockRejectedValue(new client.ApiError('none', 404, null));
  api.getReleaseApproval.mockResolvedValue(approval());
  api.approveRelease.mockResolvedValue(approval({ state: 'Approved' }));
  api.rejectRelease.mockResolvedValue(approval({ state: 'Rejected' }));
});

const show = async (onChanged = jest.fn()) => {
  await renderW4(<ApprovalCard item={ITEM} onChanged={onChanged} />);
  await waitFor(() => expect(screen.getByTestId('release-approval-rap_1')).toBeOnTheScreen());
  return onChanged;
};

describe('release approval card', () => {
  it('shows the number, the alternatives, what changed, where the packages go and what cannot be undone', async () => {
    await show();
    expect(screen.getByRole('header', { name: '1.5.0' })).toBeOnTheScreen();
    expect(screen.getByText('The last release is 1.4.2.')).toBeOnTheScreen();
    expect(screen.getByTestId('release-version-1.5.0').props.accessibilityState.checked).toBe(true);
    expect(screen.getByTestId('release-version-2.0.0')).toHaveTextContent(/If something breaks callers\./);
    expect(screen.getByTestId('release-packages')).toHaveTextContent(/Acme\.Widgets.*nuget\.org/);
    expect(screen.getByTestId('release-changes-Feature')).toHaveTextContent(/blue widgets/);
    expect(screen.queryByText('fix: number 6')).toBeNull();
    await act(async () => { fireEvent.press(screen.getByTestId('release-changes-Fix-all')); });
    expect(screen.getByText('fix: number 6')).toBeOnTheScreen();
    expect(screen.getByText('12 more changes are not listed here.')).toBeOnTheScreen();
    expect(screen.getByTestId('release-permanence')).toHaveTextContent(/cannot be undone.*NuGet: A version of this package can never be replaced/);
  });

  it('keeps the warning of the Admiral when the registries cannot be read', async () => {
    api.listRegistries.mockRejectedValue(new client.ApiError('no', 403, null));
    await show();
    expect(screen.getByTestId('release-permanence')).toHaveTextContent(/the server says so/);
  });

  it('asks the device for the person again before every approval, and approves the number that was picked', async () => {
    const order: string[] = [];
    api.clearElevation.mockImplementation(() => { order.push('forget the proof'); });
    api.approveRelease.mockImplementation(async (_id, answer) => { order.push(`approve ${answer?.version}`); return approval({ state: 'Approved' }); });
    const changed = await show();
    await act(async () => { fireEvent.press(screen.getByTestId('release-version-2.0.0')); });
    await act(async () => { fireEvent.press(screen.getByTestId('release-approve-rap_1')); });
    expect(api.approveRelease).not.toHaveBeenCalled();
    await act(async () => { fireEvent.press(screen.getByTestId('release-confirm-approval-confirm')); });
    await waitFor(() => expect(changed).toHaveBeenCalled());
    expect(order.slice(-2)).toEqual(['forget the proof', 'approve 2.0.0']);
  });

  it('takes another number only when it is a version', async () => {
    await show();
    await act(async () => { fireEvent.press(screen.getByTestId('release-version-another')); });
    await act(async () => { fireEvent.changeText(screen.getByTestId('release-version-typed'), 'soon'); });
    expect(screen.getByText('Type a version such as 1.4.0 or 2.0.0-rc.1.')).toBeOnTheScreen();
    expect(screen.getByTestId('release-approve-rap_1').props.accessibilityState.disabled).toBe(true);
    await act(async () => { fireEvent.changeText(screen.getByTestId('release-version-typed'), '1.6.0'); });
    expect(screen.getByTestId('release-approve-rap_1')).toHaveTextContent('Approve 1.6.0');
  });

  it('says that the question was asked again when more work landed', async () => {
    api.approveRelease.mockRejectedValue(new client.ApiError('This question was asked again.', 409, { code: 'Stale' }));
    const changed = await show();
    api.getReleaseApproval.mockResolvedValue(approval({ state: 'Stale' }));
    await act(async () => { fireEvent.press(screen.getByTestId('release-approve-rap_1')); });
    await act(async () => { fireEvent.press(screen.getByTestId('release-confirm-approval-confirm')); });
    await waitFor(() => expect(screen.getByTestId('release-approval-closed')).toHaveTextContent(/More work landed/));
    expect(screen.queryByTestId('release-approve-rap_1')).toBeNull();
    expect(changed).toHaveBeenCalled();
  });

  it('shows a withdrawal without versions to choose from, and denies with a reason', async () => {
    api.getReleaseApproval.mockResolvedValue(approval({ kind: 'Withdrawal', currentVersion: '1.5.0', proposedVersion: null, reason: 'It leaks.', lines: [line(0, 'Package', 'Acme.Widgets 1.5.0', 'nuget.org: unlist', 'reg_1')] }));
    await show();
    expect(screen.getByRole('header', { name: 'Withdraw 1.5.0' })).toBeOnTheScreen();
    expect(screen.queryByRole('radio')).toBeNull();
    expect(screen.getByTestId('release-permanence')).toHaveTextContent(/It is unlisted/);
    await act(async () => { fireEvent.press(screen.getByTestId('release-deny-rap_1')); });
    await act(async () => { fireEvent.changeText(screen.getByTestId('deny-reason'), 'Fix it forward'); });
    await act(async () => { fireEvent.press(screen.getByTestId('deny-confirm')); });
    await waitFor(() => expect(api.rejectRelease).toHaveBeenCalledWith('rap_1', { comment: 'Fix it forward' }));
    expect(api.clearElevation).not.toHaveBeenCalled();
  });

  it('is read and decided through its own routes', async () => {
    await expect(readItemState('release_approval', 'rap_1')).resolves.toMatchObject({ waiting: true });
    await decideApproval({ kind: 'release_approval', approvalId: 'rap_1' }, 'deny', { comment: 'no' });
    expect(api.rejectRelease).toHaveBeenCalledWith('rap_1', { comment: 'no' });
  });
});

describe('release progress', () => {
  const progress = () => renderW4Routes({ index: () => <ReleaseProgress releaseId="rel_1" title="Widgets" approvalId={null} canManage /> }, '/');

  it('says nothing about a release that is only a record', async () => {
    api.getReleaseRun.mockRejectedValue(new client.ApiError('none', 404, null));
    await progress();
    await waitFor(() => expect(api.getReleaseRun).toHaveBeenCalled());
    expect(screen.queryByTestId('release-progress')).toBeNull();
  });

  it('shows each step and package in words, why it stopped, and goes on when the person says so', async () => {
    api.getReleaseRun.mockResolvedValue(run({ state: 'WaitingForPerson', message: 'nuget.org holds another file.' }));
    api.listPublishIntents.mockResolvedValue(page([{ id: 'pin_1', registryId: 'reg_1', package: 'Acme.Widgets', state: 'Partial', reason: 'One part is missing.' } as PublishIntent]) as never);
    api.retryRelease.mockResolvedValue(run());
    const h = await progress();
    await waitFor(() => expect(screen.getByTestId('release-step-Publish')).toHaveTextContent(/Waits for a person/));
    expect(screen.getByTestId('release-step-Verify')).toHaveTextContent(/Done/);
    expect(screen.getByTestId('release-step-Confirm')).toHaveTextContent(/Later/);
    expect(screen.getByTestId('release-stopped')).toHaveTextContent(/holds another file/);
    expect(screen.getByTestId('release-run-packages')).toHaveTextContent(/Acme\.Widgets.*nuget\.org.*One part is missing.*Partly pushed/);
    await act(async () => { fireEvent.press(screen.getByTestId('release-accept')); });
    expect(screen.getByText(/You accept what stopped the release: nuget.org holds another file/)).toBeOnTheScreen();
    await act(async () => { fireEvent.press(screen.getByTestId('release-progress-confirm-confirm')); });
    await waitFor(() => expect(api.retryRelease).toHaveBeenCalledWith('rel_1', { accept: true }));
    api.getReleaseRun.mockResolvedValue(run({ state: 'Completed', stage: 'Finished' }));
    await emit(h, { type: 'release.progress' });
    await waitFor(() => expect(screen.getByTestId('release-step-Propagate')).toHaveTextContent(/Done/));
  });

  it('shows the question a release waits with, instead of one that is out of date', async () => {
    api.getReleaseRun.mockResolvedValue(run({ stage: 'ApproveVersion', state: 'WaitingForPerson', approvalId: 'rap_1', packages: [] }));
    await renderW4Routes({ index: () => <ReleaseProgress releaseId="rel_1" title="Widgets" approvalId="rap_old" canManage={false} /> }, '/');
    await waitFor(() => expect(screen.getByTestId('release-approval-rap_1')).toBeOnTheScreen());
    expect(screen.queryByTestId('release-retry')).toBeNull();
  });

  it('asks to take a published version back, and closes what was left for a person', async () => {
    api.getReleaseRun.mockResolvedValue(run({ state: 'Completed', stage: 'Finished' }));
    api.listPublishIntents.mockResolvedValue(page([{ id: 'pin_1', registryId: 'reg_1', package: 'Acme.Widgets', state: 'Confirmed' } as PublishIntent]) as never);
    api.listPropagations.mockResolvedValue(page([{ id: 'prg_1', leftForPersonCount: 1, targets: [{ vesselId: 'vsl_2', vesselName: 'App', state: 'LeftForPerson', holdReason: 'Cycle', message: 'server' }] } as unknown as Propagation]) as never);
    api.withdrawRelease.mockResolvedValue(approval({ kind: 'Withdrawal' }));
    await progress();
    await waitFor(() => expect(screen.getByTestId('release-propagation-prg_1')).toHaveTextContent(/App.*depend on each other.*Left for you/));
    await act(async () => { fireEvent.press(screen.getByTestId('release-settle')); });
    await waitFor(() => expect(api.settlePropagation).toHaveBeenCalledWith('prg_1'));
    await act(async () => { fireEvent.press(screen.getByTestId('release-withdraw')); });
    await act(async () => { fireEvent.changeText(screen.getByTestId('release-withdraw-reason'), ' It leaks. '); });
    await act(async () => { fireEvent.press(screen.getByTestId('release-withdraw-send')); });
    await waitFor(() => expect(api.withdrawRelease).toHaveBeenCalledWith('rel_1', { reason: 'It leaks.' }));
    await waitFor(() => expect(screen.getByTestId('release-approval-rap_1')).toBeOnTheScreen());
  });
});

describe('what a phone may do with keys and releases', () => {
  it('sends the person to a computer for a key that ends, and never offers a field for one', async () => {
    await renderW4(<InterventionCard item={{ ...ITEM, kind: 'key_expiry', entityType: 'secret', entityId: 'sec_1', title: 'The key ends', href: '/server?tab=vault&secret=sec_1' }} onChanged={jest.fn()} />);
    expect(screen.getByText(/A key is never typed or shown on a phone/)).toBeOnTheScreen();
    expect(screen.queryByRole('button', { name: /replace/i })).toBeNull();
    for (const file of ['components/approvals/ReleaseApprovalCard.tsx', 'screens/delivery/ReleaseProgress.tsx', 'screens/system/VaultTab.tsx']) {
      expect(readFileSync(join(__dirname, '..', file), 'utf8')).not.toMatch(/createSecret|rotateSecret|updateSecret|replaceSecret|revealSecret/);
    }
  });

  it('opens the release from a push, and never answers from one', () => {
    for (const kind of ['release_published', 'release_failed', 'release_approval']) {
      expect(parsePushData({ kind, entityId: 'rel_1', url: '/releases/rel_1?approval=rap_1', deviceId: 'pdv_1', category: kind === 'release_approval' ? 'ReleaseApproval' : 'ReleaseResult' })).toMatchObject({ kind, path: '/releases/rel_1?approval=rap_1' });
      expect(ACTIONABLE_KINDS).not.toContain(kind);
    }
    expect(parsePushData({ kind: 'key_expiry', entityId: 'sec_1', url: '/server?tab=vault&secret=sec_1', deviceId: 'pdv_1', category: 'KeyExpiry' })).toMatchObject({ path: '/server?tab=vault&secret=sec_1' });
  });

  it('reloads Needs You when a release asks', async () => {
    const h = await renderW4Routes({ index: () => <NeedsYouScreen /> }, '/');
    await emit(h, { type: 'release.approval' });
    expect(screen.getByTestId('inbox')).toBeOnTheScreen();
  });
});

it('every word of the release screens is in the 8 locales', () => {
  const locales = (catalog as unknown as { locales: Record<string, { terms: Record<string, string>; phrases: Record<string, string> }> }).locales;
  const literals = (path: string) => [...readFileSync(join(__dirname, '..', path), 'utf8').matchAll(/\bt\(\s*'((?:[^'\\]|\\.)*)'/g)].map((m) => m[1].replace(/\\'/g, "'"));
  const badges = [releases.RELEASE_RUN_BADGE, releases.PUBLISH_INTENT_BADGE, releases.PROPAGATION_TARGET_BADGE, releases.WORKFLOW_STATE_BADGE, releases.APPROVAL_STATE_BADGE].flatMap((map) => Object.values(map).map((badge) => badge.text));
  const keys = [
    ...literals('components/approvals/ReleaseApprovalCard.tsx'), ...literals('screens/delivery/ReleaseProgress.tsx'), ...literals('components/approvals/ApprovalCard.tsx'), ...badges,
    ...Object.values(releases.RELEASE_STAGE_TEXT).flatMap((stage) => [stage.name, stage.detail]), ...Object.values(releases.STAGE_STANDING_TEXT), ...Object.values(releases.PROPAGATION_HOLD_TEXT),
    ...RELEASE_SERVER_SENTENCES, ...Object.values(REGISTRY_PERMANENCE_TEXT), ...Object.values(REGISTRY_WITHDRAWAL_TEXT), TAG_PERMANENCE_TEXT, CATEGORY_TEXT.ReleaseResult.label, CATEGORY_TEXT.ReleaseResult.description,
  ];
  const missing = Object.entries(locales).filter(([code]) => code !== 'en').flatMap(([code, pack]) => [...new Set(keys)].filter((key) => !pack.phrases[key] && !pack.terms[key]).map((key) => `${code}: ${key}`));
  expect(missing).toEqual([]);
});
