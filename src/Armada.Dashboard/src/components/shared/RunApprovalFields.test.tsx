import { fireEvent, render, screen } from '@testing-library/react';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import type { RunApprovalOptions } from 'armada-ai-client/types/models';
import RunApprovalFields from './RunApprovalFields';

const auth = { isAdmin: true, isTenantAdmin: false };
vi.mock('../../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (s: string) => s }) }));
function Form() {
  const [value, setValue] = useState<RunApprovalOptions | null>(null);
  return <><RunApprovalFields value={value} onChange={setValue} /><output>{JSON.stringify(value)}</output></>;
}
describe('Per-run approvals', () => {
  it('sets no limit until a person asks for one, then starts at ten minutes with Deny', () => {
    render(<Form />);
    expect(screen.getByLabelText('Approve all')).not.toBeChecked();
    expect(screen.getByRole('status')).toHaveTextContent('null');
    expect(screen.queryByLabelText('Approval timeout (seconds)')).not.toBeInTheDocument();
    fireEvent.click(screen.getByLabelText('Limit how long an approval may wait'));
    expect(screen.getByText('A review that nobody answers in time is denied, and the work ends there.')).toBeInTheDocument();
    expect(screen.getByLabelText('Approval timeout (seconds)')).toHaveValue(600);
    fireEvent.change(screen.getByLabelText('Approval timeout (seconds)'), { target: { value: '45' } });
    fireEvent.change(screen.getByLabelText('Default answer on timeout'), { target: { value: 'Approve' } });
    expect(screen.getByRole('status')).toHaveTextContent('"timeoutSeconds":45');
    expect(screen.getByRole('status')).toHaveTextContent('"timeoutDecision":"Approve"');
  });
  it('hides the limit while approve all is selected, and goes back to no limit', () => {
    render(<Form />);
    fireEvent.click(screen.getByLabelText('Approve all'));
    expect(screen.queryByLabelText('Approval timeout (seconds)')).not.toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('"approveAll":true');
    fireEvent.click(screen.getByLabelText('Approve all'));
    expect(screen.getByRole('status')).toHaveTextContent('null');
  });
  it('restricts automatic approval choices to administrators', () => {
    auth.isAdmin = false;
    try {
      render(<Form />);
      expect(screen.getByLabelText('Approve all')).toBeDisabled();
      expect(screen.queryByRole('option', { name: 'Approve' })).not.toBeInTheDocument();
    } finally { auth.isAdmin = true; }
  });
});
