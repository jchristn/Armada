import type { ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { SETTINGS_PART_PARAM } from '@dashboard/lib/settingsLayout';
import { HubTabBar, useHubTab } from '../../components/app/HubTabs';

/** One section of a Settings tab: its key in `?part=`, its label, and what it shows. */
export interface SettingsSectionDef {
  key: string;
  label: string;
  /** Role-gated sections are not listed and cannot be opened by URL. */
  hidden?: boolean;
  render: () => ReactNode;
}

/**
 * The sections of one Settings tab (lib/settingsLayout on the dashboard), chosen in `?part=` like the dashboard's
 * section links. A phone shows one at a time under a segmented control (the dashboard stacks them on one page); a tab
 * with one visible section shows it without the control.
 */
export function SettingsSections({ sections, label, testID }: { sections: SettingsSectionDef[]; label: string; testID: string }) {
  const visible = sections.filter((section) => !section.hidden);
  const keys = visible.map((section) => section.key);
  const [active, setActive] = useHubTab(keys, keys[0] ?? '', SETTINGS_PART_PARAM);
  const section = visible.find((candidate) => candidate.key === active) ?? visible[0];
  // One tree whether or not the control shows, so a section that appears later (roles read late) does not reload the open one.
  return (
    <View style={styles.fill}>
      {visible.length > 1 && <HubTabBar tabs={visible} active={active} onChange={setActive} label={label} testID={testID} />}
      <View style={styles.fill} key={active}>{section?.render()}</View>
    </View>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
});
