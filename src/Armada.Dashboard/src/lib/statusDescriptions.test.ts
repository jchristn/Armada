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

  it('covers a proposal as well as a command prompt while a mission waits for approval', () => {
    // A proposal (create_memory, for example) parks the mission at once: there was no command and no time limit.
    const text = statusDescription('WaitingForApproval');
    expect(text).toMatch(/run a command or take another action/);
    expect(text).toMatch(/approve or deny the request in Needs You/);
    expect(text).not.toMatch(/nobody|in time|prompt|the command/i);
  });

  it('covers a dispute that a manager decides as well as a question while a mission waits for an answer', () => {
    // A review with a disputed blocking finding waits here for a manager: nobody asked a question, and it is not the reader's turn.
    const text = statusDescription('AwaitingAnswer');
    expect(text).toMatch(/question is answered or a dispute over a finding is decided/);
    expect(text).toMatch(/a manager or a person decides/);
    expect(text).not.toMatch(/the employee asked|answer it|Needs You/i);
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
