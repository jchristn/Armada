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

  const PREVIEW = {
    EmployeeId: 'emp_1', EmployeeName: 'Lead', SuccessorId: null, SuccessorName: null, DirectReports: [{ Id: 'emp_3', Name: 'Tester', Title: 'QA' }],
    OpenWork: [{ Kind: 'Mission', Id: 'msn_1', Title: 'Fix the login page', Status: 'InProgress' }], StandingOrders: [], SecretGrants: [],
    Authority: [{ ItemId: 'aut_1', EmployeeId: 'emp_1', EmployeeName: 'Lead', Kind: 'Land' }], Refusals: [],
  };
  function retireMock(preview: Record<string, unknown> = {}): MockFetch {
    return new MockFetch()
      .on('POST', '/api/v1/employees/enumerate', { json: page([LEAD, WORKER]) })
      .on('POST', '/api/v1/employees/emp_1/retire/preview', (r) => ({ json: { ...PREVIEW, ...preview, SuccessorName: r.body?.successorId ? 'Worker' : null } }))
      .on('POST', '/api/v1/employees/emp_1/retire', { json: { Kind: 'Retire', Employee: LEAD, AuthorityRevoked: [], ReportsMoved: [], InboxItemsClosed: 0 } });
  }
  const LEAD_RECORD = { id: 'emp_1', name: 'Lead', status: 'Active' };

  it('retires after showing what stops, with who takes over the direct reports and why', async () => {
    const mock = useMock(retireMock());
    fake.quickPick.push((items: Array<{ id: string }>) => items.find((i) => i.id === 'emp_2'));
    fake.inputBox.push(' merged teams ');
    fake.warning.push(() => 'Retire');
    await action(EMPLOYEE_TEXT.retire).run(LEAD_RECORD);
    const asked = fake.messages.find((m) => m.level === 'warning');
    const detail = (asked?.options as { detail: string }).detail;
    assert.strictEqual(asked?.text, 'Retire Lead');
    assert.match(detail, /Work that is not finished:\n- Mission: Fix the login page \(In progress\)/);
    assert.match(detail, /Its direct reports move to Worker:\n- Tester, QA/);
    assert.match(detail, /Permissions that stop with it:\n- Merge finished work/);
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/employees/emp_1/retire').map((r) => [r.body.successorId, r.body.reason]), [['emp_2', 'merged teams']]);
    assert.match(fake.messages.map((m) => m.text).join('\n'), /retired Lead/);
  });

  it('does not retire when the question is dismissed, or when the server refuses it', async () => {
    const mock = useMock(retireMock({ DirectReports: [] }));
    fake.inputBox.push('');
    await action(EMPLOYEE_TEXT.retire).run(LEAD_RECORD);
    assert.match((fake.messages[0].options as { detail: string }).detail, /It has no direct reports\./);
    fake.reset();
    const refused = useMock(retireMock({ DirectReports: [], Refusals: [{ Code: 'Frozen', Message: 'Lead is frozen.' }] }));
    await action(EMPLOYEE_TEXT.retire).run(LEAD_RECORD);
    assert.match(fake.messages[0].text, /refused\. Lead is frozen\./);
    assert.strictEqual(mock.calls('POST', '/api/v1/employees/emp_1/retire').length + refused.calls('POST', '/api/v1/employees/emp_1/retire').length, 0);
  });

  it('shows a revision as who changed it, why, and the lines that differ from the one before', async () => {
    const definition = (content: string) => ({ Duties: ['Build'], CaptainPriorities: [], Ladder: [], PromptTemplateContent: content });
    const revision = (number: number, content: string, more: Record<string, unknown>) => ({ Id: `rev_${number}`, EmployeeId: 'emp_1', Number: number, State: 'Active', Origin: 'Person', Evidence: [], CreatedUtc: '2026-03-12T10:00:00Z', Definition: definition(content), ...more });
    useMock(new MockFetch()
      .on('GET', '/api/v1/users', { status: 403, json: { Message: 'no' } })
      .on('POST', '/api/v1/employees/enumerate', { json: page([LEAD, WORKER]) })
      .otherwise(() => ({ json: page([revision(2, 'Review.\nFail on missing tests.', { Origin: 'PersonDirected', AuthorEmployeeId: 'emp_2', DirectedByUserId: 'usr_1', Reason: 'Reviews missed tests.' }), revision(1, 'Review.', { State: 'Superseded' })]) })));
    fake.quickPick.push((items: Array<{ description: string; detail: string }>) => {
      assert.match(items[0].description, /^Active \u00b7 Worker, asked by a person \u00b7 /);
      assert.strictEqual(items[0].detail, 'Reviews missed tests.');
      return items[0];
    });
    await action(EMPLOYEE_TEXT.showRevision).run(LEAD_RECORD);
    const document = String(fake.documents[0].content);
    assert.match(document, /^# Lead: Revision 2\n\n- \*\*Changed by\*\*: Worker, asked by a person\n- \*\*Reason\*\*: Reviews missed tests\./);
    assert.match(document, /### What changed\n\n#### Prompt text\n```diff\n {2}Review\.\n\+ Fail on missing tests\.\n```\n$/);
  });

  it('opens the track record: a range for few samples, what is missing in words, and the captain by name', async () => {
    const none = { Count: 0, Of: 0, Rate: null, Lower: null, Upper: null };
    const report = (more: Record<string, unknown>) => ({ EmployeeId: 'emp_3', EmployeeName: 'Judge', Records: [], Detection: [], Findings: { Raised: 0, Upheld: 0, NotUpheld: 0, Unsettled: 0 }, Precision: none, ...more });
    const judge = employee('emp_3', 'Judge', ['Judge'], { CurrentRevisionId: 'erv_2' });
    const open = async (more: Record<string, unknown>): Promise<string> => {
      fake.reset();
      useMock(new MockFetch().on('GET', '/api/v1/employees/emp_3', { json: judge }).on('GET', '/api/v1/employees/emp_3/track-record', { json: report(more) }).on('GET', '/api/v1/captains', { json: page([{ Id: 'cpt_1', Name: 'Ada' }]) }));
      await action(EMPLOYEE_TEXT.showTrackRecord).run({ id: 'emp_3', name: 'Judge' });
      return String(fake.documents[0].content);
    };
    assert.match(await open({}), /^# Judge: Track record\n[\s\S]*Nobody has measured yet how well this employee catches defects\.\n$/);
    const text = await open({
      Detection: [{ EmployeeId: 'emp_3', Duty: 'Judge', CaptainId: 'cpt_1', ModelIdentity: 'model:gpt-6.1', RevisionId: 'erv_1', DefectiveChanges: 8, CleanChanges: 8, Unreviewed: 2, FalseFindings: 0, DetectionRate: { Count: 15, Of: 15, Rate: 1, Lower: 0.796, Upper: 1 }, FalsePositiveRate: none, FirstReviewUtc: '2026-12-01T00:00:00Z', LastReviewUtc: '2026-12-02T00:00:00Z' }],
      Findings: { Raised: 150, Upheld: 140, NotUpheld: 9, Unsettled: 1 }, Precision: { Count: 140, Of: 150, Rate: 0.933, Lower: 0.882, Upper: 0.963 },
    });
    assert.match(text, /## Ada, gpt-6\.1\n\n- \*\*Planted defects found\*\*: 80% to 100% \(15 of 15, too few to be sure\)\n- \*\*Clean changes stopped by mistake\*\*: Not measured\n/);
    assert.match(text, /Earlier definition\n\nChanges without an answer: 2\./);
    assert.match(text, /\n---\n\n- \*\*Findings that held up\*\*: 93% \(140 of 150, likely 88% to 96%\)\n\nNot settled yet: 1\./);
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
