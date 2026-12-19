import * as assert from 'assert';
import { afterEach, beforeEach, describe, it } from 'node:test';
import * as vscode from 'vscode';
import type { Artifact, MissionAssignmentExplanation, PlanFitReport, SliceFit } from 'armada-ai-client/types/models';
import { ArtifactFileSystem, artifactIdOf, artifactPage, artifactUri, registerArtifacts } from '../../src/surfaces/artifacts/artifactFiles';
import { renderDetailContent } from '../../src/surfaces/ops/detailHtml';
import { missionPage } from '../../src/surfaces/ops/detailPages';
import { OpsStore } from '../../src/surfaces/ops/opsStore';
import { answerSections, artifactSections, assignmentSections, findingSections, planSections } from '../../src/surfaces/ops/workSections';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const artifact = (over: Partial<Artifact> = {}): Artifact => ({
  id: 'art_1', tenantId: 'ten_1', userId: null, employeeId: 'emp_1', name: 'answer.md', mediaType: 'text/markdown', sizeBytes: 2048, sha256: 'x', origin: 'Mission', runId: null, missionId: 'msn_1',
  retentionDays: null, expiresUtc: null, writtenByAgent: true, createdUtc: '2026-12-01T10:00:00Z', ...over,
});

const slice = (number: number, over: Partial<SliceFit> = {}): SliceFit => ({
  slice: number, title: `Part ${number}`, duty: 'Build', employeeId: 'emp_1', employeeName: 'Ada', chosenBy: 'Planner', captainTarget: null, tier: 'Standard', estimate: { files: 2, steps: 8, contextTokens: 12000 }, verifier: 'Grace',
  limit: { maxFiles: 5, maxSteps: 20, maxContextTokens: 60000, sources: [] }, result: 'Fits', reasons: [], candidateCaptainIds: [], ...over,
} as unknown as SliceFit);

const report = (slices: SliceFit[], over: Partial<PlanFitReport> = {}): PlanFitReport => ({ planId: 'msn_1', contractVersion: 1, fits: slices.every((s) => s.result === 'Fits'), result: 'Fits', slices, findings: [], contractErrors: [], summary: '', ...over });

const answer = (over: Partial<MissionAssignmentExplanation> = {}): MissionAssignmentExplanation => ({
  missionId: 'msn_1', status: 'InProgress', employeeId: 'emp_1', employeeName: 'Ada', duty: 'Build', employeeReason: 'The plan gave this slice to Ada.', captainId: 'cpt_1', captainName: 'Swift', runtime: 'ClaudeCode', model: 'opus',
  loginId: null, tier: 'Premium', chooser: 'Planner', reasonCode: 'Selected', summary: '', target: null, targetSource: null, fitResult: 'Fits', sizeBand: 'Small', tierUpCount: 0, tieredUpFromModel: null, decisionId: null, decidedUtc: null,
  passedOver: [], trackRecord: [{ verified: 3, firstPass: 2 }, { verified: 1, firstPass: 1 }] as never, ...over,
});

const none = (): undefined => undefined;

describe('a plan and an assignment on the mission page', () => {
  it('says for every slice who does it, its size, its fit and why', () => {
    const html = renderDetailContent({ title: 'x', actions: [], sections: planSections(report([slice(1), slice(2, { result: 'TooLarge', estimate: { files: 9, steps: 8, contextTokens: 12000 } as never })]), none, none) } as never);
    for (const text of ['1 of 2 slices does not fit', 'Ada (Build)', '2 files, 8 steps, 12,000 tokens of context', 'Checked by Grace', 'Too large', 'the limit is 5 files, 20 steps, 60,000 tokens of context', 'Split it', 'This plan is not dispatched as it stands']) assert.ok(html.includes(text), text);
    assert.deepStrictEqual(planSections(undefined, none, none), [], 'no plan yet, no section');
    assert.match(renderDetailContent({ title: 'x', actions: [], sections: planSections(new Error('Broken.'), none, none) } as never), /could not be read\. Broken\./, 'a plan is not approved without a word that its slices are missing');
  });

  it('shows a problem no fit mark shows in the words of the Admiral', () => {
    const sections = planSections(report([slice(1)], { fits: false, findings: [{ slice: 1, field: 'employee', code: 'EmployeeUnknown', message: 'No employee is called Bob.' }] as never }), none, none);
    assert.ok(sections[0].kind === 'text' && sections[0].text === 'Slice 1: No employee is called Bob.');
    assert.ok(sections[1].kind === 'list' && sections[1].title === 'Who does what: The plan has a problem');
  });

  it('names the employee, the captain and who chose each, and falls back to the selection', () => {
    const [section] = assignmentSections(answer(), undefined);
    assert.ok(section.kind === 'fields');
    const rows = new Map(section.rows.map((row) => [row.label, row.value]));
    assert.strictEqual(rows.get('Employee'), 'Ada (Build)');
    assert.strictEqual(rows.get('Why this employee'), 'The plan gave this slice to Ada.');
    assert.strictEqual(rows.get('Captain'), 'Swift (opus, Premium)');
    assert.strictEqual(rows.get('Why this captain'), 'The plan named it for this slice.');
    assert.strictEqual(rows.get('Record'), '3 of 4 jobs on this captain passed the first time');
    const waiting = assignmentSections(answer({ captainId: null, captainName: null, chooser: 'Default' }), undefined)[0];
    assert.ok(waiting.kind === 'fields' && waiting.rows.some((row) => row.value === 'No captain is assigned yet') && !waiting.rows.some((row) => row.label === 'Why this captain'));
    const selection = { kind: 'fields' as const, title: 'Captain selection', rows: [] };
    assert.deepStrictEqual(assignmentSections(undefined, selection), [selection]);
  });

  it('shows the answer of work without a repository, without the lines written for Armada', () => {
    const html = renderDetailContent({ title: 'x', actions: [], sections: answerSections('It is **42**. <script>\n[ARMADA:RESULT] COMPLETE') } as never);
    assert.ok(html.includes('<strong>42</strong>') && html.includes('Answer') && !html.includes('<script>') && !html.includes('ARMADA'));
    assert.deepStrictEqual(answerSections(null), []);
  });

  it('names what reviewers found, with what became of it, and opens it', () => {
    const finding = { id: 'fnd_1', state: 'Closed', severity: 'Blocking', scenario: 'The call can hang.', file: 'http.cs', line: 12, authorEmployeeName: 'Judge', disposition: 'Fixed', disputeUpheld: null };
    const html = renderDetailContent({ title: 'x', actions: [], sections: findingSections({ objects: [finding], totalRecords: 1 } as never) } as never);
    for (const part of ['Findings (1)', 'The call can hang.', 'Judge', 'http.cs', 'Fixed', 'armada.findings.open" data-args="[&quot;fnd_1&quot;]"']) assert.ok(html.includes(part), part);
    assert.deepStrictEqual(findingSections({ objects: [], totalRecords: 0 } as never), []);
    assert.deepStrictEqual(findingSections(undefined), []);
    assert.match(renderDetailContent({ title: 'x', actions: [], sections: findingSections(new Error('no answer')) } as never), /could not be read\. no answer/);
  });

  it('leaves the repository out of work that has none, and lists its artifacts', () => {
    const store = new OpsStore({ isConnected: () => false });
    const mission = { id: 'msn_1', title: 'A question', status: 'Complete', vesselId: null, workspaceKind: 'Scratch', createdUtc: '2026-12-01T10:00:00Z' } as never;
    const built = missionPage(mission, store, undefined, new Date(), undefined, artifactSections({ objects: [artifact()], totalRecords: 1 } as never, true));
    const html = renderDetailContent(built);
    assert.ok(!built.actions.some((a) => a.command === 'armada.mission.viewDiff'), 'no changes to view');
    assert.ok(html.includes('Files, no repository') && !html.includes('>Vessel<') && !html.includes('>Branch<'));
    assert.ok(html.includes('armada.artifact.open" data-args="[&quot;art_1&quot;]"') && html.includes('answer.md'));
    assert.match(renderDetailContent({ title: 'x', actions: [], sections: artifactSections({ objects: [], totalRecords: 0 } as never, true) } as never), /No artifacts yet/, 'an answer that is not there yet is said');
    assert.deepStrictEqual(artifactSections({ objects: [], totalRecords: 0 } as never, false), []);
  });
});

describe('artifacts in editor tabs', () => {
  let pages: string[] = [];
  beforeEach(() => { fake.reset(); pages = []; });
  afterEach(() => useMock(new MockFetch()));

  const open = async (item: Artifact): Promise<void> => {
    useMock(new MockFetch().on('GET', `/api/v1/artifacts/${item.id}`, { json: item }).on('GET', `/api/v1/artifacts/${item.id}/content`, { text: 'body' }));
    registerArtifacts(async () => true, async (id) => { pages.push(id); });
    await fake.registered.get('armada.artifact.open')!(item.id);
  };

  it('names the file so that VS Code picks the right editor, whatever an agent called it', () => {
    assert.strictEqual(artifactUri(artifact()).path, '/art_1/answer.md');
    assert.strictEqual(artifactUri(artifact({ name: 'The answer' })).path, '/art_1/The answer.md');
    assert.strictEqual(artifactUri(artifact({ name: 'shot', mediaType: 'image/png' })).path, '/art_1/shot.png');
    assert.strictEqual(artifactUri(artifact({ name: '../../etc/passwd', mediaType: 'application/octet-stream' })).path, '/art_1/.. .. etc passwd');
    assert.strictEqual(artifactUri(artifact({ name: '..', mediaType: 'application/octet-stream' })).path, '/art_1/art_1');
    assert.strictEqual(artifactIdOf({ path: '/art_1/answer.md' }), 'art_1');
    assert.strictEqual(artifactIdOf({ path: '/art_1' }), undefined);
  });

  it('shows Markdown as a page that loads nothing from the web, its source and the rest in an editor', async () => {
    await open(artifact());
    assert.deepStrictEqual(pages, ['art_1']);
    const built = artifactPage(artifact(), '# Hi\n\n![x](https://example.com/seen.png) <img src=x>');
    const html = renderDetailContent(built);
    assert.ok(html.includes('An agent wrote this') && !/<img/i.test(html));
    await fake.registered.get('armada.artifact.open')!(...built.actions[0].args!);
    await open(artifact({ name: 'data.json', mediaType: 'application/json' }));
    assert.deepStrictEqual(fake.executed.map((e) => [e.command, (e.args[0] as vscode.Uri).path]), [['vscode.open', '/art_1/answer.md'], ['vscode.open', '/art_1/data.json']]);
  });

  it('offers to save what the editor cannot show, and writes nothing unasked', async () => {
    const zip = artifact({ name: 'logs.zip', mediaType: 'application/zip' });
    await open(zip);
    assert.strictEqual(fake.writtenFiles.size, 0);
    fake.info.push('Save As...');
    fake.saveDialog.push(vscode.Uri.file('/tmp/logs.zip'));
    await open(zip);
    assert.strictEqual(fake.writtenFiles.get('/tmp/logs.zip'), 'body');
    assert.strictEqual(fake.executed.length, 0);
  });

  it('asks which one when it is given none, and says when there is none', async () => {
    useMock(new MockFetch().on('POST', '/api/v1/artifacts/enumerate', { json: page([artifact()]) }));
    registerArtifacts(async () => true, async (id) => { pages.push(id); });
    fake.quickPick.push((items: unknown[]) => items[0]);
    await fake.registered.get('armada.artifact.open')!();
    assert.deepStrictEqual(pages, ['art_1']);
    useMock(new MockFetch().on('POST', '/api/v1/artifacts/enumerate', { json: page([]) }));
    await fake.registered.get('armada.artifact.open')!();
    assert.match(fake.messages.at(-1)!.text, /No artifacts yet/);
    const row = { kind: 'mission', mission: { id: 'msn_1' } };
    await fake.registered.get('armada.artifact.open')!(row);
    assert.match(fake.messages.at(-1)!.text, /This mission has no artifacts/);
    const one = new MockFetch().on('POST', '/api/v1/artifacts/enumerate', { json: page([artifact()]) });
    useMock(one);
    await fake.registered.get('armada.artifact.open')!(row);
    assert.match(JSON.stringify(one.requests[0].body), /"msn_1"/, 'only the files of that mission');
    assert.strictEqual(pages.length, 2, 'a single artifact opens without a question');
  });

  it('is a read-only file that says when it is gone or not allowed', async () => {
    const files = new ArtifactFileSystem();
    const uri = artifactUri(artifact());
    useMock(new MockFetch().on('GET', '/api/v1/artifacts/art_1', { json: artifact() }).on('GET', '/api/v1/artifacts/art_1/content', { text: '# Hi' }));
    assert.deepStrictEqual(await files.stat(uri), { type: vscode.FileType.File, ctime: Date.parse('2026-12-01T10:00:00Z'), mtime: Date.parse('2026-12-01T10:00:00Z'), size: 2048, permissions: vscode.FilePermission.Readonly });
    assert.strictEqual(Buffer.from(await files.readFile(uri)).toString('utf8'), '# Hi');
    assert.throws(() => files.writeFile(uri), { code: 'NoPermissions' });
    useMock(new MockFetch());
    await assert.rejects(files.stat(uri), { code: 'FileNotFound' });
    useMock(new MockFetch().otherwise(() => ({ status: 403, json: { Error: 'Forbidden', Message: 'No.' } })));
    await assert.rejects(files.readFile(uri), { code: 'NoPermissions' });
  });
});
