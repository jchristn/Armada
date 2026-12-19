import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Meter } from './Meter';

describe('Meter', () => {
  it('reads storage in units a person knows, on screen and to a screen reader', () => {
    render(<Meter label="Artifact storage" used={5 * 1024 * 1024} limit={1024 * 1024 * 1024} unit="bytes" />);
    expect(screen.getByText('5.0 MB of 1.0 GB')).toBeTruthy();
    expect(screen.getByLabelText('Artifact storage: 5.0 MB of 1.0 GB')).toBeTruthy();
  });

  it('says that nothing limits a plan without an entitlement', () => {
    render(<Meter label="Artifact storage" used={0} limit={null} unit="bytes" />);
    expect(screen.getByText('0 B used, no limit')).toBeTruthy();
  });

  it('does not show a number it was not given as zero', () => {
    const { container } = render(<><Meter label="Users" used={null} limit={10} /><Meter label="Secrets" used={undefined} limit={null} /></>);
    expect(screen.getByText('Not known, limit 10')).toBeTruthy();
    expect(screen.getByText('Not known, no limit')).toBeTruthy();
    expect(container.querySelector('meter')).toBeNull();
  });

  it('keeps counts as numbers', () => {
    render(<Meter label="Vessels" used={3} limit={10} />);
    expect(screen.getByText('3 of 10')).toBeTruthy();
  });
});
