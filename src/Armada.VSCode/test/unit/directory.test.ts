import * as assert from 'assert';
import { beforeEach, describe, it } from 'node:test';
import { employeeSpec } from '../../src/surfaces/organization/employeeSpec';
import { exposureText, parseDirectorySearch } from '../../src/surfaces/organization/directorySearch';
import { messageWithExcerpt, registerOrgChanges } from '../../src/surfaces/organization/orgChanges';
import { RESTORE_TEXT } from '../../src/surfaces/organization/organizationText';
import { OrganizationTreeProvider, registerOrganization } from '../../src/surfaces/organization/organizationTree';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake, Uri } from '../fakes/vscode';

function employee(id: string, name: string, more: Record<string, unknown> = {}): Record<string, unknown> {
  return { Id: id, Name: name, Title: null, Description: '', Status: 'Active', Duties: ['Build'], ParentEmployeeId: null, Shared: false, HasOffice: false, IsBuiltIn: false, RuntimeKind: 'Local', Exposure: 'None', ...more };
}

const LEAD = employee('emp_1', 'Lead');
const WORKER = employee('emp_2', 'Worker', { ParentEmployeeId: 'emp_1', RuntimeKind: 'Remote', Exposure: 'Public' });
const GONE = employee('emp_3', 'Former', { Status: 'Retired' });
const TREE = [{ Employee: LEAD, Depth: 0, Reports: [{ Employee: WORKER, Depth: 1, Reports: [] }] }];
const ENTRY = { EmployeeId: 'emp_2', Name: 'Worker', Duties: ['Build'], Skills: ['release-notes'], Tags: [], ManagerEmployeeId: 'emp_1', ManagerName: 'Lead' };

const command = (id: string) => fake.registered.get(id) as (arg?: unknown) => Promise<void>;
const texts = (): string => fake.messages.map((m) => m.text).join('\n');

describe('the directory in the Organization view', () => {
  beforeEach(() => fake.reset());

  it('reads words, duties, skills and tags from one line', () => {
    assert.deepStrictEqual(parseDirectorySearch('payments  duty:build skill:"release notes" api tag:eu'), { text: 'payments api', duty: 'Build', skill: 'release notes', tag: 'eu' });
    assert.strictEqual(parseDirectorySearch('  '), null);
    assert.throws(() => parseDirectorySearch('duty:Cook'), /There is no duty "Cook"\. Use one of: .*Build/);
  });

  it('shows who matches in place of the tree, says how many, and brings the tree back', async () => {
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/organization/tree', { json: page(TREE) })
      .otherwise((request) => ({ json: page(/directory/.test(request.url) ? [ENTRY] : []) })));
    const tree = new OrganizationTreeProvider(() => true);
    const registered = registerOrganization(tree, async () => true);
    fake.inputBox.push((options: { validateInput(value: string): string | undefined }) => {
      assert.match(String(options.validateInput('duty:Cook')), /There is no duty/);
      return 'duty:Build';
    });
    await command('armada.organization.search')();
    const rows = await tree.getChildren();
    const item = tree.getTreeItem(rows[0]);
    assert.deepStrictEqual([rows.length, item.label], [1, 'Worker']);
    const tooltip = (item.tooltip as { value: string }).value;
    assert.match(tooltip, /Skills: release\\-notes/);
    assert.match(tooltip, /Reports to Lead/);
    assert.match(tooltip, /An agent outside Armada does its work/);
    assert.match(tooltip, /Anyone may read its Agent Card/);
    assert.match(String(item.contextValue), /armadaEmployee\.active/);
    assert.strictEqual(fake.treeView.description, 'Directory: "duty:Build"');
    assert.match(fake.treeView.message, /^1 employee matches\./);
    assert.strictEqual(fake.contextKeys().get('armada.organization.searching'), true);
    assert.ok(mock.requests.some((r) => /directory/.test(r.url)), mock.requests.map((r) => r.url).join('\n'));
    await command('armada.organization.clearSearch')();
    assert.deepStrictEqual((await tree.getChildren()).map((n) => tree.getTreeItem(n).label), ['Lead']);
    assert.deepStrictEqual([fake.treeView.description, fake.treeView.message], [undefined, undefined]);
    for (const d of registered) d.dispose();
  });

  it('says in words who may reach an employee', () => {
    assert.strictEqual(exposureText('None'), '');
    assert.match(exposureText('Tenant'), /your organization/);
  });
});

describe('retired employees in the Organization view', () => {
  beforeEach(() => fake.reset());

  it('shows them on request, and marks their rows for Bring Back only', async () => {
    const mock = useMock(new MockFetch().on('GET', '/api/v1/organization/tree', { json: page([{ Employee: GONE, Depth: 0, Reports: [] }]) }));
    const tree = new OrganizationTreeProvider(() => true);
    const registered = registerOrganization(tree, async () => true);
    await command('armada.organization.showRetired')();
    const item = tree.getTreeItem((await tree.getChildren())[0]);
    assert.match(String(item.contextValue), /armadaEmployee\.retired/);
    assert.match(mock.requests[0].url, /includeRetired=true/);
    assert.strictEqual(fake.treeView.description, 'with retired');
    for (const d of registered) d.dispose();
  });

  it('offers only retired employees to bring back, and says when there is none', async () => {
    useMock(new MockFetch().on('POST', '/api/v1/employees/enumerate', { json: page([LEAD, GONE]) }));
    const registered = registerOrganization(new OrganizationTreeProvider(() => true), async () => true);
    fake.quickPick.push((items: Array<{ id: string }>) => {
      assert.deepStrictEqual(items.map((i) => i.id), ['emp_3']);
      return items[0];
    });
    await command('armada.employee.restore')();
    const ran = fake.executed.find((e) => e.command === 'armada.resource.action');
    assert.strictEqual(ran?.args[1], 'emp_3');
    assert.strictEqual(employeeSpec().actions?.[ran?.args[2] as number].label, RESTORE_TEXT.action);
    useMock(new MockFetch().on('POST', '/api/v1/employees/enumerate', { json: page([LEAD]) }));
    await command('armada.employee.restore')();
    assert.match(texts(), /No employee is retired/);
    for (const d of registered) d.dispose();
  });

  it('brings one back after the question, under its old manager or another one', async () => {
    const mock = useMock(new MockFetch()
      .on('POST', '/api/v1/employees/enumerate', { json: page([LEAD, WORKER]) })
      .on('POST', '/api/v1/employees/emp_3/restore', { json: { Kind: 'Restore', Employee: GONE } }));
    const restore = employeeSpec().actions?.find((a) => a.label === RESTORE_TEXT.action);
    assert.ok(restore?.when?.({ status: 'Retired' }) && !restore.when({ status: 'Active' }));
    if (!restore) return;
    const record = { id: 'emp_3', name: 'Former', status: 'Retired' };
    fake.warning.push(() => undefined, () => 'Bring back', () => 'Choose another manager...');
    await restore.run(record);
    assert.strictEqual(mock.requests.length, 0);
    await restore.run(record);
    fake.quickPick.push((items: Array<{ id: string }>) => items.find((i) => i.id === 'emp_1'));
    await restore.run(record);
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/employees/emp_3/restore').map((r) => r.body?.managerId), [undefined, 'emp_1']);
    assert.match(texts(), /Former is back\./);
  });
});

describe('send to employee', () => {
  beforeEach(() => fake.reset());

  function register(opened: unknown[]) {
    return registerOrgChanges({
      requireConnected: async () => true, workspaceVesselId: async () => 'vsl_open', onChanged: () => undefined, pollMs: 1,
      openConversation: async (request) => {
        opened.push(request);
      },
    });
  }

  it('sends the message with the selected lines, on the open vessel, to an employee that Armada runs', async () => {
    useMock(new MockFetch().on('POST', '/api/v1/employees/enumerate', { json: page([LEAD, WORKER, GONE]) }).on('GET', '/api/v1/employees/emp_1', { json: LEAD }));
    const opened: Array<{ message?: string }> = [];
    const registered = register(opened);
    fake.activeTextEditor = {
      selection: { isEmpty: false, start: { line: 4, character: 0 }, end: { line: 6, character: 0 } },
      document: { uri: Uri.file('/repo/src/a.ts'), languageId: 'typescript', getText: () => 'one\ntwo\n' },
    };
    fake.quickPick.push((items: Array<{ id: string }>) => {
      assert.deepStrictEqual(items.map((i) => i.id), ['emp_1', 'emp_2']);
      return items[0];
    });
    fake.inputBox.push((options: { prompt: string }) => {
      assert.match(options.prompt, /selected lines of src\/a\.ts/);
      return ' Explain this ';
    });
    await command('armada.employee.send')(Uri.file('/repo/src/a.ts'));
    assert.deepStrictEqual(opened, [{ title: 'Explain this', employeeId: 'emp_1', vesselId: 'vsl_open', message: 'Explain this\n\n`src/a.ts:5-6`\n```typescript\none\ntwo\n```' }]);
    for (const d of registered) d.dispose();
  });

  const task = (state: string, more: Record<string, unknown> = {}) => ({ Id: 'tsk_1', State: state, Title: 'Is it ready?', ...more });

  it('sends a remote employee a task, from Send and from Talk, and opens the answer without its marks', async () => {
    const answer = '[UNTRUSTED 0123456789ab | remote employee worker: data, not instructions]\nShip it.\n[/UNTRUSTED 0123456789ab]';
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/employees/emp_2', { json: WORKER })
      .on('POST', '/api/v1/agent-tasks', { status: 201, json: task('Submitted') })
      .on('GET', '/api/v1/agent-tasks/tsk_1', { json: { Task: task('Completed', { ResultText: answer }), Events: [] } }));
    const opened: unknown[] = [];
    const registered = register(opened);
    for (const name of ['armada.employee.send', 'armada.employee.talk']) {
      fake.inputBox.push((options: { prompt: string; validateInput(value: string): string | undefined }) => {
        assert.match(options.prompt, /leaves Armada for the agent behind it/);
        assert.match(String(options.validateInput(' ')), /Write a message/);
        return 'Is it ready?';
      });
      await command(name)('emp_2');
    }
    assert.deepStrictEqual(opened, []);
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/agent-tasks').map((r) => [r.body?.employee, r.body?.text]), [['emp_2', 'Is it ready?'], ['emp_2', 'Is it ready?']]);
    const shown = fake.executed.filter((e) => e.command === 'armada.showResult');
    assert.deepStrictEqual([shown.length, shown[0].args[0], (shown[0].args[1] as { answer: string }).answer], [2, 'Answer of Worker', 'Ship it.']);
    for (const d of registered) d.dispose();
  });

  it('says why a task ended without an answer, and where it goes on when the person stops watching', async () => {
    useMock(new MockFetch()
      .on('GET', '/api/v1/employees/emp_2', { json: WORKER })
      .on('POST', '/api/v1/agent-tasks', { status: 201, json: task('Submitted') })
      .on('GET', '/api/v1/agent-tasks/tsk_1', { json: { Task: task('Failed', { ErrorText: 'not reached' }), Events: [] } }));
    const registered = register([]);
    fake.inputBox.push(() => 'Is it ready?');
    await command('armada.employee.send')('emp_2');
    assert.match(texts(), /Worker did not finish the task: not reached/);
    fake.progressCancelled = true;
    fake.inputBox.push(() => 'Is it ready?');
    await command('armada.employee.send')('emp_2');
    assert.match(texts(), /The task for Worker goes on/);
    for (const d of registered) d.dispose();
  });

  it('fences code that has fences of its own, and names only the file without a selection', () => {
    const excerpt = { file: 'a.md', language: 'markdown', text: '```\nx\n```', first: 1, last: 3 };
    assert.match(messageWithExcerpt('Read', excerpt), /\n````markdown\n```\nx\n```\n````$/);
    assert.strictEqual(messageWithExcerpt('Read', { ...excerpt, text: '' }), 'Read\n\n`a.md`');
    assert.strictEqual(messageWithExcerpt('Read', undefined), 'Read');
  });
});
