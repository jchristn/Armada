import * as assert from 'assert';
import { beforeEach, describe, it } from 'node:test';
import type { HirePreview, MovePreview, Proposal, RetunePreview } from 'armada-ai-client/types/models';
import { employeeSpec } from '../../src/surfaces/organization/employeeSpec';
import { FormRunner, hireBody, hirePreviewText, moveConfirmation, parseDuties, registerOrgChanges, retuneBody, retuneChanges, retunePreviewText } from '../../src/surfaces/organization/orgChanges';
import { editedHire, hireRequestMarkdown, requestKind, retuneArguments, retuneRequestMarkdown, reviewRequest } from '../../src/surfaces/organization/orgRequests';
import { changedBy, changesMarkdown, trialTitle } from '../../src/surfaces/organization/organizationSay';
import { CHANGE_TEXT } from '../../src/surfaces/organization/organizationText';
import { employeeItem } from '../../src/surfaces/organization/organizationTree';
import { OpsStore } from '../../src/surfaces/ops/opsStore';
import { NeedsYouTreeProvider } from '../../src/surfaces/ops/opsTrees';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

function employee(id: string, name: string, more: Record<string, unknown> = {}): Record<string, unknown> {
  return { Id: id, Name: name, Title: null, Status: 'Active', Duties: ['Build'], ParentEmployeeId: null, Shared: false, HasOffice: false, IsBuiltIn: false, CreatedUtc: '2026-03-12T10:00:00Z', ...more };
}

const VP = employee('emp_vp', 'VP of Product', { Duties: ['Manage', 'Converse'] });
const DEV = employee('emp_dev', 'Engineer', { ParentEmployeeId: 'emp_vp', CreatedByEmployeeId: 'emp_vp' });
const QA = employee('emp_qa', 'QA Lead', { Duties: ['Test'] });

/** A form runner that fills the form with these values, asks for the live line, and submits once. */
function filling(values: Record<string, string>, seen: { live?: string; specTitle?: string; error?: string }): FormRunner {
  return async (spec, onSubmit, onChange) => {
    seen.specTitle = spec.title;
    // The form drops a live line that fails, as showForm does.
    seen.live = onChange ? await onChange(values).catch(() => undefined) : undefined;
    const outcome = await onSubmit(values);
    if ('error' in outcome) {
      seen.error = outcome.error;
      return undefined;
    }
    return outcome.result as never;
  };
}

function deps(form?: FormRunner, opened: unknown[] = [], changed: { count: number } = { count: 0 }) {
  return {
    requireConnected: async () => true,
    openConversation: async (request: unknown) => {
      opened.push(request);
    },
    workspaceVesselId: async () => 'vsl_open',
    onChanged: () => {
      changed.count++;
    },
    form,
  };
}

const command = (id: string) => fake.registered.get(id) as (arg?: unknown) => Promise<void>;

describe('organization changes: what is sent and what is said', () => {
  beforeEach(() => fake.reset());

  it('reads duties in any case and refuses one the catalog does not have', () => {
    assert.deepStrictEqual(parseDuties('build, judge reviewUsability'), ['Build', 'Judge', 'ReviewUsability']);
    assert.strictEqual(parseDuties('  '), null);
    assert.throws(() => parseDuties('Build, Cook'), /Unknown duty "Cook"/);
  });

  it('builds a hire with empty fields left out, and a retune that sends only what changes', () => {
    assert.deepStrictEqual(hireBody({ name: ' Ada ', title: '', templateId: 'etp_1', duties: '', parentEmployeeId: 'emp_vp', instructions: '', reason: 'more hands' }),
      { name: 'Ada', title: null, templateId: 'etp_1', duties: null, parentEmployeeId: 'emp_vp', instructions: null, reason: 'more hands' });
    const same = retuneBody({ duties: 'Test, Build', instructions: '', additionalInstructions: '', trial: '', reason: 'x' }, ['Build', 'Test']);
    assert.deepStrictEqual(same, { reason: 'x' });
    assert.ok(!retuneChanges(same), 'the same duties in another order change nothing');
    const changed = retuneBody({ duties: 'Build, Test, Judge', instructions: 'Cite missing tests.', additionalInstructions: '', trial: 'Shadow', reason: 'reviews miss tests' }, ['Build', 'Test']);
    assert.deepStrictEqual(changed, { duties: ['Build', 'Test', 'Judge'], instructions: 'Cite missing tests.', reason: 'reviews miss tests', trial: { kind: 'Shadow' } });
    assert.ok(retuneChanges(changed));
  });

  it('says what a hire, a move and a retune would do', () => {
    const hire = { outcome: 'Requested', message: 'Headcount 50 reached.', authority: [{ asked: { kind: 'Land' }, granted: null, cut: true, why: 'the hirer cannot land' }, { asked: { kind: 'Dispatch' }, granted: {}, cut: false, why: null }] } as unknown as HirePreview;
    assert.strictEqual(hirePreviewText(hire), 'It would wait for a person\'s approval in Needs You. Headcount 50 reached. Merge finished work would be cut down: the hirer cannot land');
    const move = { employeeName: 'Engineer', fromManagerName: 'VP of Product', toManagerName: null, moving: 3, authorityLost: [{ employeeName: 'Engineer', kind: 'Land', reason: 'passed down by VP of Product' }], refusals: [] } as unknown as MovePreview;
    const confirm = moveConfirmation(move);
    assert.strictEqual(confirm.message, 'Move Engineer from VP of Product to the top of the tree?');
    assert.match(confirm.detail, /^3 employees move, counting those below it\.\n\nPermissions taken back, because the new manager cannot pass them on:\n- Engineer: Merge finished work \(passed down by VP of Product\)$/);
    assert.match(moveConfirmation({ ...move, moving: 1, authorityLost: [] }).detail, /1 employee moves[\s\S]*No permission is taken back\./);
    const retune = { effect: 'StartsTrial', changes: [{ field: 'Instructions', class: 'Instructions', before: 'a', after: 'b' }], refusals: [{ code: 'Locked', message: 'Duties are locked.' }] } as unknown as RetunePreview;
    assert.strictEqual(retunePreviewText(retune), 'It starts a trial; the revision is used on a share of missions until the trial decides. Changes: Instructions. Duties are locked.');
    assert.strictEqual(changesMarkdown(retune.changes), '#### Instructions\n```diff\n- a\n+ b\n```');
  });
});

describe('the organization in words', () => {
  it('shows only the lines that differ, with a line of context, and keeps a code block inside the diff', () => {
    assert.strictEqual(changesMarkdown([{ field: 'OverrunAction', class: null, before: 'a\nb\nc\nd', after: 'a\nb\nX\nd' }]), '#### On overrun\n```diff\n  b\n- c\n+ X\n  d\n```');
    assert.strictEqual(changesMarkdown([{ field: 'PromptTemplateContent', class: 'Instructions', before: 'a', after: '```\ncode\n```' }]), '#### Instructions\n````diff\n- a\n+ ```\n+ code\n+ ```\n````');
  });

  it('says whether a person asked for a revision or the employee decided, and what a trial came to', () => {
    const names = new Map([['emp_vp', 'VP of Product'], ['usr_1', 'Ada Park']]);
    const by = { authorEmployeeId: 'emp_vp', authorUserId: null, directedByUserId: 'usr_1', origin: 'PersonDirected' } as const;
    assert.strictEqual(changedBy(by, names), 'VP of Product, asked by Ada Park');
    assert.strictEqual(changedBy({ ...by, directedByUserId: null, origin: 'SelfInitiated' }, names), 'VP of Product, on its own');
    assert.strictEqual(changedBy({ ...by, authorEmployeeId: null, authorUserId: 'usr_9', directedByUserId: null, origin: 'Person' }, names), 'a person');
    assert.strictEqual(changedBy({ ...by, authorEmployeeId: null, directedByUserId: null, origin: 'Upgrade' }, names), 'Armada');
    assert.strictEqual(trialTitle({ kind: 'Shadow', revisionNumber: 4, state: 'Finished', outcome: 'Better' } as never), 'Shadow run of revision 4: Finished, Better');
    assert.strictEqual(trialTitle({ kind: 'Trial', revisionNumber: 4, state: 'Stopped', outcome: 'Stopped' } as never), 'Trial of revision 4: Stopped');
  });
});

describe('organization changes: the commands', () => {
  beforeEach(() => fake.reset());

  it('hires under the employee of the row, with the preview as the live line', async () => {
    const mock = useMock(new MockFetch()
      .on('POST', '/api/v1/employees/enumerate', { json: page([VP, DEV]) })
      .on('POST', '/api/v1/employee-templates/enumerate', { json: page([{ Id: 'etp_1', Name: 'qa-lead', Title: 'QA Lead', Duties: ['Test'] }]) })
      .on('POST', '/api/v1/employees/hire/preview', { json: { Outcome: 'Hired', Message: null, Authority: [], Guards: [], Employee: QA } })
      .on('POST', '/api/v1/employees/hire', { json: { Outcome: 'Hired', Employee: QA, Authority: [], Message: 'Hired.' } }));
    const seen: { live?: string; specTitle?: string } = {};
    const changed = { count: 0 };
    const registered = registerOrgChanges(deps(filling({ name: 'QA Lead', templateId: 'etp_1', duties: 'test', parentEmployeeId: 'emp_vp' }, seen), [], changed));
    await command('armada.employee.hire')('emp_vp');
    assert.strictEqual(seen.specTitle, 'Hire an Employee');
    assert.strictEqual(seen.live, 'It would be hired now.');
    const [sent] = mock.calls('POST', '/api/v1/employees/hire').map((r) => r.body);
    assert.deepStrictEqual([sent.name, sent.templateId, sent.duties, sent.parentEmployeeId], ['QA Lead', 'etp_1', ['Test'], 'emp_vp']);
    assert.match(fake.messages.map((m) => m.text).join('\n'), /hired QA Lead/);
    assert.strictEqual(changed.count, 1);
    for (const d of registered) d.dispose();
  });

  it('says when a hire waits for approval, and keeps the form open on a missing name', async () => {
    useMock(new MockFetch()
      .on('POST', '/api/v1/employees/enumerate', { json: page([VP]) })
      .on('POST', '/api/v1/employee-templates/enumerate', { status: 500, json: { Message: 'no templates' } })
      .on('POST', '/api/v1/employees/hire', { json: { Outcome: 'Requested', Employee: null, Authority: [], HireRequestId: 'prp_1', Message: 'Filed as hire request prp_1.' } }));
    const seen: { error?: string } = {};
    const registered = registerOrgChanges(deps(filling({ name: ' ' }, seen)));
    await command('armada.employee.hire')();
    assert.strictEqual(seen.error, 'Name is required.');
    registerOrgChanges(deps(filling({ name: 'Ada' }, {})));
    await command('armada.employee.hire')();
    assert.match(fake.messages.map((m) => m.text).join('\n'), /hire of Ada waits for approval in Needs You/);
    for (const d of registered) d.dispose();
  });

  it('moves only after showing the authority it would lose, and not when refused or dismissed', async () => {
    const preview = { EmployeeId: 'emp_dev', EmployeeName: 'Engineer', FromManagerId: 'emp_vp', FromManagerName: 'VP of Product', ToManagerId: 'emp_qa', ToManagerName: 'QA Lead', Moving: 1, AuthorityLost: [{ ItemId: 'aut_1', EmployeeId: 'emp_dev', EmployeeName: 'Engineer', Kind: 'Land', Reason: 'passed down by VP of Product' }], Refusals: [] };
    let refuse = false;
    const mock = useMock(new MockFetch()
      .on('POST', '/api/v1/employees/enumerate', { json: page([VP, DEV, QA]) })
      .on('POST', '/api/v1/employees/emp_dev/move/preview', () => ({ json: refuse ? { ...preview, Refusals: [{ Code: 'Cycle', Message: 'QA Lead is below Engineer.' }] } : preview }))
      .on('POST', '/api/v1/employees/emp_dev/move', { json: { Kind: 'Move', Employee: DEV, AuthorityRevoked: [], ReportsMoved: [], InboxItemsClosed: 0 } }));
    const registered = registerOrgChanges(deps());
    const pickQa = (items: Array<{ id: string; label: string }>) => {
      assert.ok(!items.some((i) => i.id === 'emp_dev' || i.id === 'emp_vp'), 'neither itself nor its current manager is offered');
      return items.find((i) => i.id === 'emp_qa');
    };
    fake.quickPick.push(pickQa);
    fake.warning.push(() => undefined);
    await command('armada.employee.move')('emp_dev');
    assert.strictEqual(mock.calls('POST', '/api/v1/employees/emp_dev/move').length, 0, 'dismissed');
    const asked = fake.messages.find((m) => m.level === 'warning');
    assert.strictEqual(asked?.text, 'Move Engineer from VP of Product to QA Lead?');
    assert.match(String((asked?.options as { detail: string }).detail), /Permissions taken back, because the new manager cannot pass them on:\n- Engineer: Merge finished work/);
    fake.quickPick.push(pickQa);
    fake.warning.push(() => 'Move');
    await command('armada.employee.move')('emp_dev');
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/employees/emp_dev/move').map((r) => r.body.managerId), ['emp_qa']);
    refuse = true;
    fake.quickPick.push(pickQa);
    await command('armada.employee.move')('emp_dev');
    assert.strictEqual(mock.calls('POST', '/api/v1/employees/emp_dev/move').length, 1, 'a refused move is not sent');
    assert.match(fake.messages.map((m) => m.text).join('\n'), /refused\. QA Lead is below Engineer\./);
    for (const d of registered) d.dispose();
  });

  it('retunes with a reason, says what it became, and refuses an empty change', async () => {
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/employees/emp_dev', { json: { ...DEV, Duties: ['Build', 'Test'] } })
      .on('POST', '/api/v1/employees/emp_dev/retune/preview', { json: { EmployeeId: 'emp_dev', EmployeeName: 'Engineer', Classes: ['Instructions'], Changes: [{ Field: 'Instructions', Class: 'Instructions', Before: 'a', After: 'b' }], Effect: 'Activates', Refusals: [], Evidence: [], LockedFields: [] } })
      .on('POST', '/api/v1/employees/emp_dev/retune', { json: { Preview: {}, Employee: DEV, Revision: { Number: 4 }, Trial: null, ProposalId: null } }));
    const seen: { live?: string; error?: string } = {};
    const registered = registerOrgChanges(deps(filling({ duties: 'Build, Test', instructions: 'Cite missing tests.', reason: 'reviews miss tests', trial: '' }, seen)));
    await command('armada.employee.retune')('emp_dev');
    assert.strictEqual(seen.live, 'It takes effect now as a new revision. Changes: Instructions.');
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/employees/emp_dev/retune').map((r) => [r.body.instructions, r.body.reason, r.body.duties]), [['Cite missing tests.', 'reviews miss tests', undefined]]);
    assert.match(fake.messages.map((m) => m.text).join('\n'), /retuned Engineer: revision 4/);
    const empty: { live?: string; error?: string } = {};
    registerOrgChanges(deps(filling({ duties: 'Test, Build', reason: 'nothing' }, empty)));
    await command('armada.employee.retune')('emp_dev');
    assert.deepStrictEqual([empty.live, empty.error], ['Nothing changes yet.', 'Nothing changes yet.']);
    assert.strictEqual(mock.calls('POST', '/api/v1/employees/emp_dev/retune').length, 1);
    for (const d of registered) d.dispose();
  });

  it('talks with an employee on the vessel open in the window, and stops a running trial', async () => {
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/employees/emp_dev', { json: DEV })
      .on('POST', '/api/v1/trials/enumerate', { json: page([{ Id: 'trl_1', EmployeeId: 'emp_dev', Kind: 'Trial', State: 'Running', Outcome: null, RevisionNumber: 5, CandidateRuns: 4, CandidatePassed: 3, BaselineRuns: 4, BaselinePassed: 2, CreatedUtc: '2026-03-12T10:00:00Z' }]) })
      .on('POST', '/api/v1/trials/trl_1/stop', { json: { Id: 'trl_1', State: 'Stopped' } }));
    const opened: unknown[] = [];
    const registered = registerOrgChanges(deps(undefined, opened));
    await command('armada.employee.talk')('emp_dev');
    assert.deepStrictEqual(opened, [{ title: 'Talk with Engineer', employeeId: 'emp_dev', vesselId: 'vsl_open' }]);
    fake.quickPick.push((items: Array<{ label: string; detail: string }>) => {
      assert.strictEqual(items[0].label, 'Trial of revision 5: Running');
      assert.strictEqual(items[0].detail, 'New revision: 3 of 4 missions passed. Revision in use: 2 of 4.');
      return items[0];
    });
    fake.quickPick.push((items: Array<{ stop: boolean }>) => items.find((i) => i.stop));
    fake.inputBox.push('worse on the pack');
    await command('armada.employee.trials')('emp_dev');
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/trials/trl_1/stop').map((r) => r.body.reason), ['worse on the pack']);
    assert.match(fake.messages.map((m) => m.text).join('\n'), /the trial was stopped/);
    for (const d of registered) d.dispose();
  });

  it('offers the changes on the employee page too, retune only for an employee of your own', () => {
    const labels = (record: Record<string, unknown>): string[] => (employeeSpec().actions ?? []).filter((a) => !a.when || a.when(record)).map((a) => a.label);
    const own = labels({ id: 'emp_dev', status: 'Active', isBuiltIn: false });
    for (const label of [CHANGE_TEXT.talkAction, CHANGE_TEXT.hireAction, CHANGE_TEXT.moveAction, CHANGE_TEXT.retuneAction, CHANGE_TEXT.trialsAction]) assert.ok(own.includes(label), label);
    assert.ok(!labels({ id: 'emp_x', status: 'Active', isBuiltIn: true }).includes(CHANGE_TEXT.retuneAction));
    assert.ok(!labels({ id: 'emp_x', status: 'Retired', isBuiltIn: false }).includes(CHANGE_TEXT.moveAction));
  });
});

describe('the organization view: provenance and advice', () => {
  it('says who hired an employee and since when, and counts the advice about it', () => {
    const node = { employee: { id: 'emp_dev', name: 'Engineer', title: null, duties: ['Build'], status: 'Active', createdByEmployeeId: 'emp_vp', createdUtc: '2026-03-12T10:00:00Z', isBuiltIn: false, shared: false, hasOffice: false, parentEmployeeId: 'emp_vp' }, depth: 1, reports: [] } as never;
    const item = employeeItem(node, 'VP of Product', { hiredBy: 'VP of Product', advice: [{ kind: 'Idle', employeeId: 'emp_dev', employeeName: 'Engineer', relatedEmployeeId: null, relatedEmployeeName: null, message: 'Engineer has done no work in 30 days.', suggestion: 'Retire it or give it work.' }] });
    assert.strictEqual(item.description, 'No work in thirty days \u00b7 Build');
    const tooltip = (item.tooltip as { value: string }).value;
    assert.match(tooltip, /Hired by VP of Product \u00b7 Since /);
    assert.match(tooltip, /Advice:\n- Engineer has done no work in 30 days\\. Retire it or give it work\\./);
    const byPerson = employeeItem({ employee: { ...(node as { employee: object }).employee, createdByEmployeeId: null, createdByUserId: 'usr_1' }, depth: 0, reports: [] } as never);
    assert.match((byPerson.tooltip as { value: string }).value, /Created by a person/);
    // As the Org Chart's dot (AG-13.2): advice colors the icon, no advice leaves it plain.
    assert.strictEqual((item.iconPath as { color?: { id: string } }).color?.id, 'list.warningForeground');
    assert.strictEqual((byPerson.iconPath as { color?: unknown }).color, undefined);
  });
});

describe('hire and retune requests in Needs You', () => {
  beforeEach(() => fake.reset());

  const HIRE_ITEM = { id: 'prp_h', kind: 'proposal', tier: 'Decision', severity: 'Warning', title: 'Ask approval: Hire QA Lead', detail: '', entityType: 'proposal', entityId: 'prp_h', missingKind: 'Hire', options: ['approve', 'deny', 'snooze'], href: '/ask/cnv_1' } as never;
  const RETUNE_ITEM = { ...(HIRE_ITEM as object), id: 'prp_r', entityId: 'prp_r', missingKind: 'Retune', title: 'Ask approval: retune Engineer' } as never;
  const HIRE_RECORD = { Id: 'prp_h', Status: 'Pending', EmployeeId: 'emp_vp', EmployeeName: 'VP of Product', ConversationId: 'cnv_1', Hire: { Name: 'QA Lead', Title: 'Quality', Duties: ['Test'], ParentEmployeeId: 'emp_vp', Instructions: 'Find the gaps.' }, Summary: 'Hire QA Lead as Quality under emp_vp', ReasonText: 'Headcount 50 reached.', CreatedUtc: '2026-03-12T10:00:00Z' };

  it('knows a request by the authority it lacks, and not a request for the authority itself', () => {
    assert.strictEqual(requestKind(HIRE_ITEM), 'hire');
    assert.strictEqual(requestKind(RETUNE_ITEM), 'retune');
    assert.strictEqual(requestKind({ ...(HIRE_ITEM as object), options: ['deny', 'snooze'] } as never), undefined);
    assert.strictEqual(requestKind({ ...(HIRE_ITEM as object), missingKind: 'Land' } as never), undefined);
    assert.strictEqual(requestKind({ ...(HIRE_ITEM as object), kind: 'review' } as never), undefined);
  });

  it('reads the retune a request asks for, in any case of the argument names', () => {
    assert.deepStrictEqual(retuneArguments('{"EmployeeId":"emp_dev","Instructions":"x","Reason":"y","Trial":null}'), { employeeId: 'emp_dev', request: { instructions: 'x', reason: 'y' } });
    assert.strictEqual(retuneArguments('{"instructions":"x"}'), undefined);
    assert.strictEqual(retuneArguments('not json'), undefined);
  });

  it('writes the request as a document with the definition or the diff', () => {
    const hire = hireRequestMarkdown({ id: 'prp_h', summary: 'Hire QA Lead', employeeName: 'VP of Product', reasonText: 'Headcount 50 reached.', hire: { name: 'QA Lead', title: 'Quality', duties: ['Test'], parentEmployeeId: 'emp_vp', instructions: 'Find the gaps.' } } as never, 'VP of Product');
    assert.match(hire, /^# Hire request: Hire QA Lead\n\nAsked by VP of Product\n\n### Why\n\nHeadcount 50 reached\.\n\n### Proposed definition\n\n- \*\*Name\*\*: QA Lead\n- \*\*Title\*\*: Quality\n- \*\*Manager\*\*: VP of Product/);
    assert.match(hire, /- Test: writes and runs tests[\s\S]*### Instructions\n\nFind the gaps\.\n$/);
    // Without a manager the hire reports to the employee that asked (the server's rule), not to a person.
    const unplaced = hireRequestMarkdown({ id: 'prp_u', summary: 'Hire Tester', employeeName: 'VP of Product', hire: { name: 'Tester' } } as never);
    assert.match(unplaced, /- \*\*Manager\*\*: VP of Product/);
    assert.doesNotMatch(unplaced, /answers to a person/);
    assert.match(hireRequestMarkdown({ id: 'prp_n', summary: 'Hire Tester', hire: { name: 'Tester' } } as never), /- \*\*Manager\*\*: The employee that asks/);
    const retune = retuneRequestMarkdown({ summaryText: 'Retune Engineer', reasonText: 'Reviews miss tests.' } as Proposal, 'Engineer', { explanation: 'A self-initiated retune.', changes: [{ field: 'Instructions', class: 'Instructions', before: 'old', after: 'new' }] } as never);
    assert.match(retune, /^# Retune request: Engineer\n\nRetune Engineer\n\n### Why\n\nReviews miss tests\.\n\n### Changes\n\nA self-initiated retune\.\n\n#### Instructions\n```diff\n- old\n\+ new\n```\n$/);
    assert.match(retuneRequestMarkdown({} as Proposal, 'emp_x', undefined, 'gone'), /The diff could not be read: gone/);
    assert.deepStrictEqual(editedHire({ name: 'QA Lead', templateId: 'etp_1', duties: ['Test'] }, { name: 'QA Lead 2', duties: '' }),
      { name: 'QA Lead 2', title: null, templateId: 'etp_1', duties: ['Test'], parentEmployeeId: null, instructions: null, reason: null });
  });

  it('shows a hire request, then approves it as edited or denies it with a reason', async () => {
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/inbox/prp_h', { json: { Id: 'prp_h', Kind: 'proposal', Options: [], Proposal: { Id: 'prp_h', ConversationId: 'cnv_1', ToolName: 'hire_employee', Source: 'Captain', Status: 'Pending' } } })
      .on('GET', '/api/v1/hire-requests/prp_h', { json: HIRE_RECORD })
      .on('GET', '/api/v1/employees/emp_vp', { json: VP })
      .on('POST', '/api/v1/employees/enumerate', { json: page([VP]) })
      .on('POST', '/api/v1/hire-requests/prp_h/approve', { json: { ...HIRE_RECORD, Status: 'Executed', ResultText: 'Hired QA Lead 2.' } })
      .on('POST', '/api/v1/hire-requests/prp_h/deny', { json: { ...HIRE_RECORD, Status: 'Denied' } }));
    fake.quickPick.push((items: Array<{ label: string; choice: string }>) => {
      assert.deepStrictEqual(items.map((i) => i.choice), ['approve', 'edit', 'deny', 'conversation']);
      return items.find((i) => i.choice === 'edit');
    });
    assert.ok(await reviewRequest(HIRE_ITEM, filling({ name: 'QA Lead 2', title: 'Quality', duties: 'Test, Judge', parentEmployeeId: 'emp_vp', instructions: 'Find the gaps.', reason: '' }, {})));
    assert.match(String(fake.documents[0].content), /# Hire request: Hire QA Lead as Quality under VP of Product[\s\S]*\*\*Manager\*\*: VP of Product/);
    const [approved] = mock.calls('POST', '/api/v1/hire-requests/prp_h/approve').map((r) => r.body);
    assert.deepStrictEqual([approved.hire.name, approved.hire.duties], ['QA Lead 2', ['Test', 'Judge']]);
    assert.match(fake.messages.map((m) => m.text).join('\n'), /approved\. Hired QA Lead 2\./);
    fake.quickPick.push((items: Array<{ choice: string }>) => items.find((i) => i.choice === 'deny'));
    fake.inputBox.push('not this quarter');
    await reviewRequest(HIRE_ITEM);
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/hire-requests/prp_h/deny').map((r) => r.body.reason), ['not this quarter']);
  });

  it('offers Approve and allow from now on when the request takes it, as the dashboard and the TUI do, and asks first', async () => {
    const detail = { Id: 'prp_h', Kind: 'proposal', Options: [{ Name: 'approve' }, { Name: 'approve_and_allow' }, { Name: 'deny' }], Proposal: { Id: 'prp_h', ConversationId: 'cnv_1', ToolName: 'hire_employee', Source: 'Captain', Status: 'Pending', ArgumentsBasis: 'ab12', StandingAllow: { EmployeeId: 'emp_vp', EmployeeName: 'VP of Product', Kind: 'Hire', KindText: 'Add employees to its team', Scopes: [{ Kind: 'Duty', Value: 'Research' }], ApprovedBefore: 0, DeniedBefore: 0 } } };
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/inbox/prp_h', { json: detail })
      .on('GET', '/api/v1/hire-requests/prp_h', { json: HIRE_RECORD })
      .on('GET', '/api/v1/employees/emp_vp', { json: VP })
      .on('POST', '/api/v1/inbox/prp_h/answer', { json: { ItemId: 'prp_h', Kind: 'proposal', Option: 'approve_and_allow' } }));
    fake.quickPick.push((items: Array<{ choice: string }>) => {
      assert.deepStrictEqual(items.map((i) => i.choice), ['approve', 'allow', 'edit', 'deny', 'conversation']);
      return items.find((i) => i.choice === 'allow');
    });
    fake.warning.push('Approve and allow');
    assert.ok(await reviewRequest(HIRE_ITEM));
    assert.ok(fake.messages.some((m) => m.level === 'warning' && /Approve and allow from now on/.test(m.text)), 'it asks first');
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/inbox/prp_h/answer').map((r) => [r.body.Option, r.body.Confirm, r.body.ArgumentsBasis]), [['approve_and_allow', true, 'ab12']]);
    assert.strictEqual(mock.calls('POST', '/api/v1/hire-requests/prp_h/approve').length, 0);
  });

  it('shows a hire request again as it reads now when it changed before the approval, and nothing ran', async () => {
    let reads = 0;
    const changed = { ...HIRE_RECORD, Hire: { ...HIRE_RECORD.Hire, Duties: ['Test', 'Build'] }, ArgumentsBasis: 'b2' };
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/inbox/prp_h', { json: { Id: 'prp_h', Kind: 'proposal', Options: [], Proposal: { Id: 'prp_h', ConversationId: 'cnv_1', ToolName: 'hire_employee', Source: 'Captain', Status: 'Pending' } } })
      .on('GET', '/api/v1/hire-requests/prp_h', () => ({ json: reads++ === 0 ? { ...HIRE_RECORD, ArgumentsBasis: 'b1' } : changed }))
      .on('GET', '/api/v1/employees/emp_vp', { json: VP })
      .on('POST', '/api/v1/hire-requests/prp_h/approve', (req) => (req.body.argumentsBasis === 'b1'
        ? { status: 409, json: { Error: 'Conflict', Message: 'This hire request changed after you read it, so nothing ran. Read it again, and approve or deny the hire it asks for now.', Data: { Code: 'ProposalChanged' } } }
        : { json: { ...changed, Status: 'Executed', ResultText: 'Hired QA Lead.' } })));
    fake.quickPick.push((items: Array<{ choice: string }>) => items.find((i) => i.choice === 'approve'));
    fake.quickPick.push(() => undefined);
    assert.ok(await reviewRequest(HIRE_ITEM));
    const said = fake.messages.map((m) => m.text).join('\n');
    assert.match(said, /This hire request changed after you read it, so nothing ran\./);
    assert.doesNotMatch(said, /409/);
    assert.strictEqual(fake.documents.length, 2, 'the request is shown again');
    assert.match(String(fake.documents[1].content), /Build/);
    assert.strictEqual(mock.calls('POST', '/api/v1/hire-requests/prp_h/approve').length, 1);
  });

  it('shows a retune request with its diff and answers it through Needs You', async () => {
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/inbox/prp_r', { json: { Id: 'prp_r', Kind: 'proposal', Options: [], Proposal: { Id: 'prp_r', ConversationId: 'cnv_1', ToolName: 'retune_employee', ArgumentsText: '{"employeeId":"emp_dev","instructions":"new"}', SummaryText: 'Retune Engineer', ReasonText: 'Reviews miss tests.', Source: 'Captain', Status: 'Pending' } } })
      .on('POST', '/api/v1/employees/emp_dev/retune/preview', { json: { EmployeeId: 'emp_dev', EmployeeName: 'Engineer', Changes: [{ Field: 'Instructions', Class: 'Instructions', Before: 'old', After: 'new' }], Effect: 'Activates', Refusals: [], Explanation: '' } })
      .on('POST', '/api/v1/inbox/prp_r/answer', { json: { ItemId: 'prp_r', Kind: 'proposal', Option: 'approve' } }));
    fake.quickPick.push((items: Array<{ choice: string }>) => {
      assert.ok(!items.some((i) => i.choice === 'edit'), 'a retune is approved or denied as asked');
      return items.find((i) => i.choice === 'approve');
    });
    assert.ok(await reviewRequest(RETUNE_ITEM));
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/employees/emp_dev/retune/preview').map((r) => r.body.instructions), ['new']);
    assert.match(String(fake.documents[0].content), /# Retune request: Engineer[\s\S]*- old\n\+ new/);
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/inbox/prp_r/answer').map((r) => r.body.Option), ['approve']);
  });

  it('leaves any other proposal to the usual page, and marks requests in the view', async () => {
    useMock(new MockFetch()
      .on('GET', '/api/v1/inbox/prp_h', { json: { Id: 'prp_h', Kind: 'proposal', Options: [], Proposal: { Id: 'prp_h', ConversationId: 'cnv_1', ToolName: 'land_mission', Source: 'Captain', Status: 'Pending' } } })
      .on('POST', '/api/v1/inbox/enumerate', { json: page([{ Id: 'prp_h', Kind: 'proposal', Tier: 'Decision', Severity: 'Warning', Title: 'Ask approval: Hire QA Lead', Detail: '', EntityType: 'proposal', EntityId: 'prp_h', EntityName: 'Hire QA Lead', MissingKind: 'Hire', Options: ['approve', 'deny'], Href: '/ask/cnv_1' }]) }));
    assert.strictEqual(await reviewRequest(HIRE_ITEM), false);
    assert.strictEqual(fake.documents.length, 0);
    const store = new OpsStore({ isConnected: () => true });
    await store.refresh('inbox');
    const tree = new NeedsYouTreeProvider(store);
    const [group] = tree.getChildren();
    const item = tree.getTreeItem(tree.getChildren(group)[0]) as unknown as { description: string; contextValue: string; iconPath: { id: string } };
    assert.strictEqual(item.description, 'Hire request');
    assert.match(item.contextValue, /armadaInbox\.request\.hire\b/);
    assert.strictEqual(item.iconPath.id, 'person-add');
  });
});
