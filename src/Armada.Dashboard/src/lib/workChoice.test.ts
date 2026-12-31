import { describe, expect, it } from 'vitest';
import type { Employee } from 'armada-ai-client/types/models';
import { buildDispatchArguments } from './askQuickActions';
import { buildActionUpsertPayload, formFromAction } from './fleetActionForm';
import { readWorkChoice, WORK_DUTIES, workChoiceGroups, workChoiceText, workChoiceValue, type WorkChoice } from './workChoice';

const t = (text: string) => text;
const employee = (id: string, name: string, ...duties: string[]) => ({ id, name, duties }) as unknown as Employee;
const none: WorkChoice = { pipeline: '', employee: '', duty: null };
const PEOPLE = [employee('emp_w', 'Technical Writer', 'Record', 'Document'), employee('emp_d', 'DevOps Engineer', 'Operate'), employee('emp_m', 'Engineering Manager', 'Manage')];

describe('who does the work', () => {
  it('writes and reads each choice as one value', () => {
    for (const choice of [none, { ...none, pipeline: 'Build: and review' }, { ...none, employee: 'emp_d' }, { ...none, employee: 'emp_w', duty: 'Document' as const }, { ...none, duty: 'Operate' as const }]) {
      expect(readWorkChoice(workChoiceValue(choice))).toEqual(choice);
    }
    expect(readWorkChoice('nonsense')).toEqual(none);
    expect(readWorkChoice('duty:Nonsense')).toEqual(none);
  });

  it('offers employees that take missions, the duties somebody holds, and the pipelines', () => {
    const [employees, duties, pipelines] = workChoiceGroups(t, PEOPLE, [{ value: 'ppl_1', label: 'Reviewed' }], none);
    expect(employees.options.map((option) => option.label)).toEqual(['DevOps Engineer', 'Technical Writer', 'Technical Writer: Record', 'Technical Writer: Document']);
    expect(duties.options.map((option) => option.label)).toEqual(['Record', 'Operate', 'Document']);
    expect(pipelines.options).toEqual([{ value: 'pipeline:ppl_1', label: 'Reviewed' }]);
    expect(WORK_DUTIES).not.toContain('Manage');
    expect(WORK_DUTIES).not.toContain('Converse');
  });

  it('keeps a choice that is no longer offered', () => {
    const groups = workChoiceGroups(t, PEOPLE, [], { ...none, employee: 'emp_gone' });
    expect(groups[0].options.slice(-1)[0]).toEqual({ value: 'employee:emp_gone', label: 'emp_gone' });
    expect(workChoiceGroups(t, [], [], { ...none, duty: 'Release' })[0].options).toEqual([{ value: 'duty:Release', label: 'Whoever holds the duty: Release' }]);
  });

  it('says a choice in words', () => {
    expect(workChoiceText(t, none)).toBe('');
    expect(workChoiceText(t, { ...none, employee: 'emp_w', duty: 'Document' }, () => 'Technical Writer')).toBe('Technical Writer: Document');
    expect(workChoiceText(t, { ...none, pipeline: 'Reviewed' })).toBe('Reviewed');
  });

  it('the chat form names the worker on every mission, and never beside a pipeline', () => {
    const draft = { vesselId: 'vsl_1', title: '', missions: [{ title: 'Build the image', description: '' }, { title: 'Push it', description: '' }], pipelineId: '', employee: 'emp_d', duty: 'Operate' as const };
    expect((buildDispatchArguments(draft).missions as object[]).map((mission) => ({ ...mission }))).toEqual([
      { title: 'Build the image', description: 'Build the image', employee: 'emp_d', duty: 'Operate' },
      { title: 'Push it', description: 'Push it', employee: 'emp_d', duty: 'Operate' },
    ]);
    const piped = buildDispatchArguments({ ...draft, pipelineId: 'ppl_1' });
    expect(piped.pipelineId).toBe('ppl_1');
    expect((piped.missions as object[])[0]).toEqual({ title: 'Build the image', description: 'Build the image' });
  });

  it('a fleet action keeps its duty when it names no employee', () => {
    const action = { id: 'fla_1', name: 'Sync docs', kind: 'Mission', promptTemplate: 'Update the docs.', duty: 'Document', employeeName: null, missionMode: 'Implementation' };
    const form = formFromAction(action as never, 'edit', 900, '');
    expect(form.duty).toBe('Document');
    expect(buildActionUpsertPayload(form, 'edit')).toMatchObject({ Employee: '', Duty: 'Document' });
  });
});
