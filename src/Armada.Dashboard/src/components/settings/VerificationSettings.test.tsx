import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { updateSettings } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';
import VerificationSettings, { toVerificationDraft, verificationPayload } from './VerificationSettings';

vi.mock('armada-ai-client', () => ({ updateSettings: vi.fn() }));
const localeValue = { t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en' };
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));

describe('VerificationSettings', () => {
  beforeEach(() => { vi.mocked(updateSettings).mockReset().mockResolvedValue({}); });

  it('is not set until a person sets it, and says what setting it does', async () => {
    render(<VerificationSettings settings={{ minDetectionRate: { economy: null, standard: null, premium: null } }} locked={false} onSaved={vi.fn()} notify={vi.fn()} />);
    const premium = screen.getByLabelText('Premium work (%)');
    expect(premium).toHaveValue(null);
    expect(premium).toHaveAttribute('placeholder', 'Not set');
    expect(screen.getAllByText('Not set: nobody is refused.')).toHaveLength(3);
    fireEvent.change(premium, { target: { value: '80' } });
    expect(screen.getByText('Below 80% of the planted defects, a measured reviewer is refused.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Save Minimums' }));
    await waitFor(() => expect(updateSettings).toHaveBeenCalledWith({ verification: { minDetectionRate: { economy: null, standard: null, premium: 0.8 } } }));
  });

  it('refuses a share outside 0 to 100 and clears a minimum with an empty box', () => {
    const draft = toVerificationDraft({ minDetectionRate: { premium: 0.855 } });
    expect(draft).toEqual({ economy: '', standard: '', premium: '85.5' });
    expect(verificationPayload({ ...draft, premium: '' }).minDetectionRate?.premium).toBeNull();
    render(<VerificationSettings settings={{ minDetectionRate: { premium: 0.8 } }} locked={false} onSaved={vi.fn()} notify={vi.fn()} />);
    fireEvent.change(screen.getByLabelText('Premium work (%)'), { target: { value: '120' } });
    expect(screen.getByText('Must be from 0 to 100, or empty.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Save Minimums' })).toBeDisabled();
  });
});
