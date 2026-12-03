import { describe, expect, it } from 'vitest';
import { parallelSlicesFormError, parallelSlicesFormFrom, parallelSlicesLabel, parallelSlicesPayload } from './parallelSlices';

describe('parallelSlices', () => {
  it('blank means the server setting', () => {
    expect(parallelSlicesFormFrom(null)).toBe('');
    expect(parallelSlicesFormFrom(undefined)).toBe('');
    expect(parallelSlicesPayload('')).toBeNull();
    expect(parallelSlicesLabel(null)).toBe('Server setting');
  });

  it('0 is no slice limit and 1 runs slices one at a time', () => {
    expect(parallelSlicesPayload('0')).toBe(0);
    expect(parallelSlicesLabel(0)).toBe('No slice limit');
    expect(parallelSlicesLabel(1)).toBe('One at a time');
    expect(parallelSlicesLabel(3)).toBe('{{count}} at once');
    expect(parallelSlicesPayload(' 20 ')).toBe(20);
  });

  it('refuses out of range and non-integers', () => {
    expect(parallelSlicesFormError('21')).toBe('The parallel slice limit must be 0 (no limit) or between 1 and 20.');
    expect(parallelSlicesFormError('-1')).toBe('Enter a whole number.');
    expect(parallelSlicesFormError('1.5')).toBe('Enter a whole number.');
    expect(parallelSlicesFormError('2')).toBeNull();
    expect(parallelSlicesPayload('21')).toBeNull();
  });
});
