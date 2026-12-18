import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { Employee } from 'armada-ai-client/types/models';
import type { I18nCatalog } from '../i18n/runtime';
import { DUTIES, DUTY_DESCRIPTIONS, DUTY_EXPLANATION, DUTY_LABELS, DUTY_NAME_PREFIX, dutyName, employeeAllowed, makeDefaultDuty, toggleDuty } from './duties';
import { employeeForm, employeeFormError, employeeUpdateBody, ownTeamIds } from './employees';

describe('duties', () => {
  it('has a name and a description for every duty, in every shipped locale', () => {
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    const keys = [DUTY_EXPLANATION, ...DUTIES.flatMap((duty) => [`${DUTY_NAME_PREFIX}${DUTY_LABELS[duty]}`, DUTY_DESCRIPTIONS[duty]])];
    for (const [locale, pack] of Object.entries(catalog.locales ?? {})) {
      for (const key of keys) expect(pack.phrases?.[key], `${locale}: ${key}`).toBeTruthy();
    }
  });

  it('names a duty with its own catalog key, and in English without one', () => {
    expect(dutyName('Plan', (key) => (key === 'Duty name: Plan' ? 'Planen' : 'Tarif'))).toBe('Planen');
    expect(dutyName('ReviewUsability', (key) => key)).toBe('Review usability');
    expect(dutyName('SomethingNew', (key) => key)).toBe('SomethingNew');
  });

  it('keeps the default duty first', () => {
    expect(toggleDuty(['Build'], 'Test')).toEqual(['Build', 'Test']);
    expect(toggleDuty(['Build', 'Test'], 'Build')).toEqual(['Test']);
    expect(makeDefaultDuty(['Build', 'Test'], 'Test')).toEqual(['Test', 'Build']);
  });

  it('lets a captain with no allowed duties do anything, and a limited one only what it may', () => {
    expect(employeeAllowed('Judge', [])).toBe(true);
    expect(employeeAllowed('Judge', ['Build'])).toBe(false);
    expect(employeeAllowed('TestEngineer', ['Test'])).toBe(true);
    expect(employeeAllowed('Ann', ['Build'], [{ name: 'Ann', duties: ['Build', 'Test'] }])).toBe(true);
  });
});

describe('employee form', () => {
  const stored = { id: 'emp_1', name: 'Ann', parentEmployeeId: 'emp_0', scope: 'TenantWide', shared: false, duties: ['Build'], promptTemplateName: 'employee.worker' } as unknown as Employee;

  it('names what is missing', () => {
    expect(employeeFormError(employeeForm(null, 'TenantWide'))).toBe('Enter a name for the employee.');
    expect(employeeFormError({ ...employeeForm(stored, 'TenantWide'), duties: [] })).toBe('Choose at least one duty.');
    expect(employeeFormError({ ...employeeForm(stored, 'TenantWide'), shared: true, scope: 'Personal' as never })).toBe('A shared employee must be tenant-wide.');
    expect(employeeFormError(employeeForm(stored, 'TenantWide'))).toBeNull();
  });

  it('sends a new place in the tree as a manager, or null for the top', () => {
    const form = employeeForm(stored, 'TenantWide');
    expect(employeeUpdateBody(form, stored)).not.toHaveProperty('parentEmployeeId');
    expect(employeeUpdateBody({ ...form, managerId: '' }, stored)).toMatchObject({ parentEmployeeId: null });
  });

  it('counts everyone below as the own team', () => {
    expect([...ownTeamIds('a', [{ id: 'c', parentEmployeeId: 'b' }, { id: 'b', parentEmployeeId: 'a' }, { id: 'd', parentEmployeeId: null }])]).toEqual(['a', 'b', 'c']);
  });
});
