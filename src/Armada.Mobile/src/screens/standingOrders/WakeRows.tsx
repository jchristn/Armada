import { useRouter, type Href } from 'expo-router';
import type { Wake } from 'armada-ai-client/types/models';
import { foldQuiet, wakeWord } from '@dashboard/lib/executiveRecords';
import { WAKE_SOURCE_TEXT } from '@dashboard/lib/standingOrders';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Disclosure } from '../../components/ui/Disclosure';
import { View } from 'react-native';
import { useLocale } from '../../i18n/LocaleContext';
import { wakePath } from '../../navigation/hubLinks';

/** One wake: what came of it, why it started, and when. */
export function WakeRow({ wake }: { wake: Wake }) {
  const { t, formatRelativeTime } = useLocale();
  const router = useRouter();
  const word = wakeWord(wake);
  return (
    <ResourceRow
      title={wake.condition || wake.summary || t(word.text)}
      subtitle={t(WAKE_SOURCE_TEXT[wake.source] ?? wake.source)}
      badge={{ label: t(word.text), tone: word.tone }}
      meta={formatRelativeTime(wake.startedUtc ?? wake.dueUtc)}
      onPress={() => router.push(wakePath(wake.id) as Href)}
      testID={`wake-${wake.id}`}
    />
  );
}

/** Wakes, newest first. Quiet ones that follow each other are one line that opens, so a calm night shows without crowding out the rest. */
export function WakeRows({ wakes, emptyText }: { wakes: Wake[]; emptyText: string }) {
  const { t, formatRelativeTime } = useLocale();
  if (wakes.length === 0) return <AppText muted style={resourceStyles.panel}>{emptyText}</AppText>;
  return (
    <>
      {foldQuiet(wakes).map((run) => (run.wake
        ? <WakeRow key={run.key} wake={run.wake} />
        : (
          <View key={run.key} style={resourceStyles.pad}>
            <Disclosure
              title={t('{{count}} quiet wakes, nothing to do. The first was {{when}}.', { count: run.quiet!.length, when: formatRelativeTime(run.quiet![run.quiet!.length - 1].startedUtc ?? run.quiet![run.quiet!.length - 1].dueUtc) })}
              testID={`wakes-${run.key}`}
            >
              {run.quiet!.map((wake) => <WakeRow key={wake.id} wake={wake} />)}
            </Disclosure>
          </View>
        )))}
    </>
  );
}
