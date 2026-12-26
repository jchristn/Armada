import { describe, expect, it } from 'vitest';
import { render, screen } from '@testing-library/react';
import LanguageSelector from './LanguageSelector';
import { LocaleProvider } from '../../context/LocaleContext';
import { DEFAULT_LOCALES } from '../../i18n/runtime';

describe('LanguageSelector', () => {
  it('lists every language by its native name alone', () => {
    render(<LocaleProvider><LanguageSelector /></LocaleProvider>);
    const options = screen.getAllByRole('option').map((o) => o.textContent);
    expect(options).toEqual(DEFAULT_LOCALES.map((meta) => meta.nativeLabel));
    expect(options).toContain('Deutsch');
  });
});
