import * as assert from 'assert';
import { beforeEach, describe, it } from 'node:test';
import { conversationReducer, initialConversation } from '@dashboard/lib/askConversation';
import type { InboxItem } from 'armada-ai-client/types/models';
import { buildChatView } from '../../src/surfaces/ask/askViewModel';
import { executiveText } from '../../src/surfaces/ask/executivePicker';
import { answerProposal } from '../../src/surfaces/ask/proposalAnswers';
import { hostHandledRoute } from '../../src/surfaces/dashboard/protocol';
import { OpsStatusBar } from '../../src/surfaces/ops/opsStatusBar';
import { OpsStore } from '../../src/surfaces/ops/opsStore';
import { inboxTier, NEEDS_YOU_MORE_COMMAND, NeedsYouTreeProvider, type OpsNode } from '../../src/surfaces/ops/opsTrees';
import { useAdmiral, useSignedInUser } from '../../src/transport/hostClient';
import { MockFetch } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

function page(objects: unknown[], total = objects.length): Record<string, unknown> {
  return { Success: true, TotalRecords: total, Objects: objects, TotalMs: 1 };
}

function item(kind: string, n: number, tier?: string): InboxItem {
  return { id: `prp_${n}`, kind, tier, severity: 'Warning', title: `${kind} ${n}`, detail: '', entityType: null, entityId: `x_${n}`, href: '/inbox' } as InboxItem;
}

function admiral(): MockFetch {
  useAdmiral('http://127.0.0.1:7890', { secret: 'tok', header: 'Bearer' });
  return new MockFetch().install();
}

beforeEach(() => fake.reset());

describe('executive addresses', () => {
  it('opens talking to an executive in the chat view and keeps the desk, members and the create page as pages', () => {
    assert.deepStrictEqual(hostHandledRoute('/executives'), { command: 'armada.executive.open', args: [null, null] });
    assert.deepStrictEqual(hostHandledRoute('/executives?executive=emp_2&prompt=Why%3F'), { command: 'armada.executive.open', args: ['emp_2', 'Why?'] });
    assert.deepStrictEqual(hostHandledRoute('/executives/emp_2'), { command: 'armada.executive.open', args: ['emp_2', null] });
    assert.deepStrictEqual(hostHandledRoute('/executives/emp_2?tab=conversations'), { command: 'armada.executive.open', args: ['emp_2', null] });
    assert.strictEqual(hostHandledRoute('/executives/emp_2?tab=desk'), undefined);
    assert.strictEqual(hostHandledRoute('/executives/emp_2?tab=members'), undefined);
    assert.strictEqual(hostHandledRoute('/executives/new'), undefined);
    assert.deepStrictEqual(hostHandledRoute('/conversations/cnv_1'), { command: 'armada.conversations.open', args: ['cnv_1'] });
    assert.deepStrictEqual(hostHandledRoute('/artifacts/atf_1'), { command: 'armada.artifact.open', args: ['atf_1'] });
    assert.strictEqual(hostHandledRoute('/artifacts'), undefined);
    assert.deepStrictEqual(hostHandledRoute('/ask?prompt=hello'), { command: 'armada.executive.open', args: [null, 'hello'] }, 'the retired address keeps its prompt');
    assert.deepStrictEqual(hostHandledRoute('/ask/cnv_9'), { command: 'armada.conversations.open', args: ['cnv_9'] });
    assert.strictEqual(hostHandledRoute('/inbox'), undefined);
  });

  it('names an executive with its title', () => {
    assert.strictEqual(executiveText({ name: 'Ada', title: 'Head of releases' }), 'Ada, Head of releases');
    assert.strictEqual(executiveText({ name: 'Ada', title: null }), 'Ada');
  });
});

describe('the chat with an executive', () => {
  it('names the executive as the speaker and says who asks, why it needs you and why you are asked', () => {
    let state = initialConversation('cnv_1');
    state = conversationReducer(state, {
      type: 'proposal',
      proposal: {
        id: 'prp_1', conversationId: 'cnv_1', messageId: 'msg_2', toolName: 'dispatch', summaryText: 'Send out a mission', source: 'Captain', status: 'Pending',
        employeeId: 'emp_1', reason: 'OutsideSubtree', reasonText: 'The fix belongs to the release team.', approvers: [{ kind: 'User', id: 'usr_1', name: 'Dev', because: 'Owner of Ada' }],
      },
    });
    state = conversationReducer(state, { type: 'event', event: { type: 'conversation.message', conversationId: 'cnv_1', message: { id: 'msg_2', conversationId: 'cnv_1', sequence: 2, role: 'Assistant', kind: 'ActionProposal', contentText: 'I can do that', proposalId: 'prp_1' } } });
    const view = buildChatView(state, true, null, { speaker: 'Ada', userId: 'usr_1', employeeName: (id) => (id === 'emp_1' ? 'Ada' : null) });
    assert.strictEqual(view.speaker, 'Ada');
    const card = view.messages.find((m) => m.id === 'msg_2')?.card;
    assert.strictEqual(card?.asker, 'Ada asks for your approval');
    assert.deepStrictEqual(card?.facts, [
      { label: 'What it recommends, in its own words', text: 'The fix belongs to the release team.' },
      { label: 'Why it needs you', text: 'It concerns an employee outside its team.' },
      { label: 'Why you are asked', text: 'You are responsible for Ada.' },
    ]);
  });

  it('names the place a permission does not reach from what the server sent, not "this place"', () => {
    let state = initialConversation('cnv_1');
    state = conversationReducer(state, {
      type: 'proposal',
      proposal: {
        id: 'prp_1', conversationId: 'cnv_1', messageId: 'msg_2', toolName: 'dispatch', summaryText: 'Send out a mission', source: 'Captain', status: 'Pending',
        employeeId: 'emp_1', reason: 'OutOfScope', missingKind: 'Dispatch', missingPlace: [{ kind: 'Vessel', value: 'vsl_1', name: 'storefront' }],
      },
    });
    // The event of the message carries the proposal without the place; the place stays.
    state = conversationReducer(state, { type: 'proposal', proposal: { id: 'prp_1', conversationId: 'cnv_1', messageId: 'msg_2', toolName: 'dispatch', source: 'Captain', status: 'Pending', employeeId: 'emp_1', reason: 'OutOfScope', missingKind: 'Dispatch', missingPlace: null } });
    state = conversationReducer(state, { type: 'event', event: { type: 'conversation.message', conversationId: 'cnv_1', message: { id: 'msg_2', conversationId: 'cnv_1', sequence: 2, role: 'Assistant', kind: 'ActionProposal', contentText: 'I can do that', proposalId: 'prp_1' } } });
    const card = buildChatView(state, true, null, { speaker: 'Ada', userId: 'usr_1', employeeName: () => 'Ada' }).messages.find((m) => m.id === 'msg_2')?.card;
    assert.ok(card?.facts?.some((fact) => fact.label === 'Why it needs you' && fact.text === 'Its permission "Start work" does not reach Vessel: storefront.'), JSON.stringify(card?.facts));
  });

  it('tells a person who is not asked who can answer, and does not ask for their approval', () => {
    let state = initialConversation('cnv_1');
    state = conversationReducer(state, {
      type: 'proposal',
      proposal: {
        id: 'prp_1', conversationId: 'cnv_1', messageId: 'msg_2', toolName: 'dispatch', summaryText: 'Send out a mission', source: 'Captain', status: 'Pending',
        employeeId: 'emp_1', approvers: [{ kind: 'Person', id: 'usr_9', name: 'owner@armada', because: 'Owner of Ada' }],
      },
    });
    state = conversationReducer(state, { type: 'event', event: { type: 'conversation.message', conversationId: 'cnv_1', message: { id: 'msg_2', conversationId: 'cnv_1', sequence: 2, role: 'Assistant', kind: 'ActionProposal', contentText: 'I can do that', proposalId: 'prp_1' } } });
    const card = buildChatView(state, true, null, { speaker: 'Ada', userId: 'usr_1', employeeName: (id) => (id === 'emp_1' ? 'Ada' : null) }).messages.find((m) => m.id === 'msg_2')?.card;
    assert.strictEqual(card?.asker, 'Approval needed');
    assert.deepStrictEqual(card?.facts, [{ label: 'Who can answer', text: 'owner@armada' }]);
  });
});

describe('answering a request', () => {
  it('denies with the reason the person gives, and does nothing when the person closes the box', async () => {
    const mock = admiral().on('POST', '/api/v1/inbox/prp_1/answer', { json: { ItemId: 'prp_1', Kind: 'proposal', Option: 'deny', Proposal: { Id: 'prp_1', Status: 'Rejected' } } });
    fake.inputBox.push('Use the test script instead.');
    const denied = await answerProposal('prp_1', 'deny');
    assert.strictEqual(denied.outcome, 'sent');
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/inbox/prp_1/answer')[0].body, { Option: 'deny', Reason: 'Use the test script instead.' });
    fake.inputBox.push(undefined);
    assert.strictEqual((await answerProposal('prp_1', 'deny')).outcome, 'cancelled');
    assert.strictEqual(mock.calls('POST', '/api/v1/inbox/prp_1/answer').length, 1);
  });

  it('approves only what was shown, and says so when the request changed since', async () => {
    const mock = admiral().on('POST', '/api/v1/inbox/prp_1/answer', { status: 409, json: { Error: 'Conflict', Message: 'This proposal changed after you read it, so nothing ran.', Data: { Code: 'ProposalChanged' } } });
    const answered = await answerProposal('prp_1', 'approve', '0A1B2C3D4E5F6071');
    assert.strictEqual(answered.outcome, 'failed', 'it still waits, so it is not gone');
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/inbox/prp_1/answer')[0].body, { Option: 'approve', ArgumentsBasis: '0A1B2C3D4E5F6071' });
    assert.ok(fake.messages.some((m) => /changed after you read it/.test(m.text)), JSON.stringify(fake.messages));
  });

  it('shows what approving and allowing permits before it confirms', async () => {
    const mock = admiral()
      .on('GET', '/api/v1/inbox/prp_1', { json: { Id: 'prp_1', Kind: 'proposal', WaitingPeerName: 'Partner Co', Options: [{ Name: 'approve' }, { Name: 'approve_and_allow' }], Proposal: { Id: 'prp_1', Status: 'Pending', StandingAllow: { EmployeeId: 'emp_1', EmployeeName: 'Ada', Kind: 'Dispatch', KindText: 'Send out work', Scopes: [], RevokeHref: '/employees/emp_1', ApprovedBefore: 3, DeniedBefore: 0 } } } })
      .on('POST', '/api/v1/inbox/prp_1/answer', { json: { ItemId: 'prp_1', Kind: 'proposal', Option: 'approve_and_allow' } });
    fake.warning.push('Approve and allow');
    assert.strictEqual((await answerProposal('prp_1', 'allow')).outcome, 'sent');
    const shown = fake.messages.find((m) => m.text === 'Approve and allow from now on');
    assert.match(String((shown?.options as { detail?: string } | undefined)?.detail), /Send out work: Everywhere[\s\S]*3 approved, 0 denied[\s\S]*page of Ada, under Permissions[\s\S]*Partner Co can have it do from now on too/);
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/inbox/prp_1/answer')[0].body, { Option: 'approve_and_allow', Confirm: true });
  });

  it('reads the request again when the connection breaks, so the person learns whether the answer arrived', async () => {
    admiral()
      .on('POST', '/api/v1/inbox/prp_1/answer', { networkError: new TypeError('fetch failed') })
      .on('GET', '/api/v1/inbox/prp_1', { status: 404, json: { Error: 'NotFound' } });
    assert.strictEqual((await answerProposal('prp_1', 'approve')).outcome, 'sent');
    assert.ok(fake.messages.some((m) => m.text.includes('Your answer arrived.')));

    fake.reset();
    admiral()
      .on('POST', '/api/v1/inbox/prp_2/answer', { networkError: new TypeError('fetch failed') })
      .on('GET', '/api/v1/inbox/prp_2', { json: { Id: 'prp_2', Kind: 'proposal', Options: [] } });
    assert.strictEqual((await answerProposal('prp_2', 'approve')).outcome, 'failed');
    assert.ok(fake.messages.some((m) => m.text.includes('Your answer did not arrive. Nothing was decided.')));
  });

  it('says so when someone else answered first', async () => {
    admiral().on('POST', '/api/v1/inbox/prp_1/answer', { status: 409, json: { Error: 'Conflict', Message: 'answered' } });
    assert.strictEqual((await answerProposal('prp_1', 'approve')).outcome, 'gone');
    assert.ok(fake.messages.some((m) => m.text.includes('This no longer waits for an answer.')));
  });

  it('says Armada answered when no person is recorded, not only that it no longer waits', async () => {
    admiral().on('POST', '/api/v1/inbox/prp_1/answer', { status: 409, json: { Error: 'Conflict', Message: 'answered', Data: { Code: 'AlreadyAnswered', AnsweredByKind: 'Server', Answer: 'Released', AnsweredUtc: '2026-12-23T22:26:29Z' } } });
    assert.strictEqual((await answerProposal('prp_1', 'approve')).outcome, 'gone');
    assert.ok(fake.messages.some((m) => m.text.includes('Armada answered this, with no person recorded: Released')), JSON.stringify(fake.messages));
    assert.ok(!fake.messages.some((m) => m.text.includes('This no longer waits for an answer.')));
  });

  it('says you answered on another device when the first answer was your own', async () => {
    admiral().on('POST', '/api/v1/inbox/prp_1/answer', { status: 409, json: { Error: 'Conflict', Message: 'answered', Data: { Code: 'AlreadyAnswered', AnsweredByUserId: 'usr_me', AnsweredByName: 'admin@armada', Answer: 'Yes, as store credit', AnsweredUtc: '2026-12-23T22:26:29Z' } } });
    useSignedInUser('usr_me');
    assert.strictEqual((await answerProposal('prp_1', 'approve')).outcome, 'gone');
    assert.ok(fake.messages.some((m) => m.text.includes('You answered this on another device: Yes, as store credit')), JSON.stringify(fake.messages));
    fake.reset();
    admiral().on('POST', '/api/v1/inbox/prp_1/answer', { status: 409, json: { Error: 'Conflict', Message: 'answered', Data: { Code: 'AlreadyAnswered', AnsweredByUserId: 'usr_me', AnsweredByName: 'admin@armada', Answer: 'No', AnsweredUtc: '2026-12-23T22:26:29Z' } } });
    useSignedInUser('usr_other');
    await answerProposal('prp_1', 'approve');
    assert.ok(fake.messages.some((m) => m.text.includes('admin@armada answered this: No')), JSON.stringify(fake.messages));
  });

  it('says what moved when the question went out of date, and that nothing was applied', async () => {
    admiral().on('POST', '/api/v1/inbox/prp_1/answer', { status: 409, json: { Error: 'Conflict', Message: 'Out of date.', Data: { Code: 'Stale', Moved: 'The branch has other commits now than the ones you were asked about.', AnsweredUtc: '2026-12-19T16:39:00Z' } } });
    assert.strictEqual((await answerProposal('prp_1', 'approve')).outcome, 'gone');
    assert.ok(fake.messages.some((m) => m.text.includes('Out of date, so nothing was applied. The branch has other commits now than the ones you were asked about.')), JSON.stringify(fake.messages));
  });
});

describe('needs you and the status bar', () => {
  it('sorts items into answers, problems and notices, each tier a page at a time, and shows every tier', async () => {
    const wire = (i: InboxItem): Record<string, unknown> => ({ Id: i.id, Kind: i.kind, Tier: i.tier, Severity: i.severity, Title: i.title, Detail: '', EntityType: null, EntityId: i.entityId, Href: i.href });
    admiral().on('POST', '/api/v1/inbox/enumerate', { json: page([
      ...Array.from({ length: 20 }, (_, n) => wire(item('failed', n))),
      ...Array.from({ length: 30 }, (_, n) => wire(item('proposal', 100 + n, 'Decision'))),
      wire(item('model_alert', 200, 'Notice')),
    ]) });
    const store = new OpsStore({ isConnected: () => true });
    await store.refresh('inbox');
    assert.strictEqual(inboxTier(item('review', 1)), 'Decision', 'an Admiral before 2.0 sends no tier');
    const tree = new NeedsYouTreeProvider(store);
    const label = (r: OpsNode): string => (r.kind === 'group' || r.kind === 'message' ? r.label : r.kind);
    const roots = tree.getChildren();
    // A Monday with more than a page waiting still shows that something is good to know.
    assert.deepStrictEqual(roots.map(label), ['Waiting for your approval (30)', 'Needs intervention (20)', 'Good to know (1)']);
    const decisions = tree.getChildren(roots[0]);
    assert.strictEqual(decisions.length, 26);
    const more = decisions[25];
    assert.strictEqual(label(more), 'Show more (5 left)');
    assert.ok(more.kind === 'message' && more.command === NEEDS_YOU_MORE_COMMAND);
    assert.deepStrictEqual((tree.getTreeItem(more) as unknown as { command: { arguments: unknown[] } }).command.arguments, ['Decision']);
    assert.strictEqual(tree.getChildren(roots[1]).length, 20, 'a tier within a page has no Show more');
    tree.showMore('Decision');
    assert.strictEqual(tree.getChildren(tree.getChildren()[0]).length, 30);
    const proposal = tree.getTreeItem(decisions[0]) as unknown as { contextValue: string };
    assert.match(proposal.contextValue, /armadaInbox\.proposal\b/);
    assert.match(proposal.contextValue, /armadaInbox\.answerable\b/);
  });

  it('reads Needs You again on a timer, so an item that comes due by time alone shows without an event', async () => {
    let served = 0;
    admiral().on('POST', '/api/v1/inbox/enumerate', () => ({ json: page(served++ === 0 ? [] : [{ Id: 'trn_1', Kind: 'turn_waiting', Tier: 'Problem', Severity: 'Warning', Title: 'App Reviewer waits for an answer from CEO', Detail: '', EntityType: 'turn', EntityId: 'trn_1', Href: '/captains' }]) }));
    const ticks: Array<() => void> = [];
    let connected = true;
    const store = new OpsStore({ isConnected: () => connected, setInterval: (run) => { ticks.push(run); return { dispose: () => undefined }; } });
    await store.refresh('inbox');
    assert.strictEqual(store.inbox.length, 0);
    const watch = store.watchInbox();
    assert.strictEqual(ticks.length, 1, 'one timer');
    ticks[0]();
    await new Promise((r) => setTimeout(r, 10));
    assert.deepStrictEqual(store.inbox.map((i) => i.kind), ['turn_waiting']);
    connected = false;
    ticks[0]();
    await new Promise((r) => setTimeout(r, 10));
    assert.strictEqual(served, 2, 'nothing is asked while disconnected');
    watch.dispose();
  });

  it('counts the missions at work and shows when work is frozen', async () => {
    admiral()
      .on('GET', '/api/v1/missions/summaries', { json: page([]) })
      .on('POST', '/api/v1/inbox/enumerate', { json: page([{ Id: 'prp_1', Kind: 'proposal', Tier: 'Decision', Severity: 'Warning', Title: 'Ada asks', Detail: '', EntityType: null, EntityId: 'prp_1', Href: '/inbox' }, { Kind: 'failed', Tier: 'Problem', Severity: 'Critical', Title: 'Failed', Detail: '', EntityType: 'mission', EntityId: 'msn_1', Href: '/missions/msn_1' }]) })
      .on('POST', '/api/v1/freezes/enumerate', { json: page([{ Id: 'frz_1', Scope: 'Employee', ScopeId: 'emp_1', Reason: 'The release must wait.', State: 'Active' }], 2) });
    const store = new OpsStore({ isConnected: () => true });
    const bar = new OpsStatusBar(store);
    await Promise.all([store.refresh('missions'), store.refresh('inbox'), store.refresh('freezes')]);
    const [work, frozen] = fake.statusBarItems;
    assert.strictEqual(work.text, '$(pulse) 0');
    assert.deepStrictEqual(work.command, { command: 'armada.page.open', title: 'Open Missions', arguments: ['/missions'] });
    assert.ok(frozen.visible);
    assert.strictEqual(frozen.text, '$(debug-pause) 2 freezes');
    assert.match(String(frozen.tooltip), /Reason: The release must wait\./);
    assert.deepStrictEqual(frozen.command, { command: 'armada.page.open', title: 'See freezes', arguments: ['/server?tab=security&part=guards'] });
    bar.dispose();
  });
});
