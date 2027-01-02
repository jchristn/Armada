import { render, screen } from '@testing-library/react';
import type { MissionAssignmentBlocker, MissionStanding } from 'armada-ai-client/types/models';
import { translateTemplate, type I18nCatalog } from '../../i18n/runtime';
import MissionStandingCard from './MissionStandingCard';

const catalog = {
  defaultLocale: 'en',
  supportedLocales: [{ code: 'en' }, { code: 'de' }],
  locales: {
    de: {
      phrases: {
        Reason: 'Grund',
        'Next step': 'N\u00e4chster Schritt',
        Command: 'Befehl',
        'None of the {{count}} stages after it can run.': 'Keine der {{count}} Stufen danach kann laufen.',
        'Merge the pull request: {{url}}': 'Pull Request zusammenf\u00fchren: {{url}}',
      },
    },
  },
} as unknown as I18nCatalog;

let locale = 'en';
vi.mock('../../context/LocaleContext', () => ({
  useLocale: () => ({ t: (text: string, params?: Record<string, string>) => translateTemplate(locale, text, catalog, params) }),
}));

function card(standing: MissionStanding | null | undefined, blocker?: Partial<MissionAssignmentBlocker>) {
  render(<MissionStandingCard standing={standing} shownBlocker={blocker as MissionAssignmentBlocker | undefined} />);
  return screen.queryByTestId('mission-standing');
}

describe('MissionStandingCard', () => {
  beforeEach(() => { locale = 'en'; });

  it('translates both sentences with their keys and values', () => {
    locale = 'de';
    const shown = card({
      reason: 'None of the 2 stages after it can run.', reasonKey: 'None of the {{count}} stages after it can run.', reasonParams: { count: '2' },
      nextStep: 'Merge the pull request: https://example.com/1', nextStepKey: 'Merge the pull request: {{url}}', nextStepParams: { url: 'https://example.com/1' },
      command: 'armada inbox',
    });
    expect(shown).toHaveTextContent('Grund: Keine der 2 Stufen danach kann laufen.');
    expect(shown).toHaveTextContent('N\u00e4chster Schritt: Pull Request zusammenf\u00fchren: https://example.com/1');
    expect(shown).toHaveTextContent('Befehl: armada inbox');
  });

  it.each(['en', 'de'])('shows the English text for an unknown key in %s', (code) => {
    locale = code;
    const shown = card({
      reason: 'A newer reason.', reasonKey: 'standing.newer.reason',
      nextStep: 'Do 3 newer things', nextStepKey: 'standing.newer.{{count}}', nextStepParams: { count: '3' },
    });
    expect(shown).toHaveTextContent('A newer reason.');
    expect(shown).toHaveTextContent('Do 3 newer things');
    expect(shown).not.toHaveTextContent('standing.newer');
  });

  it('shows only the next step when that is all there is', () => {
    expect(card({ nextStep: 'The captain works on it' })).toHaveTextContent(/^Next step: The captain works on it$/);
  });

  it('renders server text as plain text', () => {
    const shown = card({ reason: '<b>bold</b> [link](https://example.com)', nextStep: '**now**', command: 'armada mission restart msn_2 --stage-budget <minutes>' });
    expect(shown).toHaveTextContent('<b>bold</b> [link](https://example.com)');
    expect(shown).toHaveTextContent('**now**');
    expect(shown).toHaveTextContent('--stage-budget <minutes>');
    expect(shown!.querySelector('b, a')).toBeNull();
  });

  it('shows nothing when the blocker card already gives the reason and the next step', () => {
    expect(card({ reason: 'No captain.', nextStep: 'Add a captain.' }, { summary: 'No captain.', advice: [{ text: 'Add a captain.' }] as never })).toBeNull();
  });

  it('keeps a command that the blocker card does not have', () => {
    expect(card({ reason: 'No captain.', nextStep: 'Add a captain.', command: 'armada inbox' }, { summary: 'No captain.', advice: [{ text: 'Add a captain.' }] as never }))
      .toHaveTextContent(/^Command: armada inbox$/);
  });

  it.each([null, undefined])('shows nothing when standing is %s', (standing) => {
    expect(card(standing)).toBeNull();
  });
});
