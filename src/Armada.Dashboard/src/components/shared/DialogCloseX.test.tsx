import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ exportManifest: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});

import ConfirmDialog from './ConfirmDialog';
import ErrorModal from './ErrorModal';
import JsonViewer from './JsonViewer';
import ModalHeader from './ModalHeader';
import ManifestExportDialog from '../organization/ManifestExportDialog';

/** Every dialog closes with the shared X (accessible name "Close") and none shows a worded "Close" button. */
function expectXAndNoWordedClose(dialog: HTMLElement) {
  const closes = within(dialog).getAllByRole('button', { name: 'Close' });
  expect(closes.some((button) => button.classList.contains('dialog-close'))).toBe(true);
  for (const button of within(dialog).getAllByRole('button')) {
    expect(button.textContent?.trim()).not.toBe('Close');
  }
}

describe('dialogs close with the X in the upper right', () => {
  beforeEach(() => api.exportManifest.mockResolvedValue({ text: 'employees: []', employees: 0, notes: [] }));

  it('a confirmation keeps Cancel and adds the X, which cancels', () => {
    const onCancel = vi.fn();
    render(<ConfirmDialog open title="Delete it?" message="Gone for good." onConfirm={vi.fn()} onCancel={onCancel} />);
    const dialog = screen.getByRole('alertdialog');
    expectXAndNoWordedClose(dialog);
    expect(within(dialog).getByRole('button', { name: 'Cancel' })).toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Close' }));
    expect(onCancel).toHaveBeenCalledTimes(1);
  });

  it('the error message and the JSON viewer use the shared X', () => {
    const onClose = vi.fn();
    const { unmount } = render(<ErrorModal error="It broke." onClose={onClose} />);
    expectXAndNoWordedClose(screen.getByRole('alertdialog'));
    unmount();
    render(<JsonViewer open title="Mission" data={{ id: 'msn_1' }} onClose={onClose} />);
    const viewer = document.querySelector('.json-viewer-modal') as HTMLElement;
    expectXAndNoWordedClose(viewer);
    fireEvent.click(within(viewer).getByRole('button', { name: 'Close' }));
    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it('a DialogShell dialog lost its footer Close button', async () => {
    render(<ManifestExportDialog onClose={vi.fn()} />);
    const dialog = screen.getByRole('dialog');
    await waitFor(() => expect(within(dialog).getByRole('button', { name: 'Download' })).toBeEnabled());
    expectXAndNoWordedClose(dialog);
  });

  it('a legacy modal header puts the X after the heading and can disable it', () => {
    const onClose = vi.fn();
    render(<div className="modal" role="dialog" aria-label="Edit Fleet"><ModalHeader onClose={onClose} closeDisabled><h3>Edit Fleet</h3></ModalHeader></div>);
    const dialog = screen.getByRole('dialog');
    expectXAndNoWordedClose(dialog);
    const header = dialog.querySelector('.modal-header') as HTMLElement;
    expect(header.lastElementChild).toBe(within(dialog).getByRole('button', { name: 'Close' }));
    expect(within(dialog).getByRole('button', { name: 'Close' })).toBeDisabled();
  });
});
