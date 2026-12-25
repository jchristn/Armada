import { describe, expect, it } from 'vitest';
import { routingBucketLabel } from './usageSelection';

describe('routingBucketLabel', () => {
  it('splits a code with a number into words, as the phone and the dashboard show it', () => {
    expect(routingBucketLabel('EmployeePriority1')).toBe('Employee Priority 1');
    expect(routingBucketLabel('EmployeeDefault')).toBe('Employee Default');
    expect(routingBucketLabel('RequestedTarget')).toBe('Requested target');
    expect(routingBucketLabel(null)).toBe('');
  });
});
