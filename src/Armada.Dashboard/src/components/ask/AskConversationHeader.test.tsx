import { fireEvent, render, screen } from '@testing-library/react';
import type { ComponentProps } from 'react';
import type { Captain, Conversation, Harbor } from 'armada-ai-client/types/models';
import AskConversationHeader from './AskConversationHeader';
import { translateTemplate } from '../../i18n/runtime';

vi.mock('../../context/LocaleContext', () => ({
  useLocale: () => ({ t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params) }),
}));

const inheriting: Conversation = {
  id: 'ath_1', title: 'Release prep', employeeId: 'emp_1', captainId: 'cpt_1', pinned: false, archived: false, unreadCount: 0,
  harborId: 'hbr_1', workingDirectory: '~/code/app', cliPermissionPolicy: null,
  cliPermission: { requested: 'ApproveInArmada', effective: 'ApproveInArmada', source: 'ServerDefault', fallbackReason: null },
};

function renderHeader(props: Partial<ComponentProps<typeof AskConversationHeader>> = {}) {
  const handlers = {
    onDraftCaptainChange: vi.fn(), onRename: vi.fn(), onCaptainChange: vi.fn(), onSummarize: vi.fn(), onTogglePin: vi.fn(),
    onToggleArchive: vi.fn(), onToggleShared: vi.fn(), onDelete: vi.fn(), onOpenList: vi.fn(), onCliPolicyChange: vi.fn(),
    onRunOnChange: vi.fn(), onWorkingDirectoryChange: vi.fn(),
  };
  const view = render(
    <AskConversationHeader
      thread={inheriting}
      captains={[{ id: 'cpt_1', name: 'Ada', model: 'opus' } as Captain]}
      harbors={[{ id: 'hbr_1', name: 'laptop', connectionStatus: 'Connected' } as Harbor]}
      draftCaptainId=""
      busy={false}
      {...handlers}
      {...props}
    />,
  );
  return { ...view, handlers };
}

const cliTools = () => screen.getByRole('combobox', { name: 'CLI tools' }) as HTMLSelectElement;

describe('AskConversationHeader', () => {
  it('gives Captain, CLI tools, Run on and Folder one structure, in that order, below the title row', () => {
    const { container } = renderHeader();
    const fields = Array.from(container.querySelectorAll('.ask-conv-controls > *'));
    expect(fields.map((f) => f.className)).toEqual(Array(4).fill('ask-conv-field'));
    expect(fields.map((f) => f.firstElementChild?.textContent)).toEqual(['Captain', 'CLI tools', 'Run on', 'Folder']);
    const controls = [
      screen.getByRole('combobox', { name: 'Captain' }), cliTools(),
      screen.getByRole('combobox', { name: 'Run on' }), screen.getByRole('textbox', { name: 'Folder' }),
    ];
    fields.forEach((f, i) => {
      expect(f.firstElementChild).toHaveClass('ask-conv-field-label');
      expect(f.children[1]).toBe(controls[i]);
    });

    const main = container.querySelector('.ask-conv-header-main');
    expect(main).toContainElement(screen.getByRole('button', { name: /Release prep/ }));
    expect(main).toContainElement(screen.getByRole('button', { name: 'Summarize' }));
    expect(main).toContainElement(screen.getByRole('button', { name: 'More conversation actions' }));
  });

  it('names the policy in force in Inherit, and keeps the full sentence in the tooltip and the description', () => {
    renderHeader();
    const sentence = 'Effective: Approve in Armada (from the server default).';
    expect(cliTools().selectedOptions[0]).toHaveTextContent(/^Inherit \(Approve in Armada\)$/);
    expect(cliTools().title).toMatch(/^How the captain CLI handles shell commands/);
    expect(cliTools().title).toContain(sentence);
    expect(cliTools()).toHaveAccessibleDescription(sentence);
    expect(cliTools()).toHaveAttribute('aria-describedby', 'ask-cli-policy-effective');
    expect(screen.getByTestId('ask-cli-policy-effective')).toHaveClass('sr-only');
  });

  it('leaves Inherit plain when the conversation has a policy of its own', () => {
    renderHeader({ thread: { ...inheriting, cliPermissionPolicy: 'Refuse', cliPermission: { requested: 'Refuse', effective: 'Refuse', source: 'Conversation' } } });
    expect(cliTools()).toHaveValue('Refuse');
    expect(cliTools().options[0].textContent).toBe('Inherit');
    expect(cliTools()).toHaveAccessibleDescription('Effective: Refuse (from this conversation).');
  });

  it('leaves Inherit plain and undescribed when no resolution is known', () => {
    renderHeader({ thread: { ...inheriting, cliPermission: null } });
    expect(cliTools().selectedOptions[0].textContent).toBe('Inherit');
    expect(cliTools()).not.toHaveAttribute('aria-describedby');
    expect(screen.queryByTestId('ask-cli-policy-effective')).not.toBeInTheDocument();
  });

  it('shows only Captain for a new conversation, and no controls to a guest', () => {
    const { container, unmount } = renderHeader({ thread: null });
    expect(container.querySelectorAll('.ask-conv-field')).toHaveLength(1);
    expect(screen.getByRole('banner')).toHaveClass('ask-conv-header', 'is-new');
    expect(screen.getByRole('combobox', { name: 'Captain' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Summarize' })).not.toBeInTheDocument();
    unmount();

    renderHeader({ guest: true });
    expect(screen.getByRole('heading', { name: 'Release prep' })).toBeInTheDocument();
    expect(screen.queryByRole('combobox')).not.toBeInTheDocument();
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Summarize' })).not.toBeInTheDocument();
  });

  it('locks Captain, Run on and Folder while busy, and still saves changes otherwise', () => {
    const { unmount } = renderHeader({ busy: true });
    expect(screen.getByRole('combobox', { name: 'Captain' })).toBeDisabled();
    expect(screen.getByRole('combobox', { name: 'Run on' })).toBeDisabled();
    expect(screen.getByRole('textbox', { name: 'Folder' })).toBeDisabled();
    unmount();

    const { handlers } = renderHeader();
    fireEvent.change(cliTools(), { target: { value: 'Refuse' } });
    expect(handlers.onCliPolicyChange).toHaveBeenCalledWith('Refuse');
    const folder = screen.getByRole('textbox', { name: 'Folder' });
    fireEvent.change(folder, { target: { value: ' ~/other ' } });
    fireEvent.blur(folder);
    expect(handlers.onWorkingDirectoryChange).toHaveBeenCalledWith('~/other');
  });
});
