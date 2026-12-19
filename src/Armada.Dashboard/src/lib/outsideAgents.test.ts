import { describe, expect, it } from 'vitest';
import type { A2APeer, AgentTask, AgentTaskEvent, Employee } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { eventIsCaller, eventText, taskArtifacts } from './agentTasks';
import { a2aBase, actNames, cardUrl, isWider, knownExposure, peerReaches, whatTheyCanAsk, whoCanReach } from './exposure';
import { peerForm, peerFormError, peerScope } from './peers';
import { cardDifferences, outsideCard, REMOTE_DUTIES, signatureState } from './remoteAgents';
import { networkError, secretNameError } from './secrets';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const employee = (over: Partial<Employee> = {}) => ({ id: 'emp_qa', name: 'Quinn', duties: ['Test'], hasOffice: false, status: 'Active', exposure: 'Tenant', ...over }) as Employee;
const peer = (over: Partial<A2APeer> = {}) => ({ id: 'apr_1', name: 'Partner', state: 'Active', employees: [], duties: [], tasksPerHour: 60, tasksAtOnce: 5, tasksPerDay: 500, ...over }) as A2APeer;

describe('who can reach an employee', () => {
  it('names the peers that can, and leaves out the suspended', () => {
    const peers = [peer({ employees: ['emp_qa'] }), peer({ name: 'Night', duties: ['Test'] }), peer({ name: 'Gone', state: 'Suspended', employees: ['emp_qa'] }), peer({ name: 'Other', duties: ['Judge'] })];
    expect(whoCanReach(t, 'Tenant', employee(), peers).join(' ')).toContain('These peers can send it tasks too: Partner, Night.');
    expect(whoCanReach(t, 'Tenant', employee(), [peers[0]]).join(' ')).toContain('This peer can send it tasks too: Partner.');
    expect(whoCanReach(t, 'Tenant', employee(), []).join(' ')).toContain('None of your peers can send it tasks.');
    expect(peerReaches(peers[2], employee())).toBe(false);
  });

  it('says that the peers are unknown instead of saying that there are none', () => {
    expect(whoCanReach(t, 'Tenant', employee(), null).join(' ')).toContain('Your peers could not be read');
  });

  it('says who reads the card, and that nobody does when it is not exposed', () => {
    expect(whoCanReach(t, 'Public', employee(), [])[0]).toContain('Anybody who has the address can read the card of Quinn without signing in');
    expect(whoCanReach(t, 'Tenant', employee(), [])[0]).toBe('Only a caller with a credential can read the card of Quinn.');
    expect(whoCanReach(t, 'None', employee(), [peer({ employees: ['emp_qa'] })])).toHaveLength(1);
  });

  it('never understates an exposure it does not know', () => {
    expect(knownExposure('World')).toBe('Public');
    expect(knownExposure(null)).toBe('None');
    expect(isWider('Public', 'Tenant')).toBe(true);
    expect(isWider('None', 'Tenant')).toBe(false);
  });

  it('says what callers can have it do, from its duties and its state', () => {
    expect(whatTheyCanAsk(t, employee({ duties: ['Test', 'Judge'] }), [])[0]).toContain('with these duties: Test, Judge.');
    expect(whatTheyCanAsk(t, employee({ duties: ['Converse'], hasOffice: true }), [])).toEqual([expect.stringContaining('ask it questions'), expect.stringContaining('may do nothing alone')]);
    expect(whatTheyCanAsk(t, employee({ duties: [] }), [])).toEqual(['It has no duty, so it refuses every task.']);
    expect(whatTheyCanAsk(t, employee({ status: 'Frozen' }), ['Start work'])).toEqual(['It is frozen, so it refuses every task until a person releases it.']);
  });

  it('keeps a peer, which works on no vessel, apart from the people of the tenant', () => {
    const lines = whatTheyCanAsk(t, employee({ duties: ['Test'] }), []).join(' ');
    expect(lines).toContain('People and tokens of your tenant can start missions');
    expect(lines).toContain('A peer can only ask');
  });

  it('says that a caller can have it use the permissions it holds, and which', () => {
    const item = (kind: string, state = 'Active') => ({ kind, state }) as never;
    const acts = actNames([item('Dispatch'), item('Dispatch'), item('Hire', 'Revoked')]);
    expect(acts).toEqual(['Start work']);
    const lines = whatTheyCanAsk(t, employee(), acts).join(' ');
    expect(lines).toContain('it may also do it because they ask: Start work.');
    expect(lines).toContain('Anything else waits for a person');
    expect(whatTheyCanAsk(t, employee(), null).join(' ')).toContain('What it may do alone, it may also do because they ask.');
  });

  it('reads where the server is published from a card', () => {
    expect(a2aBase('https://proxy.example/instances/home/a2a/default/qa')).toBe('https://proxy.example/instances/home');
    expect(a2aBase('https://agents.example/reviewer')).toBeNull();
    expect(a2aBase(undefined)).toBeNull();
  });

  it('builds the address of the card', () => {
    expect(cardUrl('https://armada.example/', 'default', 'qa lead')).toBe('https://armada.example/a2a/default/qa%20lead/.well-known/agent-card.json');
  });
});

describe('peers', () => {
  it('splits a scope into those it reaches and those that are not exposed', () => {
    const scope = peerScope({ employees: ['emp_qa', 'emp_hidden', 'emp_gone'], duties: [] }, [employee(), employee({ id: 'emp_hidden', exposure: 'None' }), employee({ id: 'emp_gone', status: 'Retired' }), employee({ id: 'emp_other' })]);
    expect(scope.reachable.map((row) => row.id)).toEqual(['emp_qa']);
    expect(scope.hidden.map((row) => row.id)).toEqual(['emp_hidden']);
  });

  it('needs a name and whole limits', () => {
    expect(peerFormError(peerForm(null))).toBe('Enter a name for the peer.');
    expect(peerFormError({ ...peerForm(null), name: 'P', tasksPerHour: '0' })).toContain('whole number');
    expect(peerFormError({ ...peerForm(null), name: 'P' })).toBeNull();
  });
});

describe('outside Agent Cards', () => {
  const before = { name: 'Reviewer', version: '1', supportedInterfaces: [{ url: 'https://a/1' }], skills: [{ id: 'a', name: 'Review', description: 'Reads.' }, { id: 'b', name: 'Old' }], signatures: [{}] };

  it('finds every difference, the address first', () => {
    const after = { ...before, version: '2', supportedInterfaces: [{ url: 'https://b/1' }], skills: [{ id: 'a', name: 'Review', description: 'Writes.' }, { id: 'c', name: 'New' }], signatures: [] };
    expect(cardDifferences(before, after).map((change) => [change.label, change.subject, change.before, change.after])).toEqual([
      ['Address work is sent to', undefined, 'https://a/1', 'https://b/1'], ['Version', undefined, '1', '2'], ['Signatures', undefined, '1', '0'],
      ['Skill changed', 'Review', 'Review: Reads.', 'Review: Writes.'], ['Skill removed', 'Old', 'Old', null], ['New skill', 'New', null, 'New'],
    ]);
    expect(cardDifferences(before, before)).toEqual([]);
  });

  it('survives a card that is not JSON and tells the signature states apart', () => {
    expect(outsideCard('{')).toBeNull();
    expect(outsideCard('3')).toBeNull();
    expect(signatureState({ cardSigned: false, cardVerified: false })).toBe('unsigned');
    expect(signatureState({ cardSigned: true, cardVerified: false })).toBe('unverified');
    expect(signatureState({ cardSigned: true, cardVerified: true })).toBe('verified');
  });

  it('offers a remote employee no duty that runs inside Armada', () => {
    expect(REMOTE_DUTIES).toContain('Judge');
    for (const duty of ['Build', 'Test', 'Manage', 'Converse']) expect(REMOTE_DUTIES).not.toContain(duty);
  });
});

describe('task history', () => {
  const event = (over: Partial<AgentTaskEvent>) => ({ id: 'ate_1', taskId: 'tsk_1', state: 'Working', kind: 'State', text: null, payload: null, ...over }) as AgentTaskEvent;

  it('shows the whole text of a message, and who said it', () => {
    const said = event({ kind: 'Message', text: 'Caller: Is it...', payload: JSON.stringify({ role: 'ROLE_USER', parts: [{ text: 'Is it safe?' }, { text: 'Really?' }] }) });
    expect(eventText(said)).toBe('Is it safe?\nReally?');
    expect(eventIsCaller(said)).toBe(true);
    expect(eventText(event({ text: 'Filed.', payload: 'broken' }))).toBe('Filed.');
    expect(eventIsCaller(event({ payload: 'null' }))).toBe(false);
  });

  it('takes the results from the artifacts, or from the result text', () => {
    const task = { id: 'tsk_1', resultText: 'Yes.' } as AgentTask;
    const artifact = event({ id: 'ate_2', kind: 'Artifact', payload: JSON.stringify({ name: 'Report', parts: [{ text: 'All good.' }] }) });
    expect(taskArtifacts(task, [event({}), artifact])).toEqual([{ id: 'ate_2', name: 'Report', text: 'All good.', outside: false }]);
    expect(taskArtifacts(task, [event({})]).map((row) => row.text)).toEqual(['Yes.']);
    const outside = { id: 'tsk_2', resultText: '[UNTRUSTED 0123456789ab | reviewer]\nShip it.\n[/UNTRUSTED 0123456789ab]' } as AgentTask;
    expect(taskArtifacts(outside, [])).toEqual([{ id: 'tsk_2', name: null, text: 'Ship it.', outside: true }]);
  });
});

describe('secrets and networks', () => {
  it('accepts the names the server accepts', () => {
    expect(secretNameError('ci-registry_2.x')).toBeNull();
    for (const bad of ['', 'two words', 'a/b', 'x'.repeat(129)]) expect(secretNameError(bad)).not.toBeNull();
  });

  it('accepts addresses and ranges, not names', () => {
    for (const good of ['10.20.0.5', '10.20.0.0/16', 'fd00::/8', '::1']) expect(networkError(good)).toBeNull();
    for (const bad of ['build.local', '10.20.0.300', '10.20.0.0/33', '10.0.0.0/8/8', 'fd00::/129', '10.20.0']) expect(networkError(bad)).not.toBeNull();
  });
});
