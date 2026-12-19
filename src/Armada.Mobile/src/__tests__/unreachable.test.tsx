import { act, render } from '@testing-library/react-native';
import { getHealth } from 'armada-ai-client';
import { LocaleProvider } from '../i18n/LocaleContext';
import { UnreachableScreen } from '../screens/LockScreens';
import { ThemeProvider } from '../theme/ThemeContext';

const mockRetry = jest.fn(() => Promise.resolve());

jest.mock('armada-ai-client', () => ({ ...jest.requireActual('armada-ai-client'), getHealth: jest.fn() }));
jest.mock('../auth/AuthContext', () => ({ useAuth: () => ({ retry: mockRetry, activeProfile: { url: 'https://admiral.example' } }) }));
jest.mock('../components/app/useSignOut', () => ({ useSignOut: () => ({ signOut: jest.fn(), signOutSheet: null }) }));

describe('UnreachableScreen', () => {
  it('goes on by itself once the server answers again', async () => {
    jest.useFakeTimers();
    const health = getHealth as jest.Mock;
    health.mockRejectedValueOnce(new TypeError('Network request failed')).mockResolvedValue({ Status: 'healthy' });
    await render(<LocaleProvider serverUrl={null}><ThemeProvider><UnreachableScreen /></ThemeProvider></LocaleProvider>);
    await act(async () => { await jest.advanceTimersByTimeAsync(5_000); });
    expect(mockRetry).not.toHaveBeenCalled();
    await act(async () => { await jest.advanceTimersByTimeAsync(5_000); });
    expect(mockRetry).toHaveBeenCalledTimes(1);
    jest.useRealTimers();
  });
});
