/**
 * The phone's web build (scripts/mobile/build-web-for-screenshots.sh) runs on react-native-web 0.21, which has no
 * useAnimatedValue. The shared modal frame must not call it, or every screen fails to load in the web build.
 */
import { render, screen } from '@testing-library/react-native';
import { Text } from 'react-native';
import { BottomSheet } from '../components/ui';
import { ThemeProvider } from '../theme/ThemeContext';

jest.mock('expo-router', () => ({ useRouter: () => ({ push: jest.fn() }) }));
jest.mock('react-native', () => {
  const actual = jest.requireActual('react-native');
  const web = Object.create(actual);
  Object.defineProperty(web, 'useAnimatedValue', { value: undefined });
  return web;
});

describe('ModalOverlay on react-native-web', () => {
  it('opens a sheet without useAnimatedValue', async () => {
    await render(
      <ThemeProvider>
        <BottomSheet open title="Sheet" onClose={() => undefined} closeLabel="Close">
          <Text>Inside</Text>
        </BottomSheet>
      </ThemeProvider>,
    );
    expect(screen.getByText('Inside')).toBeTruthy();
  });
});
