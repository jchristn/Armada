import * as assert from 'assert';
import * as fs from 'fs';
import * as path from 'path';
import { beforeEach, describe, it } from 'node:test';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import { useCatalog } from '../../src/i18n';
import { employeeSpec, employeeUpdateBody, outline } from '../../src/surfaces/organization/employeeSpec';
import { dutyLine, dutyName, EMPLOYEE_TEXT, ORGANIZATION_KEYS } from '../../src/surfaces/organization/organizationText';
import { OrganizationNode, OrganizationTreeProvider, registerOrganization } from '../../src/surfaces/organization/organizationTree';
import { resourcePage } from '../../src/surfaces/resources/resourceViews';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const CATALOG = path.resolve(__dirname, '..', '..', '..', '..', 'Armada.Core', 'Resources', 'i18n', 'armada.json');

function employee(id: string, name: string, duties: string[], more: Record<string, unknown> = {}): Record<string, unknown> {
  return { Id: id, Name: name, Title: null, Description: '', Status: 'Active', Duties: duties, ParentEmployeeId: null, Shared: false, HasOffice: false, IsBuiltIn: false, ...more };
}

const LEAD = employee('emp_1', 'Lead', ['Plan'], { Title: 'Team lead' });
const WORKER = employee('emp_2', 'Worker', ['Build', 'ReviewUsability'], { ParentEmployeeId: 'emp_1', IsBuiltIn: true, Shared: true });
const TREE = { Employee: LEAD, Depth: 0, Reports: [{ Employee: WORKER, Depth: 1, Reports: [] }] };

function treeMock(...trees: unknown[]): MockFetch {
  const mock = new MockFetch().on('GET', '/api/v1/organization/tree', { json: page(trees) });
  useMock(mock);
  return mock;
}

const action = (label: string) => {
  const found = employeeSpec().actions?.find((a) => a.label === label);
  assert.ok(found, label);
  return found;
};

describe('organization view', () => {
  beforeEach(() => fake.reset());

  it('lists every employee under its manager, with its duties explained in the tooltip', async () => {
    treeMock(TREE);
    const tree = new OrganizationTreeProvider(() => true);
    const roots = await tree.getChildren();
    const reports = await tree.getChildren(roots[0]);
    const items = [...roots, ...reports].map((n) => tree.getTreeItem(n));
    assert.deepStrictEqual(items.map((i) => [i.label, i.description]), [['Lead', 'Team lead \u00b7 Plan'], ['Worker', 'Build, Review usability']]);
    assert.deepStrictEqual(items.map((i) => i.command), ['emp_1', 'emp_2'].map((id) => ({ command: 'armada.employee.open', title: 'Open', arguments: [id] })));
    const tooltip = (items[1].tooltip as { value: string }).value;
    assert.match(tooltip, /Build: changes a repository/);
    assert.match(tooltip, /Reports to Lead/);
    assert.match(tooltip, /Every manager may give it work/);
    assert.match((items[0].tooltip as { value: string }).value, /Answers to a person[\s\S]*1 direct report$/);
    assert.ok(!/armadaEmployee\.own\b/.test(items[1].contextValue ?? ''), 'a built-in employee offers no Retire');
    assert.strictEqual(tree.getParent(reports[0]), roots[0]);
  });

  it('reads every page, says when there is nobody or the load failed, and is empty while disconnected', async () => {
    const pages = [TREE, { ...TREE, Employee: { ...LEAD, Id: 'emp_9', Name: 'Second' }, Reports: [] }];
    const mock = new MockFetch().on('GET', '/api/v1/organization/tree', (request) => {
      const second = new URL(request.url).searchParams.get('continuationToken') === 'page_2';
      return { json: second ? page([pages[1]]) : page([pages[0]], 2, { ContinuationToken: 'page_2' }) };
    });
    useMock(mock);
    assert.strictEqual((await new OrganizationTreeProvider(() => true).getChildren()).length, 2);
    treeMock();
    const none = new OrganizationTreeProvider(() => true);
    assert.deepStrictEqual((await none.getChildren()).map((n) => none.getTreeItem(n).label), ['No employees yet']);
    useMock(new MockFetch().on('GET', '/api/v1/organization/tree', { status: 500, json: { Message: 'broken' } }));
    const failed = new OrganizationTreeProvider(() => true);
    const rows = await failed.getChildren();
    assert.match(String(failed.getTreeItem(rows[0]).label), /^Could not load the organization: /);
    assert.deepStrictEqual(await new OrganizationTreeProvider(() => false).getChildren(), []);
  });

  it('reads again when a change arrives during a load, and does not load before the view was shown', async () => {
    const mock = treeMock(TREE);
    const tree = new OrganizationTreeProvider(() => true);
    tree.refreshIfLoaded();
    assert.strictEqual(mock.requests.length, 0);
    const first = tree.getChildren();
    tree.refreshIfLoaded();
    await first;
    assert.strictEqual(mock.calls('GET', '/api/v1/organization/tree').length, 2);
  });

  it('opens an employee by row, id or name, and says when there is none of that name', async () => {
    useMock(new MockFetch().on('GET', '/api/v1/employees/by-name/Worker', { json: WORKER }).otherwise(() => ({ status: 404, json: { Message: 'not found' } })));
    const registered = registerOrganization(new OrganizationTreeProvider(() => true), async () => true);
    const open = fake.registered.get('armada.employee.open') as (arg: unknown) => Promise<void>;
    await open({ orgKind: 'employee', node: { employee: { id: 'emp_1' }, depth: 0, reports: [] } } as unknown as OrganizationNode);
    await open('emp_7');
    await open('Worker');
    await open('Nobody');
    assert.deepStrictEqual(fake.executed.filter((e) => e.command === 'armada.resource.open').map((e) => e.args), [['employee', 'emp_1'], ['employee', 'emp_7'], ['employee', 'emp_2']]);
    assert.match(fake.messages.map((m) => m.text).join('\n'), /there is no employee "Nobody"/);
    for (const d of registered) d.dispose();
  });
});

describe('employee records', () => {
  beforeEach(() => fake.reset());

  it('sends only what an update takes, with emptied limits and choices cleared', () => {
    assert.deepStrictEqual(
      employeeUpdateBody({ id: 'emp_1', tenantId: 'ten_1', name: 'Worker', duties: ['Build'], overrunAction: '', stageBudgetMinutes: '', firstResponseTimeoutMs: '9000', parentEmployeeId: '', changeNumber: 4, reason: ' tighter ' }),
      { name: 'Worker', duties: ['Build'], parentEmployeeId: null, overrunAction: null, firstResponseTimeoutMs: 9000, stageBudgetMinutes: null, reason: 'tighter' },
    );
    assert.throws(() => employeeUpdateBody({ stageBudgetMinutes: 'soon' }), /Stage Budget Minutes must be a number/);
  });

  it('offers no delete, and no retire for a built-in or retired employee', () => {
    const labels = (record: Record<string, unknown>): string[] => resourcePage(employeeSpec(), { id: 'emp_1', name: 'X', duties: ['Build'], ...record }).actions.map((a) => a.label);
    assert.ok(labels({ status: 'Active', isBuiltIn: false }).includes('Retire...'));
    assert.ok(!labels({ status: 'Active', isBuiltIn: true }).includes('Retire...'));
    assert.ok(!labels({ status: 'Retired', isBuiltIn: false }).some((l) => l === 'Retire...' || l === EMPLOYEE_TEXT.rollBack));
    assert.ok(!labels({ status: 'Active', isBuiltIn: false }).includes('Delete'));
  });

  it('retires after asking who takes over the direct reports', async () => {
    const mock = new MockFetch()
      .on('POST', '/api/v1/employees/enumerate', { json: page([LEAD, WORKER]) })
      .on('GET', '/api/v1/employees', { json: page([LEAD, WORKER]) })
      .otherwise(() => ({ json: LEAD }));
    useMock(mock);
    fake.quickPick.push((items: Array<{ id: string }>) => items.find((i) => i.id === 'emp_2'));
    fake.warning.push(() => 'Retire');
    await action(EMPLOYEE_TEXT.retire).run({ id: 'emp_1', name: 'Lead', status: 'Active' });
    const sent = mock.calls('DELETE', '/api/v1/employees/emp_1');
    assert.deepStrictEqual(sent.map((r) => r.query.get('successorId')), ['emp_2']);
    assert.match(fake.messages.map((m) => m.text).join('\n'), /retired Lead/);
  });

  it('does not retire when the question is dismissed', async () => {
    const mock = new MockFetch().otherwise(() => ({ json: page([]) }));
    useMock(mock);
    await action(EMPLOYEE_TEXT.retire).run({ id: 'emp_1', name: 'Lead', status: 'Active' });
    assert.ok(mock.requests.length > 0 && !mock.requests.some((r) => r.method === 'DELETE'));
  });

  it('writes the outline of a tree and the words of a duty', () => {
    assert.strictEqual(outline({ employee: { name: 'Lead', duties: ['Plan'] }, depth: 0, reports: [{ employee: { name: 'Worker', duties: ['Build'] }, depth: 1, reports: [] }] } as never), 'Lead (Plan)\n  Worker (Build)');
    assert.strictEqual(dutyName('ReviewUsability'), 'Review usability');
    assert.strictEqual(dutyLine('Judge'), 'Judge: verifies the work of others and gives a verdict');
    assert.strictEqual(dutyLine('Newer'), 'Newer');
  });
});

describe('organization translations', () => {
  it('has every string in every locale, with the same placeholders', () => {
    const catalog = JSON.parse(fs.readFileSync(CATALOG, 'utf8')) as I18nCatalog;
    const placeholders = (s: string): string[] => (s.match(/\{\{\w+\}\}/g) ?? []).sort();
    const problems: string[] = [];
    for (const { code } of catalog.supportedLocales) {
      if (code === 'en') continue;
      const pack = catalog.locales[code] ?? {};
      for (const key of ORGANIZATION_KEYS) {
        const text = pack.phrases?.[key] ?? pack.terms?.[key];
        if (!text) problems.push(`${code}: ${key}`);
        else if (String(placeholders(text)) !== String(placeholders(key))) problems.push(`${code}: placeholders of ${key}`);
      }
    }
    assert.deepStrictEqual(problems, []);
    useCatalog(catalog, 'de');
    try {
      assert.notStrictEqual(dutyLine('Build'), 'Build: changes a repository');
    } finally {
      useCatalog(null, 'en');
    }
  });
});
