import { describe, expect, it } from 'vitest';
import { ApiError } from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import { executiveBody, executiveErrorText, executiveForm, formProblem, permissionsOf, startingPointOf, type ExecutiveForm } from './executives';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const form = (over: Partial<ExecutiveForm>): ExecutiveForm => ({ ...executiveForm(), name: 'Nora', vesselIds: ['vsl_1'], ...over });

describe('executive form', () => {
  it('starts with nothing permitted', () => {
    expect(executiveForm().permissions).toEqual([]);
    expect(executiveBody(form({}))).toMatchObject({ startingPoint: 'AskFirst', authority: [], reach: [], captainPriorities: [], shipBy: null, headcountLimit: null });
  });

  it('knows its starting points again, both ways of shipping included', () => {
    for (const point of ['AskFirst', 'Dispatch', 'RunATeam', 'Ship'] as const) expect(startingPointOf(permissionsOf(point).reverse())).toBe(point);
    expect(startingPointOf(permissionsOf('Ship', 'Land'))).toBe('Ship');
    expect(startingPointOf(['Dispatch'])).toBeNull();
  });

  it('sends a starting point with its choices, and a mix of its own as authority', () => {
    expect(executiveBody(form({ permissions: permissionsOf('Ship', 'Land'), headcount: '3', fleetIds: ['flt_1'] }))).toMatchObject({
      startingPoint: 'Ship', shipBy: 'Land', headcountLimit: 3, authority: [], reach: [{ kind: 'Fleet', value: 'flt_1' }, { kind: 'Vessel', value: 'vsl_1' }],
    });
    expect(executiveBody(form({ permissions: ['Hire', 'ReadAcross'], headcount: '2', anyCaptain: false, captainIds: ['cpt_1'] }))).toMatchObject({
      startingPoint: 'AskFirst', headcountLimit: null, reach: [], captainPriorities: [{ captainId: 'cpt_1' }],
      authority: [{ kind: 'Hire', headcountLimit: 2 }, { kind: 'ReadAcross', scopes: [{ kind: 'Subtree', value: '*' }] }],
    });
  });

  it('says what is missing', () => {
    expect(formProblem(form({ name: ' ' }))?.field).toBe('name');
    expect(formProblem(form({ permissions: ['Dispatch'], vesselIds: [] }))?.field).toBe('place');
    expect(formProblem(form({ permissions: ['Dispatch'], vesselIds: [], anyPlace: true }))).toBeNull();
    expect(formProblem(form({ anyCaptain: false }))?.field).toBe('captains');
    for (const headcount of ['0', '', '1.5', '-1']) expect(formProblem(form({ permissions: ['Hire'], headcount }))?.field).toBe('headcount');
  });

  it('words the limit of the plan plainly', () => {
    const refusal = (kind: string) => new ApiError('This account\'s plan allows at most 2.', 409, { code: 'TenantLimitExceeded', kind, limit: 2 });
    expect(executiveErrorText(refusal('Executives'), t)).toBe('Your plan has room for 2 executives besides the built-in one, and they are all in use. Retire one, or change your plan.');
    expect(executiveErrorText(refusal('Employees'), t)).toContain('2 employees');
    expect(executiveErrorText(new ApiError('Name is taken.', 409, null), t)).toContain('Name is taken.');
  });
});
