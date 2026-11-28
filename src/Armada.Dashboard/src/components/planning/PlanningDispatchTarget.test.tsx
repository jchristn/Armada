import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import PlanningDispatchCard from './PlanningDispatchCard';
import { emptyTargetDraft, type CaptainTargetDraft } from '../../lib/captainTarget';

vi.mock('../../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/client')>()),
  listCaptains: vi.fn(async () => ({ success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: 0, totalMs: 1, objects: [] })),
  listRuntimeLogins: vi.fn(async () => ({ success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: 0, totalMs: 1, objects: [] })),
  listHarbors: vi.fn(async () => []),
  previewCaptainTargetSelection: vi.fn(async () => { throw new Error('none'); }),
}));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (s: string) => s, formatDateTime: (s: string) => s }) }));

const t = (value: string) => value;

describe('PlanningDispatchCard captain target (1.6.0)', () => {
  it('puts the target picker in the card and reports a mode change', () => {
    const onTargetChange = vi.fn();
    render(
      <MemoryRouter>
        <PlanningDispatchCard
          t={t} selectedMessage={null} dispatchTitle="" dispatchDescription="Do it." canSummarize={false} canOpenInDispatch canDispatch
          summarizing={false} dispatching={false} onDispatchTitleChange={() => undefined} onDispatchDescriptionChange={() => undefined}
          onSummarize={() => undefined} onOpenInDispatch={() => undefined} onDispatch={() => undefined}
          targetDraft={emptyTargetDraft()} onTargetChange={onTargetChange} vesselId="vsl_1"
        />
      </MemoryRouter>,
    );
    expect(screen.getByText('Who runs it')).toBeInTheDocument();
    expect(screen.queryByText(/use Open In Dispatch/)).toBeNull();
    const radios = screen.getAllByRole('radio');
    expect(radios.length).toBeGreaterThan(1);
    fireEvent.click(radios[radios.length - 1]);
    const draft = onTargetChange.mock.calls[0][0] as CaptainTargetDraft;
    expect(draft.mode).not.toBe('auto');
  });
});
