import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { Finding } from 'armada-ai-client/types/models';

const api = vi.hoisted(() => ({ disposeFinding: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text }) }));

import FindingAnswerDialog from './FindingAnswerDialog';
import { FINDING_DISPOSITION_TEXT } from '../../lib/feedback';

const open = (over: Partial<Finding>) => render(<FindingAnswerDialog finding={{ id: 'fnd_1', subjectKind: 'Plan', disputeUpheld: null, ...over } as Finding} onClose={() => {}} onAnswered={() => {}} />);
const radio = (text: string) => screen.getAllByRole('radio').find((input) => input.closest('label')?.textContent?.startsWith(text)) as HTMLElement;

describe('FindingAnswerDialog', () => {
  it('asks for a reason with every answer but Fixed, as the server does', async () => {
    open({});
    await userEvent.click(radio(FINDING_DISPOSITION_TEXT.Fixed));
    expect(screen.getByRole('button', { name: 'Send the answer' })).toBeEnabled();
    await userEvent.click(radio(FINDING_DISPOSITION_TEXT.Duplicate));
    await userEvent.type(screen.getByLabelText('Id of the finding that says the same'), 'fnd_2');
    expect(screen.getByRole('button', { name: 'Send the answer' })).toBeDisabled();
    await userEvent.type(screen.getByLabelText('Why'), 'The same scenario.');
    expect(screen.getByRole('button', { name: 'Send the answer' })).toBeEnabled();
  });

  it('offers only Fixed once a manager upheld the finding', () => {
    open({ disputeUpheld: true });
    expect(screen.getAllByRole('radio')).toHaveLength(1);
    expect(radio(FINDING_DISPOSITION_TEXT.Fixed)).toBeChecked();
    expect(screen.getByText('A manager upheld this finding, so it must be fixed.')).toBeInTheDocument();
  });
});
