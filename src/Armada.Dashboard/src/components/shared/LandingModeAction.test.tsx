import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { LandingPreviewResult } from 'armada-ai-client/types/models';
import LandingModeAction from './LandingModeAction';

const api = vi.hoisted(() => ({
  getMissionLandingPreview: vi.fn(), getVesselLandingPreview: vi.fn(), getVessel: vi.fn(),
  setVesselLandingMode: vi.fn(), setVoyageLandingMode: vi.fn(),
}));
const auth = vi.hoisted(() => ({ isAdmin: false, isTenantAdmin: true }));
vi.mock('armada-ai-client', () => api);
vi.mock('../../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text }) }));
const preview = (source: LandingPreviewResult['effectiveLandingModeSource'] = 'Voyage') => ({
  vesselId: 'vsl_1', missionId: 'msn_1', voyageId: 'vyg_1', effectiveLandingMode: 'None', effectiveLandingModeSource: source,
} as LandingPreviewResult);

beforeEach(() => {
  vi.resetAllMocks();
  auth.isTenantAdmin = true;
  api.setVoyageLandingMode.mockImplementation(async (_id, landingMode) => ({ landingMode }));
  api.setVesselLandingMode.mockImplementation(async (_id, landingMode) => ({ landingMode }));
  api.getMissionLandingPreview.mockResolvedValue(preview());
  api.getVessel.mockResolvedValue({ workingDirectory: '/checkout', localPath: '/repo' });
});

function open(value = preview(), onSaved = vi.fn()) {
  render(<LandingModeAction issueCode="manual_landing_only" preview={value} onSaved={onSaved} />);
  fireEvent.click(screen.getByRole('button', { name: 'Set landing mode' }));
  return onSaved;
}

describe('LandingModeAction', () => {
  it('offers the action only for manual landing and management permission', () => {
    const { rerender } = render(<LandingModeAction issueCode="landing_held" preview={preview()} onSaved={vi.fn()} />);
    expect(screen.queryByRole('button')).toBeNull();
    auth.isTenantAdmin = false;
    rerender(<LandingModeAction issueCode="manual_landing_only" preview={preview()} onSaved={vi.fn()} />);
    expect(screen.queryByRole('button')).toBeNull();
  });

  it.each(['Voyage', 'Vessel', 'Server', 'BuiltInDefault'] as const)('saves at the deciding level for %s and reloads page data', async source => {
    api.getMissionLandingPreview.mockResolvedValue(preview(source));
    const reload = open(preview(source));
    expect(screen.getByText(/Saving does not land finished work/)).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(reload).toHaveBeenCalledOnce());
    expect(api.getMissionLandingPreview).toHaveBeenCalledWith('msn_1');
    if (source === 'Voyage') {
      expect(api.setVoyageLandingMode).toHaveBeenCalledWith('vyg_1', 'MergeAndPush');
      expect(api.setVesselLandingMode).not.toHaveBeenCalled();
    } else {
      expect(api.setVesselLandingMode).toHaveBeenCalledWith('vsl_1', 'MergeAndPush');
      expect(api.setVoyageLandingMode).not.toHaveBeenCalled();
    }
    expect(screen.queryByRole('dialog')).toBeNull();
  });

  it('rejects an empty save response without claiming success', async () => {
    api.setVoyageLandingMode.mockResolvedValue(null);
    const reload = open();
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Failed to save landing mode.');
    expect(reload).not.toHaveBeenCalled();
    expect(screen.getByRole('dialog')).toBeTruthy();
  });

  it('keeps the dialog open with the server error', async () => {
    api.setVoyageLandingMode.mockRejectedValue(new Error('Permission changed on server'));
    const reload = open();
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Permission changed on server');
    expect(screen.getByRole('alert')).toHaveClass('alert-error');
    expect(screen.getByRole('dialog')).toBeTruthy();
    expect(reload).not.toHaveBeenCalled();
  });

  it('keeps the keyboard on Save when saving fails, and saves once however often it is pressed', async () => {
    let fail!: (reason: Error) => void;
    api.setVoyageLandingMode.mockReturnValue(new Promise((_resolve, reject) => { fail = reject; }));
    open();
    const save = screen.getByRole('button', { name: 'Save' });
    save.focus();
    fireEvent.click(save);
    fireEvent.click(save);
    await waitFor(() => expect(api.setVoyageLandingMode).toHaveBeenCalledOnce());
    expect(save).toHaveAttribute('aria-disabled', 'true');
    fail(new Error('Refused'));
    await screen.findByRole('alert');
    expect(save).toHaveFocus();
    expect(api.setVoyageLandingMode).toHaveBeenCalledOnce();
  });

  it('gives the keyboard to the page when the button leaves with its issue', () => {
    const page = (issue: boolean) => <main id="main-content" tabIndex={-1}>{issue && <LandingModeAction issueCode="manual_landing_only" preview={preview()} onSaved={vi.fn()} />}</main>;
    const { rerender } = render(page(true));
    screen.getByRole('button', { name: 'Set landing mode' }).focus();
    rerender(page(false));
    expect(screen.getByRole('main')).toHaveFocus();
  });

  it('requires a new review if the deciding level changed', async () => {
    api.getMissionLandingPreview.mockResolvedValue(preview('Vessel'));
    open();
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The landing settings changed.');
    expect(api.setVoyageLandingMode).not.toHaveBeenCalled();
    expect(api.setVesselLandingMode).not.toHaveBeenCalled();
    expect(screen.getByText(/comes from this vessel/)).toBeTruthy();
  });

  it.each([null, 'error'])('does not save when the preview is unavailable (%s)', async failure => {
    if (failure) api.getMissionLandingPreview.mockRejectedValue(new Error('Preview failed'));
    else api.getMissionLandingPreview.mockResolvedValue(null);
    open();
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(api.setVoyageLandingMode).not.toHaveBeenCalled();
  });

  it.each([{ workingDirectory: '', localPath: '/repo' }, { workingDirectory: '/checkout', localPath: '' }])('blocks LocalMerge without both paths', async vessel => {
    api.getVessel.mockResolvedValue(vessel);
    open();
    fireEvent.change(screen.getByRole('combobox'), { target: { value: 'LocalMerge' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Local Merge needs');
    expect(api.setVoyageLandingMode).not.toHaveBeenCalled();
  });

  it('allows an explicit inherit choice and reloads the vessel preview', async () => {
    const value = { ...preview('Vessel'), missionId: null, voyageId: null };
    api.getVesselLandingPreview.mockResolvedValue(value);
    const reload = open(value);
    fireEvent.change(screen.getByRole('combobox'), { target: { value: '' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(reload).toHaveBeenCalledOnce());
    expect(api.setVesselLandingMode).toHaveBeenCalledWith('vsl_1', null);
    expect(api.getVesselLandingPreview).toHaveBeenCalledWith('vsl_1', undefined);
  });
});
