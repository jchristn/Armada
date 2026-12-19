import { describe, expect, it } from 'vitest';
import type { Freeze } from 'armada-ai-client/types/models';
import { canRelease, freezeByEmployee } from './freezes';

const freeze = (id: string, scope: Freeze['scope'], scopeId: string | null, state: Freeze['state'] = 'Active') => ({ id, scope, scopeId, state }) as Freeze;
const team = [{ id: 'a', parentEmployeeId: null }, { id: 'b', parentEmployeeId: 'a' }, { id: 'c', parentEmployeeId: 'b' }, { id: 'd', parentEmployeeId: null }];
const held = (...freezes: Freeze[]) => Object.fromEntries([...freezeByEmployee(freezes, team)].map(([id, by]) => [id, by.id]));

describe('freezeByEmployee', () => {
  it('holds one employee, a team with everyone below it, or everybody', () => {
    expect(held(freeze('f1', 'Employee', 'b'))).toEqual({ b: 'f1' });
    expect(held(freeze('f2', 'Subtree', 'b'))).toEqual({ b: 'f2', c: 'f2' });
    expect(held(freeze('f3', 'Tenant', null))).toEqual({ a: 'f3', b: 'f3', c: 'f3', d: 'f3' });
  });

  it('ignores a released freeze and one on a single piece of work', () => {
    expect(held(freeze('f1', 'Employee', 'b', 'Released'), freeze('f2', 'Lineage', 'lng_1'))).toEqual({});
  });
});

describe('canRelease', () => {
  it('follows the answer of the server, and the rights only without one', () => {
    const member = { isAdmin: false, isTenantAdmin: false };
    const admin = { isAdmin: false, isTenantAdmin: true };
    expect(canRelease({ scope: 'Employee', mayRelease: true }, member)).toBe(true);
    expect(canRelease({ scope: 'Employee', mayRelease: false }, admin)).toBe(false);
    expect(canRelease({ scope: 'Employee' }, member)).toBe(false);
    expect(canRelease({ scope: 'Tenant' }, admin)).toBe(true);
  });
});
