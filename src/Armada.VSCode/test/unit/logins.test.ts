import * as assert from 'assert';
import { beforeEach, describe, it } from 'node:test';
import { ApiError } from '@dashboard/api/client';
import { isDashboardRoute, KIND_ROUTES, routeForId } from '../../src/surfaces/dashboard/routes';
import { dashboardHubs } from '../../src/surfaces/nav/navLayout';
import {
  buildCaptainTarget,
  captainLoginText,
  captainPickItem,
  captainTargetFields,
  CAPTAIN_TARGET_MODES,
  defaultStrict,
  describePreview,
  loginNeedsSignIn,
  runtimeLoginDescription,
  TARGET_FIELD_KEYS,
  targetFromForm,
} from '../../src/surfaces/ops/captainTargets';
import { OpsStore } from '../../src/surfaces/ops/opsStore';
import { CaptainsTreeProvider, OpsNode } from '../../src/surfaces/ops/opsTrees';
import { resourceCatalog } from '../../src/surfaces/resources/resourceCatalog';
import {
  adoptRuntimeLogin,
  createRuntimeLogin,
  deleteRuntimeLogin,
  discoverRuntimeLogins,
  getRuntimeLoginSignIn,
  listAllRuntimeLogins,
  listRuntimeLogins,
  pascalizeKeys,
  previewCaptainTarget,
  setRuntimeLoginApiKey,
  verifyRuntimeLogin,
} from '../../src/transport/hostClient';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const LOGIN = {
  Id: 'rlg_1', TenantId: 'ten_1', Name: 'Personal', Runtime: 'ClaudeCode', HarborId: null, Mode: 'ConfigDirectory', ConfigDirectory: '~/.armada/logins/personal',
  HasApiKey: false, AccountEmail: 'personal@example.com', Status: 'SignedIn', Active: true,
};

const signedInLogin = { id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostName: 'Admiral', mode: 'ConfigDirectory', accountEmail: 'personal@example.com', status: 'SignedIn', active: true };
const signedOutLogin = { ...signedInLogin, id: 'rlg_2', name: 'Work', accountEmail: 'work@example.net', status: 'SignedOut', hostName: 'build-mac' };

beforeEach(() => fake.reset());

describe('runtime logins host client', () => {
  it('lists logins with filters in the querystring and camelizes the page', async () => {
    const mock = useMock(new MockFetch().on('GET', '/api/v1/runtime-logins', { json: page([LOGIN]) }));
    const result = await listRuntimeLogins({ runtime: 'ClaudeCode', status: 'SignedIn', pageSize: 25, active: true });
    assert.strictEqual(result.objects[0].accountEmail, 'personal@example.com');
    assert.strictEqual(result.totalRecords, 1);
    const query = mock.requests[0].query;
    assert.strictEqual(query.get('runtime'), 'ClaudeCode');
    assert.strictEqual(query.get('status'), 'SignedIn');
    assert.strictEqual(query.get('active'), 'true');
    assert.strictEqual(query.get('name'), null, 'unset filters are not sent');
    assert.strictEqual(mock.requests[0].headers.Authorization, 'Bearer secret-key');
    const all = await listAllRuntimeLogins();
    assert.deepStrictEqual(all.map((l) => l.id), ['rlg_1']);
  });

  it('creates, verifies, deletes and adopts with PascalCase bodies on the documented routes', async () => {
    const mock = useMock(new MockFetch()
      .on('POST', '/api/v1/runtime-logins', { status: 201, json: LOGIN })
      .on('POST', '/api/v1/runtime-logins/rlg_1/verify', { json: { ...LOGIN, Status: 'SignedOut' } })
      .on('DELETE', '/api/v1/runtime-logins/rlg_1', { json: { LoginId: 'rlg_1', ReplacementLoginId: null, CaptainIds: ['cpt_1'] } })
      .on('POST', '/api/v1/runtime-logins/adopt', { status: 201, json: LOGIN }));
    await createRuntimeLogin({ name: 'Personal', runtime: 'ClaudeCode', mode: 'ConfigDirectory', configDirectory: '~/.armada/logins/personal' });
    assert.deepStrictEqual(mock.requests[0].body, { Name: 'Personal', Runtime: 'ClaudeCode', Mode: 'ConfigDirectory', ConfigDirectory: '~/.armada/logins/personal' });
    assert.strictEqual((await verifyRuntimeLogin('rlg_1')).status, 'SignedOut');
    const deleted = await deleteRuntimeLogin('rlg_1', { unbind: true });
    assert.deepStrictEqual(deleted.captainIds, ['cpt_1']);
    assert.strictEqual(mock.calls('DELETE', '/api/v1/runtime-logins/rlg_1')[0].query.get('unbind'), 'true');
    await adoptRuntimeLogin({ name: 'Default', runtime: 'Codex', mode: 'HostDefault' });
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/runtime-logins/adopt')[0].body, { Name: 'Default', Runtime: 'Codex', Mode: 'HostDefault' });
    await assert.rejects(verifyRuntimeLogin(' '), /login id is required/);
  });

  it('reads sign-in commands and discovery results, defaulting missing lists', async () => {
    useMock(new MockFetch()
      .on('GET', '/api/v1/runtime-logins/rlg_1/sign-in', { json: { LoginId: 'rlg_1', HostPlatform: 'MacOs', Commands: [{ Shell: 'Posix', Command: 'CLAUDE_CONFIG_DIR=~/.armada/logins/personal claude auth login' }], CanOpenTerminal: true } })
      .on('GET', '/api/v1/runtime-logins/discover', { json: { HarborId: 'hbr_1', Candidates: [{ Runtime: 'Codex', Mode: 'HostDefault', Status: 'SignedIn', AccountEmail: 'codex-a@example.com' }] } }));
    const signIn = await getRuntimeLoginSignIn('rlg_1');
    assert.strictEqual(signIn.commands[0].shell, 'Posix');
    assert.deepStrictEqual(signIn.notes, []);
    assert.strictEqual(signIn.canOpenTerminal, true);
    const found = await discoverRuntimeLogins('hbr_1');
    assert.strictEqual(found.candidates[0].accountEmail, 'codex-a@example.com');
  });

  it('turns an error envelope into an ApiError with the server message and data code', async () => {
    useMock(new MockFetch().on('PUT', '/api/v1/runtime-logins/rlg_1/api-key', { status: 409, json: { Message: 'Missions are running on this login.', Data: { Code: 'RuntimeLoginBusy', RunningMissionIds: ['msn_1'] } } }));
    await assert.rejects(setRuntimeLoginApiKey('rlg_1', 'sk-test-0000'), (err: unknown) => {
      assert.ok(err instanceof ApiError);
      assert.strictEqual(err.status, 409);
      assert.strictEqual(err.message, 'Missions are running on this login.');
      assert.strictEqual((err.data as { code: string }).code, 'RuntimeLoginBusy');
      return true;
    });
    await assert.rejects(setRuntimeLoginApiKey('rlg_1', '  '), /API key is required/);
  });

  it('previews a captain target without a mission', async () => {
    const mock = useMock(new MockFetch().on('POST', '/api/v1/captain-selection/preview', {
      json: { MissionId: '', ActualCaptainId: 'cpt_1', RunnerUpCaptainId: 'cpt_2', ReasonCode: 'Selected', SelectedLoginId: 'rlg_1', SelectedAvailablePercent: 62.4, Candidates: page([{ CaptainId: 'cpt_1', LoginId: 'rlg_1' }]) },
    }));
    const preview = await previewCaptainTarget({ target: { kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true }, persona: 'Worker' });
    assert.deepStrictEqual(mock.requests[0].body, { Target: { Kind: 'Runtime', Runtime: 'ClaudeCode', Strategy: 'MostRemainingAllowance', Strict: true }, Persona: 'Worker' });
    assert.strictEqual(preview.selectedLoginId, 'rlg_1');
    assert.strictEqual(preview.candidates.objects[0].loginId, 'rlg_1');
    const names: Record<string, string> = { cpt_1: 'claude-1', cpt_2: 'claude-2', rlg_1: 'foundation@example.org' };
    assert.strictEqual(describePreview(preview, (i) => names[i], (i) => names[i]), 'Will run on: claude-1, foundation@example.org, 62% left; runner-up claude-2.');
    assert.match(describePreview({ ...preview, actualCaptainId: null, hypotheticalCaptainId: null, reasonCode: 'LoginSignedOut' }, () => undefined, () => undefined), /No captain can run this now \(LoginSignedOut\)/);
  });

  it('pascalizes nested bodies and drops undefined fields', () => {
    assert.deepStrictEqual(pascalizeKeys({ target: { kind: 'Login', loginId: 'rlg_1', model: undefined }, list: [{ a: 1 }] }), { Target: { Kind: 'Login', LoginId: 'rlg_1' }, List: [{ A: 1 }] });
  });
});

describe('captain targets', () => {
  it('offers the four target modes after default routing', () => {
    assert.deepStrictEqual(CAPTAIN_TARGET_MODES.map((m) => m.label), ['Default routing', 'This captain', 'Any captain on a login', 'Any captain of a runtime', 'Lowest usage of a runtime']);
  });

  it('builds the CaptainTarget for each mode, strict by default for login and runtime', () => {
    assert.strictEqual(buildCaptainTarget({ mode: 'default' }), undefined);
    assert.strictEqual(buildCaptainTarget({ mode: undefined }), undefined);
    assert.deepStrictEqual(buildCaptainTarget({ mode: 'captain', captainId: 'cpt_1' }), { kind: 'Captain', captainId: 'cpt_1', strict: false });
    assert.deepStrictEqual(buildCaptainTarget({ mode: 'login', loginId: 'rlg_1' }), { kind: 'Login', loginId: 'rlg_1', strict: true });
    assert.deepStrictEqual(buildCaptainTarget({ mode: 'runtime', runtime: 'Codex', model: ' gpt-5 ' }), { kind: 'Runtime', runtime: 'Codex', model: 'gpt-5', strict: true });
    assert.deepStrictEqual(buildCaptainTarget({ mode: 'lowestUsage', runtime: 'ClaudeCode', strict: 'false' }), { kind: 'Runtime', runtime: 'ClaudeCode', strict: false, strategy: 'MostRemainingAllowance' });
    assert.deepStrictEqual(buildCaptainTarget({ mode: 'captain', captainId: 'cpt_1', strict: true }), { kind: 'Captain', captainId: 'cpt_1', strict: true });
    assert.throws(() => buildCaptainTarget({ mode: 'captain' }), /Choose the captain/);
    assert.throws(() => buildCaptainTarget({ mode: 'login', loginId: ' ' }), /Choose the login/);
    assert.throws(() => buildCaptainTarget({ mode: 'lowestUsage' }), /Choose the runtime/);
    assert.throws(() => buildCaptainTarget({ mode: 'nobody' }), /Unknown target mode/);
    assert.strictEqual(defaultStrict('captain'), false);
    assert.strictEqual(defaultStrict('login'), true);
  });

  it('builds the dispatch form section and reads its values back', () => {
    const fields = captainTargetFields(
      [{ id: 'cpt_1', name: 'claude-1', runtime: 'ClaudeCode', model: null, state: 'Idle', login: signedInLogin } as never],
      [{ id: 'rlg_1', name: 'Personal', accountEmail: 'personal@example.com', runtime: 'ClaudeCode', status: 'SignedIn', harborId: null }],
    );
    assert.deepStrictEqual(fields.map((f) => f.key), Object.values(TARGET_FIELD_KEYS));
    const login = fields.find((f) => f.key === TARGET_FIELD_KEYS.loginId);
    assert.strictEqual(login?.options?.[1].label, 'Personal (personal@example.com) · ClaudeCode on Admiral · signed in');
    const captain = fields.find((f) => f.key === TARGET_FIELD_KEYS.captainId);
    assert.match(captain?.options?.[1].label ?? '', /claude-1 \(ClaudeCode · Idle · personal@example.com\)/);
    assert.deepStrictEqual(targetFromForm({ targetMode: 'login', targetLoginId: 'rlg_1', targetStrict: '' }), { kind: 'Login', loginId: 'rlg_1', strict: true });
  });

  it('shows the login of a captain, and the host default login without one', () => {
    assert.strictEqual(captainLoginText({ login: signedInLogin }), 'personal@example.com');
    assert.strictEqual(captainLoginText({ login: signedOutLogin }), 'work@example.net (signed out)');
    assert.strictEqual(captainLoginText({}), 'Host default login');
    assert.strictEqual(captainLoginText({ login: { name: 'no id' } }), 'Host default login');
    assert.deepStrictEqual(captainPickItem({ id: 'cpt_1', name: 'claude-1', runtime: 'ClaudeCode', model: 'opus', state: 'Idle', login: signedInLogin } as never), { label: 'claude-1', description: 'ClaudeCode · opus · Idle · personal@example.com', id: 'cpt_1' });
    assert.ok(loginNeedsSignIn('Expired'));
    assert.ok(!loginNeedsSignIn('SignedIn'));
    assert.strictEqual(runtimeLoginDescription({ accountEmail: 'codex-a@example.com', runtime: 'Codex', harborId: 'hbr_1', status: 'Unverified', active: false }), 'codex-a@example.com · Codex · hbr_1 · not verified · drained');
  });

  it('shows the login in the Captains tree, with a warning when it is signed out', async () => {
    useMock(new MockFetch().on('GET', '/api/v1/captains', { json: page([
      { Id: 'cpt_1', Name: 'claude-1', Runtime: 'ClaudeCode', State: 'Idle', Login: { Id: 'rlg_1', Name: 'Personal', Runtime: 'ClaudeCode', HostName: 'Admiral', Mode: 'ConfigDirectory', AccountEmail: 'personal@example.com', Status: 'SignedIn', Active: true } },
      { Id: 'cpt_2', Name: 'claude-2', Runtime: 'ClaudeCode', State: 'Idle', Login: { Id: 'rlg_2', Name: 'Work', Runtime: 'ClaudeCode', HostName: 'build-mac', Mode: 'ConfigDirectory', AccountEmail: 'work@example.net', Status: 'SignedOut', Active: true } },
      { Id: 'cpt_3', Name: 'codex-1', Runtime: 'Codex', State: 'Idle' },
    ]) }).on('GET', '/api/v1/missions/summaries', { json: page([]) }));
    const store = new OpsStore({ isConnected: () => true });
    await Promise.all([store.refresh('captains'), store.refresh('missions')]);
    const tree = new CaptainsTreeProvider(store);
    const items = (tree.getChildren() as OpsNode[]).map((n) => tree.getTreeItem(n) as unknown as { label: string; description: string; iconPath: { id: string }; tooltip: { value: string } });
    const byName = Object.fromEntries(items.map((i) => [i.label, i]));
    assert.strictEqual(byName['claude-1'].description, 'Idle · ClaudeCode · personal@example.com');
    assert.match(byName['claude-1'].tooltip.value, /Login: Personal \(personal@example\.com\) on Admiral/);
    assert.strictEqual(byName['claude-2'].iconPath.id, 'warning');
    assert.match(byName['claude-2'].description, /work@example\.net \(signed out\)/);
    assert.strictEqual(byName['codex-1'].description, 'Idle · Codex');
    assert.match(byName['codex-1'].tooltip.value, /host default login/);
    tree.dispose();
    store.dispose();
  });
});

describe('logins surfaces', () => {
  it('lists Logins as a resource kind with verify and sign-in actions and its own page', () => {
    const spec = resourceCatalog({} as never).find((s) => s.key === 'runtimeLogin');
    assert.ok(spec);
    assert.strictEqual(spec.plural, 'Logins');
    assert.ok(!spec.hidden);
    const labels = (spec.actions ?? []).map((a) => a.label);
    for (const label of ['Verify', 'Show Sign-in Commands', 'Copy Sign-in Command', 'Show Usage', 'Drain']) assert.ok(labels.includes(label), label);
    const apiKey = spec.actions?.find((a) => a.label === 'Set API Key...');
    assert.strictEqual(apiKey?.when?.({ mode: 'ApiKey' }), true);
    assert.strictEqual(apiKey?.when?.({ mode: 'ConfigDirectory' }), false);
    assert.strictEqual(spec.route?.({ id: 'rlg_1' }), '/captains/logins/rlg_1');
    assert.ok(!(spec.createFields ?? []).some((f) => /key/i.test(f.key)), 'no API key in the create form');
  });

  it('opens the Logins tab of the Captains hub in a dashboard page', () => {
    assert.ok(isDashboardRoute('/captains/logins'));
    assert.ok(isDashboardRoute('/captains/logins/rlg_1'));
    assert.strictEqual(KIND_ROUTES.runtimeLogin, '/captains?tab=logins');
    assert.strictEqual(routeForId('rlg_1'), '/captains/logins/rlg_1');
    const captains = dashboardHubs().find((h) => h.key === 'captains');
    assert.deepStrictEqual(captains?.pages.slice(0, 2).map((p) => p.route), ['/captains?tab=captains', '/captains?tab=logins']);
  });
});
