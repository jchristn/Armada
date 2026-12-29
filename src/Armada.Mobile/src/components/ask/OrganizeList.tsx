import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { FlatList, I18nManager, StyleSheet, View, useWindowDimensions } from 'react-native';
import { Gesture, GestureDetector } from 'react-native-gesture-handler';
import Animated, { useAnimatedStyle, useSharedValue, withTiming } from 'react-native-reanimated';
import { findConversation, findFolder, planDrop, type DragItem } from '@dashboard/lib/conversationFolders';
import type { ConversationFolders } from '../../ask/useConversationList';
import { useLocale } from '../../i18n/LocaleContext';
import { useReducedMotion } from '../../lib/accessibility';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, radius, spacing, typography } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { folderMoves, threadMoves, type FolderDialog } from './FolderDialogs';
import { itemAt, organizeRows, placeAt, type DropPlace, type OrganizeRow } from './organizeDrop';
import { GRIP_WIDTH, OrganizeRowView } from './OrganizeRowView';

/** How long a closed folder is hovered over before it opens for the drag. */
export const PEEK_MS = 600;
/** How near the top or bottom the list scrolls by itself, and how far at most in one frame. */
const EDGE = 56;
const MAX_SCROLL = 12;
const FRAME_MS = 16;

interface Drag {
  item: DragItem;
  place: DropPlace | null;
  refused: boolean;
}

/**
 * The conversation list for rearranging it: every row has a grip, and dragging by it moves the row as on the dashboard.
 * It is a mode of its own, because in the list a swipe pins or deletes and a long press opens the actions. One gesture
 * covers the edge with the grips, so a row that scrolls out of sight does not end its own drag. Rows have one height,
 * which grows with the text size, so the place under the finger follows from the scroll position alone.
 */
export function OrganizeList({ folders, onDialog }: { folders: ConversationFolders; onDialog: (dialog: FolderDialog) => void }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const { fontScale } = useWindowDimensions();
  const reduceMotion = useReducedMotion();
  const rowHeight = Math.round(Math.max(MIN_TOUCH, typography.label.lineHeight * fontScale + spacing.lg));
  const rows = useMemo(() => organizeRows(folders.list, folders.peek), [folders.list, folders.peek]);
  const [drag, setDrag] = useState<Drag | null>(null);
  const listRef = useRef<FlatList<OrganizeRow> | null>(null);
  const top = useSharedValue(0);
  const lift = useSharedValue(1);
  const floating = useAnimatedStyle(() => ({ transform: [{ translateY: top.get() }, { scale: lift.get() }] }));

  // What the gesture reads while it runs; the rows can change under it.
  const now = useRef({ rows, folders, rowHeight });
  useLayoutEffect(() => { now.current = { rows, folders, rowHeight }; }, [rows, folders, rowHeight]);
  const scroll = useRef({ offset: 0, viewport: 0 });
  const running = useRef<{ item: DragItem; y: number; place: DropPlace | null; ticker: ReturnType<typeof setInterval>; hover: { id: string; timer: ReturnType<typeof setTimeout> } | null } | null>(null);

  /** The place under the finger, also after the list scrolled or opened a folder below it. */
  const aim = useCallback(() => {
    const active = running.current;
    if (!active) return;
    const { rows: shown, folders: { list, peek, setPeek }, rowHeight: height } = now.current;
    const place = placeAt(shown, active.y + scroll.current.offset, height, active.item, list);
    const plan = place ? planDrop(list, active.item, place.target) : null;
    active.place = place;
    const refused = !!plan?.refused && plan.refused !== 'nothing';
    const seen = plan?.move || refused ? place : null;
    setDrag((before) => (before && before.refused === refused && JSON.stringify(before.place) === JSON.stringify(seen) ? before : { item: active.item, place: seen, refused }));

    const over = place?.target.kind === 'into' ? findFolder(list.folders, place.target.folderId) : null;
    const closed = over?.collapsed && !peek.has(over.id) && !(active.item.kind === 'folder' && active.item.id === over.id) ? over.id : null;
    if (active.hover?.id === closed) return;
    if (active.hover) clearTimeout(active.hover.timer);
    active.hover = closed ? { id: closed, timer: setTimeout(() => setPeek(closed), PEEK_MS) } : null;
  }, []);
  // Rows that changed under a finger that is held still.
  useEffect(() => { aim(); }, [rows, aim]);

  const scrollAtEdge = useCallback(() => {
    const active = running.current;
    if (!active) return;
    const { offset, viewport } = scroll.current;
    const near = active.y < EDGE ? active.y - EDGE : active.y > viewport - EDGE ? active.y - (viewport - EDGE) : 0;
    const speed = Math.max(-MAX_SCROLL, Math.min(MAX_SCROLL, (near / EDGE) * MAX_SCROLL));
    const most = Math.max(0, now.current.rows.length * now.current.rowHeight + EDGE - viewport);
    const next = Math.max(0, Math.min(most, offset + speed));
    if (viewport === 0 || next === offset) return;
    scroll.current.offset = next;
    listRef.current?.scrollToOffset({ offset: next, animated: false });
    aim();
  }, [aim]);

  const finish = useCallback((drop: boolean) => {
    const active = running.current;
    if (!active) return;
    running.current = null;
    clearInterval(active.ticker);
    if (active.hover) clearTimeout(active.hover.timer);
    setDrag(null);
    const { folders: { place, setPeek } } = now.current;
    if (drop && active.place) void place(active.item, active.place.target, true);
    setPeek(null);
  }, []);
  useEffect(() => () => finish(false), [finish]);

  const moveTo = useCallback((y: number) => {
    if (!running.current) return;
    running.current.y = y;
    // Above the finger, or below it at the top of the list, so it does not cover the mark of the place.
    const { rowHeight: height } = now.current;
    top.set(y < height * 1.5 ? y + height / 2 : y - height * 1.5);
    aim();
  }, [aim, top]);

  const start = useCallback((from: number, y: number) => {
    const item = itemAt(now.current.rows, from + scroll.current.offset, now.current.rowHeight);
    if (!item) return;
    running.current = { item, y, place: null, ticker: setInterval(scrollAtEdge, FRAME_MS), hover: null };
    setDrag({ item, place: null, refused: false });
    lift.set(reduceMotion ? 1 : withTiming(1.03, { duration: 120 }));
    moveTo(y);
  }, [lift, moveTo, reduceMotion, scrollAtEdge]);

  /* eslint-disable react-hooks/refs -- the gesture calls these handlers when it runs, not during render */
  const pan = useMemo(() => Gesture.Pan()
    .runOnJS(true)
    .withTestId('ask-organize-pan')
    .minDistance(2)
    .hitSlop(I18nManager.isRTL ? { left: 0, width: GRIP_WIDTH } : { right: 0, width: GRIP_WIDTH })
    .onStart((event) => start(event.y - event.translationY, event.y))
    .onUpdate((event) => moveTo(event.y))
    .onEnd((_event, success) => finish(success))
    .onFinalize(() => finish(false)), [start, moveTo, finish]);
  /* eslint-enable react-hooks/refs */

  const { list } = folders;
  const title = !drag ? '' : drag.item.kind === 'folder' ? findFolder(list.folders, drag.item.id)?.name : findConversation(list, drag.item.ids[0])?.title || t('New conversation');
  const isDragged = (row: OrganizeRow) => !!drag && (row.kind === 'folder' ? drag.item.kind === 'folder' && drag.item.id === row.folder.id : row.kind === 'conversation' && drag.item.kind === 'conversations' && drag.item.ids.includes(row.conversation.id));

  return (
    <GestureDetector gesture={pan}>
      <View style={styles.fill} collapsable={false} onLayout={(event) => { scroll.current.viewport = event.nativeEvent.layout.height; }} testID="ask-organize-list">
        <FlatList
          ref={listRef}
          data={rows}
          keyExtractor={(row) => row.key}
          getItemLayout={(_data, index) => ({ length: rowHeight, offset: rowHeight * index, index })}
          onScroll={(event) => { scroll.current.offset = event.nativeEvent.contentOffset.y; }}
          scrollEventThrottle={FRAME_MS}
          scrollEnabled={!drag}
          contentContainerStyle={styles.content}
          renderItem={({ item: row, index }) => (
            <OrganizeRowView
              row={row}
              height={rowHeight}
              dragged={isDragged(row)}
              mark={drag?.place?.mark.index === index ? drag.place.mark : null}
              refused={!!drag?.refused}
              moves={row.kind === 'folder' ? folderMoves(folders, row.folder, onDialog) : row.kind === 'conversation' ? threadMoves(folders, row.conversation, onDialog) : null}
              readingMore={row.kind === 'more' && folders.readingMore === (row.folderId ?? '')}
              onToggle={folders.toggle}
              onLoadMore={folders.loadMore}
            />
          )}
        />
        {drag ? (
          <Animated.View
            pointerEvents="none"
            importantForAccessibility="no-hide-descendants"
            accessibilityElementsHidden
            testID="ask-organize-floating"
            style={[styles.floating, { height: rowHeight, backgroundColor: colors.surfaceRaised, borderColor: drag.refused ? colors.danger : colors.primary }, floating]}
          >
            <AppText variant="label" numberOfLines={1}>{title}</AppText>
          </Animated.View>
        ) : null}
      </View>
    </GestureDetector>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1, overflow: 'hidden' },
  // Room below the last row, to drop there and to scroll it clear of the edge.
  content: { paddingBottom: EDGE },
  floating: {
    position: 'absolute', top: 0, start: spacing.sm, end: spacing.sm, justifyContent: 'center', paddingHorizontal: spacing.md, borderWidth: 1, borderRadius: radius.md,
    shadowColor: '#000', shadowOpacity: 0.2, shadowRadius: 8, shadowOffset: { width: 0, height: 2 }, elevation: 6,
  },
});
