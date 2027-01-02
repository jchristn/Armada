import { render, screen } from '@testing-library/react';
import { beforeEach, expect, it, vi } from 'vitest';
import StatusBadge from './StatusBadge';
import { buildFlowGraph } from '../../lib/missionFlow';
import { statusDescription } from '../../lib/statusDescriptions';
import { flow, stage } from '../../test/missionFlowFixtures';

let locale = 'en';
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => (locale === 'en' ? text : `${locale}:${text}`) }) }));
beforeEach(() => { locale = 'en'; });

it('names a status in a list as the flow view does', () => {
  render(<StatusBadge status="InProgress" />);
  const badge = screen.getByText('Working');
  expect(badge).toHaveClass('tag', 'inprogress');
  expect(badge).toHaveAttribute('title', statusDescription('InProgress'));
  const running = flow([stage('build', { employeeName: 'Backend Engineer', duty: 'Build', status: 'InProgress' })]);
  expect(buildFlowGraph(running).nodes.map((node) => node.status)).toContain('Working');
});

it('translates the name, and writes a status without one in words', () => {
  const { rerender } = render(<StatusBadge status="RollingBack" />);
  expect(screen.getByText('Rolling Back')).toBeInTheDocument();
  locale = 'de';
  rerender(<StatusBadge status="AwaitingAnswer" />);
  expect(screen.getByText('de:Waiting for an answer')).toBeInTheDocument();
});
