import { describe, expect, it } from 'vitest';
import { catalogProblems } from '../test/catalogKeys';
import { STATUS_DESCRIPTIONS, STATUS_WORDS, statusDescription, statusName } from './statusDescriptions';

describe('statusDescription', () => {
  it('looks statuses up case-insensitively', () => {
    expect(statusDescription('LandingFailed')).toBe(STATUS_DESCRIPTIONS.landingfailed);
    expect(statusDescription('REVIEW')).toContain('ready for review');
  });

  it('returns an empty string for unknown or missing statuses', () => {
    expect(statusDescription('NoSuchStatus')).toBe('');
    expect(statusDescription(null)).toBe('');
    expect(statusDescription(undefined)).toBe('');
  });
});

describe('status words', () => {
  it('describes every status that has a name', () => {
    expect(Object.keys(STATUS_WORDS)).toHaveLength(16);
    for (const status of Object.keys(STATUS_WORDS)) expect(statusDescription(status), status).not.toBe('');
  });

  it('claims only what is true of every mission in the status', () => {
    // A stage that handed on never merged, a failure need not have been retried, and a stage before another one is not landed by hand.
    expect(statusDescription('Complete')).not.toMatch(/merged/i);
    expect(statusDescription('Failed')).not.toMatch(/recovery attempts/i);
    expect(statusDescription('WorkProduced')).not.toMatch(/retry landing|merge the branch/i);
  });

  it('names a status, and returns one without a name as it is', () => {
    expect(statusName('InProgress')).toBe('Working');
    expect(statusName('AwaitingAmendment')).toBe('Waiting for a new plan');
    expect(statusName('RollingBack')).toBe('RollingBack');
  });

  it('has the names and the texts of the states that wait for a person in every language', () => {
    const described = ['workproduced', 'pullrequestopen', 'waitingforapproval', 'awaitinganswer', 'awaitingamendment', 'complete', 'failed'];
    expect(catalogProblems([...Object.values(STATUS_WORDS), ...described.map((key) => STATUS_DESCRIPTIONS[key])])).toEqual([]);
  });
});
