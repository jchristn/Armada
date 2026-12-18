import { expect, it } from 'vitest';
import type { Employee } from 'armada-ai-client/types/models';
import { seedStepAssignments, captainAssignmentOverrides, buildDispatchVoyageRequest } from './dispatchRequest';

it('sends a read-only mode on every mission and omits the Implementation default', () => {
  const draft = { vesselId: 'vsl_1', prompt: 'Audit the parser', priority: 100, voyageTitle: '', objectiveId: '', pipeline: '', selectedPlaybooks: [], stepAssignments: {}, multiTaskTitle: 'Multi' };
  expect(buildDispatchVoyageRequest({ ...draft, mode: 'Audit' }).missions[0].mode).toBe('Audit');
  expect('mode' in buildDispatchVoyageRequest({ ...draft, mode: 'Implementation' }).missions[0]).toBe(false);
  expect('mode' in buildDispatchVoyageRequest(draft).missions[0]).toBe(false);
});

it('keeps employees with priorities on automatic routing despite a stored legacy default', () => {
  const employee = { name: 'Architect', defaultCaptainId: 'cpt_legacy', captainPriorities: [{ runtime: 'Mux' }] } as Employee;
  expect(seedStepAssignments({}, ['Architect'], [employee]).Architect.captainId).toBeNull();
  expect(seedStepAssignments({ Architect: { captainId: 'cpt_explicit', fallbackTier: null } }, ['Architect'], [employee]).Architect.captainId).toBe('cpt_explicit');
});

it('still prefills the legacy default for an empty hierarchy', () => {
  const employee = { name: 'Architect', defaultCaptainId: 'cpt_legacy', captainPriorities: [] } as unknown as Employee;
  expect(seedStepAssignments({}, ['Architect'], [employee]).Architect.captainId).toBe('cpt_legacy');
});

it('preserves strict captain selection only for an explicit captain', () => {
  expect(captainAssignmentOverrides({ Worker: { captainId: 'cpt_deepseek', fallbackTier: 'Standard', strictCaptain: true } }))
    .toEqual([{ employeeName: 'Worker', captainId: 'cpt_deepseek', fallbackTier: 'Standard', strictCaptain: true }]);
  expect(captainAssignmentOverrides({ Worker: { captainId: null, fallbackTier: 'Standard', strictCaptain: true } }))
    .toEqual([{ employeeName: 'Worker', captainId: null, fallbackTier: 'Standard' }]);
});

it('sends the captain target from the picker and none for automatic routing', () => {
  const draft = { vesselId: 'vsl_1', prompt: 'Fix it', priority: 100, voyageTitle: '', objectiveId: '', pipeline: '', selectedPlaybooks: [], stepAssignments: {}, multiTaskTitle: 'Multi' };
  expect('captainTarget' in buildDispatchVoyageRequest(draft)).toBe(false);
  expect('captainTarget' in buildDispatchVoyageRequest({ ...draft, captainTarget: null })).toBe(false);
  const target = { kind: 'Runtime' as const, runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance' as const, strict: true };
  expect(buildDispatchVoyageRequest({ ...draft, captainTarget: target }).captainTarget).toEqual(target);
});
