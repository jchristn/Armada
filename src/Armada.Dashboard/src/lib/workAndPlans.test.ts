import type { Employee, EmployeeEnvelope, EnvelopeMeasurement, Pipeline, SliceFit, ToolServer } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { attachmentHref } from './artifacts';
import { envelopeDraft, envelopeDraftError, envelopeRequest, envelopeRows, envelopeScope, hasMeasuredLimit, measuredBasis } from './envelopes';
import { composerStage, composerStagesFrom, composeRequest, moveStage, stageIndexOf } from './pipelineComposer';
import { planCanChange, refusedPlanReport, sliceCandidates } from './planReview';
import { grantNotes, toolServerDraft, toolServerDraftError, toolServerNameError, toolServerRequest } from './toolServers';
import { answerText, buildFreeDispatch, usesRepository } from './workspaceKinds';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);

describe('envelopes', () => {
  const set = (over: Partial<EmployeeEnvelope>) => ({ duty: null, tier: null, captainTarget: null, maxFiles: 4, capabilities: [], ...over }) as EmployeeEnvelope;
  const measured = (over: Partial<EnvelopeMeasurement>) => ({ duty: null, tier: null, maxFiles: null, maxSteps: null, maxContextTokens: null, sampleCount: 0, firstPassCount: 0, ...over }) as EnvelopeMeasurement;

  it('joins what is set with what is measured by duty and tier, and keeps what has no partner', () => {
    const rows = envelopeRows({ configured: [set({ duty: 'Build', tier: 'Economy' }), set({ duty: 'Build', captainTarget: { kind: 'Captain', captainId: 'cpt_1' } as EmployeeEnvelope['captainTarget'] })], measured: [measured({ duty: 'Build', tier: 'Economy', sampleCount: 9 }), measured({ duty: 'Test' })] });
    expect(rows.map((row) => [row.duty, !!row.configured, row.measured?.sampleCount ?? null])).toEqual([['Build', true, 9], ['Build', true, null], ['Test', false, 0]]);
  });

  it('names the kind of work', () => {
    expect(envelopeScope({}, t)).toBe('All its work');
    expect(envelopeScope({ duty: 'Build', tier: 'Economy' }, t)).toBe('Build, Economy tier');
  });

  it('says what a measured limit rests on', () => {
    expect(hasMeasuredLimit(measured({}))).toBe(false);
    expect(hasMeasuredLimit(measured({ maxSteps: 3 }))).toBe(true);
    expect(measuredBasis(measured({}), t)).toBe('No finished work to measure yet.');
    expect(measuredBasis(measured({ sampleCount: 12, firstPassCount: 10 }), t)).toBe('From 12 finished pieces of work, 10 right the first time.');
  });

  it('checks a draft and sends empty fields as no limit', () => {
    expect(envelopeDraftError(envelopeDraft())).toBe('Set at least one limit.');
    expect(envelopeDraftError({ ...envelopeDraft(), files: '1.5' })).toBe('Type whole numbers above zero.');
    expect(envelopeDraftError({ ...envelopeDraft(), steps: '1001' })).toBe('Files and steps can be at most 1,000.');
    const draft = { ...envelopeDraft(set({ duty: 'Build' })), steps: ' 8 ' };
    expect(envelopeDraftError(draft)).toBeNull();
    expect(envelopeRequest(draft)).toMatchObject({ duty: 'Build', tier: null, maxFiles: 4, maxSteps: 8, maxContextTokens: null, reason: null });
  });
});

describe('tool servers', () => {
  const server = (over: Partial<ToolServer>) => ({ environment: [], headers: [], hosts: ['admiral'], health: 'Healthy', effectClass: 'ReadOnly', ...over }) as ToolServer;

  it('says in which runs a server is refused before it is given', () => {
    expect(grantNotes(server({}))).toEqual([]);
    const writes = grantNotes(server({ effectClass: 'Writes' }));
    expect(writes[0]).toMatch(/^Shadow runs start without it/);
    expect(writes[1]).toMatch(/can change things/);
    expect(grantNotes(server({ effectClass: 'Outward' }))[1]).toMatch(/reach people or systems outside/);
    expect(grantNotes(server({ environment: [{ name: 'KEY', secret: 'vault' }] }))[0]).toMatch(/needs a secret/);
    expect(grantNotes(server({ hosts: ['hbr_1'] }))[0]).toMatch(/not allowed on the Admiral/);
    expect(grantNotes(server({ health: 'Unhealthy' }))).toEqual(['The last test failed, so it may not start.']);
  });

  it('checks the name', () => {
    expect(toolServerNameError('search-index')).toBeNull();
    expect(toolServerNameError('my armada')).not.toBeNull();
    expect(toolServerNameError('Armada_two')).toMatch(/may not contain/);
  });

  it('asks what its tools do, and drops the fields of the other transport', () => {
    const draft = { ...toolServerDraft(), name: 'index', command: 'run-index', argumentsText: '--path\nmy notes\n', url: 'https://stale.example' };
    expect(toolServerDraftError(draft)).toBe('Say what its tools do.');
    const request = toolServerRequest({ ...draft, effectClass: 'ReadOnly' });
    expect(request).toMatchObject({ command: 'run-index', arguments: ['--path', 'my notes'], effectClass: 'ReadOnly' });
    expect(request).not.toHaveProperty('url');
    expect(toolServerRequest({ ...draft, transport: 'Http' })).not.toHaveProperty('command');
  });
});

describe('work without a repository', () => {
  const draft = { kind: 'Scratch' as const, prompt: ' Sum the table \nand explain', title: '', priority: 100, employee: 'Ada', duty: null, template: '', seedArtifactIds: ['art_1'], persistent: true, captainTarget: null };

  it('sends no repository field', () => {
    const request = buildFreeDispatch(draft);
    expect(request).toEqual({ title: 'Sum the table', description: 'Sum the table \nand explain', priority: 100, workspaceKind: 'Scratch', employee: 'Ada', workspace: { seedArtifactIds: ['art_1'], persistent: true } });
    expect(buildFreeDispatch({ ...draft, kind: 'None' })).not.toHaveProperty('workspace');
    expect(buildFreeDispatch({ ...draft, employee: '' }).workspace).not.toHaveProperty('persistent');
  });

  it('reads an older record as work in a repository', () => {
    expect([usesRepository({}), usesRepository({ workspaceKind: 'Dock' }), usesRepository({ workspaceKind: 'None' })]).toEqual([true, true, false]);
  });

  it('shows the answer without the lines meant for Armada', () => {
    expect(answerText('The total is 12.\n[ARMADA:RESULT] COMPLETE\n\n[ARMADA:SUBMISSION]{"a":1}')).toBe('The total is 12.');
    expect(answerText(null)).toBe('');
  });

  it('links an artifact to what it is attached to', () => {
    expect(attachmentHref({ kind: 'Mission', targetId: 'msn_1' })).toBe('/missions/msn_1');
    expect(attachmentHref({ kind: 'Turn', targetId: 'trn_1' })).toBeNull();
  });
});

describe('plan review', () => {
  const employee = (id: string, name: string, duties: string[], status = 'Active') => ({ id, name, duties, status }) as Employee;

  it('offers the employees that hold the duty, the present one first', () => {
    const people = [employee('a', 'Ada', ['Build']), employee('b', 'Bo', ['Build']), employee('c', 'Cy', ['Judge']), employee('d', 'Di', ['Build'], 'Retired')];
    expect(sliceCandidates({ duty: 'Build', employeeId: 'b' } as SliceFit, people).map((entry) => entry.id)).toEqual(['b', 'a']);
  });

  it('can change only while the plan waits', () => {
    expect([planCanChange('Review'), planCanChange('WorkProduced'), planCanChange('Complete'), planCanChange(null)]).toEqual([true, true, false, false]);
  });

  it('finds the report in a refusal', () => {
    const report = { slices: [] };
    expect(refusedPlanReport({ data: { data: { report } } })).toBe(report);
    expect(refusedPlanReport(new Error('no'))).toBeNull();
  });
});

describe('pipeline composer', () => {
  const ada = { id: 'emp_1', name: 'Ada' };

  it('finds the step the server means when empty steps stand between', () => {
    const stages = [composerStage(ada), composerStage(), composerStage(ada)];
    expect([stageIndexOf(stages, 1), stageIndexOf(stages, 2), stageIndexOf(stages, 3), stageIndexOf(stages, null)]).toEqual([0, 2, null, null]);
    expect(composeRequest(stages, ' ', 'Wait')).toMatchObject({ description: null, judgeStrength: 'Wait' });
    expect(composeRequest(stages, '', 'Wait').stages).toHaveLength(2);
  });

  it('moves a step and stops at the ends', () => {
    const stages = [composerStage(ada), composerStage()];
    expect(moveStage(stages, 0, 1).map((stage) => stage.key)).toEqual([stages[1].key, stages[0].key]);
    expect(moveStage(stages, 0, -1)).toEqual(stages);
  });

  it('starts from a pipeline in its own order', () => {
    const pipeline = { stages: [{ order: 2, employeeName: 'Bo' }, { order: 1, employeeName: 'Ada' }] } as unknown as Pipeline;
    expect(composerStagesFrom(pipeline).map((stage) => stage.employeeName)).toEqual(['Ada', 'Bo']);
  });
});
