import { fireEvent, screen } from '@testing-library/react-native';
import { ScrollView } from 'react-native';
import { TabStrip } from '../components/ui/TabStrip';
import { renderWithProviders } from '../test/render';

describe('TabStrip', () => {
  it('brings the tab a link opened into view once it is measured', async () => {
    const scrollTo = jest.spyOn(ScrollView.prototype as unknown as { scrollTo: (to: object) => void }, 'scrollTo').mockImplementation(() => undefined);
    await renderWithProviders(<TabStrip label="Sections" value="guards" onChange={jest.fn()} options={[{ value: 'server', label: 'Server', testID: 'tab-server' }, { value: 'guards', label: 'Guards', testID: 'tab-guards' }]} />);
    await fireEvent(screen.getByTestId('tab-server'), 'layout', { nativeEvent: { layout: { x: 0, y: 0, width: 80, height: 40 } } });
    expect(scrollTo).not.toHaveBeenCalled();
    await fireEvent(screen.getByTestId('tab-guards'), 'layout', { nativeEvent: { layout: { x: 600, y: 0, width: 80, height: 40 } } });
    expect(scrollTo).toHaveBeenCalledWith(expect.objectContaining({ animated: false }));
  });
});
