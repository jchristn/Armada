import { describe, expect, it } from 'vitest';
import { canRollBackDeployment, canVerifyDeployment } from './deploymentActs';

describe('deploymentActs', () => {
  it('offers an act only where the server takes it', () => {
    const statuses = ['PendingApproval', 'Running', 'Succeeded', 'VerificationFailed', 'Failed', 'Denied', 'RollingBack', 'RolledBack', null];
    expect(statuses.filter(canVerifyDeployment)).toEqual(['Succeeded', 'VerificationFailed']);
    expect(statuses.filter(canRollBackDeployment)).toEqual(['Succeeded', 'VerificationFailed', 'Failed']);
  });
});
