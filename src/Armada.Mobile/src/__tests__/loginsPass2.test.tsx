/**
 * UX pass 2 (ML-15) on mobile: the Logins summary built from the shared helper, the dismissible action error banner,
 * the still busy indicator under Reduce Motion, and the shared reason keys the screens now use.
 */

import { fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import type { ReactNode } from 'react';
import { AccessibilityInfo } from 'react-native';
import type { RuntimeLogin } from '@dashboard/types/models';
import { selectionReasonKey } from '@dashboard/lib/usageSelection';
import { Banner, Button } from '../components/ui';
import { loginsSummaryOf } from '../screens/captains/logins/LoginsSummary';
import { LOGIN_REASON_KEY_LIST, reasonKey } from '../screens/captains/logins/loginsMobile';
import { ThemeProvider } from '../theme/ThemeContext';

const info = AccessibilityInfo as jest.Mocked<typeof AccessibilityInfo>;

function Themed({ children }: { children: ReactNode }) {
  return <ThemeProvider>{children}</ThemeProvider>;
}

function login(over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id: 'rlg_1', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: 'personal@example.com', status: 'SignedIn', active: true, createdUtc: '', lastUpdateUtc: '', ...over,
  };
}

beforeEach(() => {
  jest.clearAllMocks();
  info.isReduceMotionEnabled.mockResolvedValue(false);
  info.isScreenReaderEnabled.mockResolvedValue(false);
});

describe('Logins summary', () => {
  it('finds the login closest to its weekly limit and the one that needs attention first', () => {
    const usage = (weekly: number) => ({ fiveHourUsedPercent: 10, weeklyUsedPercent: weekly, status: 'Ok' as const, snapshotCount: 1 });
    const summary = loginsSummaryOf([
      login({ id: 'a', accountEmail: 'a@example.com', usage: usage(30) }),
      login({ id: 'b', accountEmail: 'b@example.com', usage: usage(95) }),
      login({ id: 'c', accountEmail: 'c@example.com', status: 'SignedOut' }),
    ]);
    expect(summary.signedIn).toBe(2);
    expect(summary.closestWeekly?.login.id).toBe('b');
    expect(summary.closestWeekly?.leftPercent).toBe(5);
    expect(summary.attention[0].login.id).toBe('c');
  });
});

describe('UI kit', () => {
  it('a dismissible banner closes with its labelled button', async () => {
    const onDismiss = jest.fn();
    await render(<Themed><Banner tone="danger" title="Verify failed." onDismiss={onDismiss} dismissLabel="Dismiss" testID="err" /></Themed>);
    fireEvent.press(screen.getByLabelText('Dismiss'));
    expect(onDismiss).toHaveBeenCalled();
  });

  it('shows a still indicator instead of a spinner under Reduce Motion', async () => {
    info.isReduceMotionEnabled.mockResolvedValue(true);
    await render(<Themed><Button label="Verifying..." busy onPress={() => undefined} testID="b" /></Themed>);
    await waitFor(() => expect(JSON.stringify(screen.toJSON())).not.toContain('"ActivityIndicator"'));
    expect(screen.getByTestId('b').props.accessibilityState).toMatchObject({ busy: true });
  });

  it('keeps the spinner when motion is allowed', async () => {
    await render(<Themed><Button label="Verifying..." busy onPress={() => undefined} testID="b" /></Themed>);
    expect(JSON.stringify(screen.toJSON())).toContain('"ActivityIndicator"');
  });
});

describe('shared helpers', () => {
  it('uses the shared reason keys', () => {
    expect(reasonKey('LoginInactive')).toBe(selectionReasonKey('LoginInactive'));
    expect(LOGIN_REASON_KEY_LIST).toContain('usageSelection.reason.loginSignedOut');
  });
});
