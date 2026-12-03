import { describe, expect, it } from 'vitest';
import { sliceCapFormError, sliceCapFormFrom, sliceCapLabel, sliceCapPayload } from './sliceCap';

describe('sliceCap', () => {
  it('blank means the size probe decides and sends null', () => {
    expect(sliceCapFormFrom(null)).toBe('');
    expect(sliceCapFormFrom(undefined)).toBe('');
    expect(sliceCapPayload('')).toBeNull();
    expect(sliceCapPayload('  ')).toBeNull();
    expect(sliceCapLabel(null)).toBe('Size probe decides');
  });

  it('0 is unlimited and is sent as 0', () => {
    expect(sliceCapFormFrom(0)).toBe('0');
    expect(sliceCapPayload('0')).toBe(0);
    expect(sliceCapLabel(0)).toBe('Unlimited');
  });

  it('a cap from 1 to 50 is sent as the number', () => {
    expect(sliceCapPayload('1')).toBe(1);
    expect(sliceCapPayload(' 50 ')).toBe(50);
    expect(sliceCapLabel(1)).toBe('1 slice');
    expect(sliceCapLabel(3)).toBe('{{count}} slices');
  });

  it('rejects values that are not whole numbers from 0 to 50', () => {
    expect(sliceCapFormError('51')).toBe('The slice cap must be 0 (unlimited) or between 1 and 50.');
    expect(sliceCapFormError('-1')).toBe('Enter a whole number.');
    expect(sliceCapFormError('2.5')).toBe('Enter a whole number.');
    expect(sliceCapFormError('two')).toBe('Enter a whole number.');
    expect(sliceCapFormError('4')).toBeNull();
    expect(sliceCapPayload('51')).toBeNull();
  });
});
