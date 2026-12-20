import { Stack, useFocusEffect, useRouter, type Href } from 'expo-router';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Linking, Modal, Pressable, StyleSheet, View, type LayoutChangeEvent } from 'react-native';
import { GestureHandlerRootView } from 'react-native-gesture-handler';
import { SafeAreaView } from 'react-native-safe-area-context';
import type { Conversation, TrackedWork, CaptainToolAccessResult } from 'armada-ai-client/types/models';
import { jobTitle } from '@dashboard/lib/employees';
import { readinessNote } from '@dashboard/lib/turnReadiness';
import { useTurnReadiness } from '@dashboard/lib/useTurnReadiness';
import { askCaptainAccess, instructionsDocUrl } from '@dashboard/lib/askCaptain';
import { randomGreeting } from '@dashboard/lib/askGreetings';
import { workRoute } from '@dashboard/lib/askWork';
import { fallbackReasonText } from '@dashboard/lib/cliPermissions';
import { runLocalCommand, type AskCommandOutcome, type AskLocalCommand } from '@dashboard/lib/askCommands';
import { useAuth } from '../auth/AuthContext';
import { useAsk } from '../ask/AskContext';
import { useAskConversation } from '../ask/useAskConversation';
import { ExecutiveSheet } from '../components/executives/ExecutiveSheet';
import { NotEncryptedIndicator, useNotEncrypted } from '../components/app/NotEncryptedIndicator';
import { Composer, type ComposerHandle } from '../components/ask/Composer';
import { CaptainMenu } from '../components/ask/CaptainMenu';
import { ConversationOptionsSheet, captainLabel } from '../components/ask/ConversationOptionsSheet';
import { DeleteConversationDialog } from '../components/ask/DeleteConversationDialog';
import { MessageList, type MessageListHandle } from '../components/ask/MessageList';
import { ThreadList } from '../components/ask/ThreadList';
import { WorkStrip } from '../components/ask/WorkStrip';
import { AppText, Banner, BottomSheet, Button, ErrorState, Icon, IconButton, KeyboardAvoidingPane, LoadingState, SplitView, StatusBadge, TextField } from '../components/ui';
import { useLocale } from '../i18n/LocaleContext';
import { useLayout } from '../navigation/useLayout';
import { titleIsCramped, webTitleStyle } from '../navigation/webTitle';
import { useTheme } from '../theme/ThemeContext';
import { spacing } from '../theme/typography';
import { useModalBack } from '../components/ui/useModalBack';
import { focusElement, useReducedMotion } from '../lib/accessibility';
import { MODAL_ORIENTATIONS } from '../components/ui/modalOrientations';

/** The last conversation reopens once per app session. */
let restoredLastThread = false;

/** True the first time it is called in an app session (the bare /executives route then reopens the last conversation). */
function claimLastThreadRestore(): boolean {
  if (restoredLastThread) return false;
  restoredLastThread = true;
  return true;
}

/** Test hook: forget that the last conversation was restored. */
export function resetAskSessionForTests(): void {
  restoredLastThread = false;
}

const HIGHLIGHT_MS = 2000;

/**
 * Talking to an executive (the dashboard's Executives page): the executive's conversations and the open one, with a bar
 * that says whom the person talks to and switches to another executive. Phones show the
 * conversation with the list one tap away (a full-screen sheet); tablets show both side by side. Conversations
 * stream captain replies, show approval cards for state-changing actions and CLI permission cards, and follow the
 * work they start with live cards and milestone messages, all from owner-scoped `ask.*` socket events.
 */
export function AskScreen({ routeConversationId, routeExecutiveId = null, prefill = null }: { routeConversationId: string | null; routeExecutiveId?: string | null; prefill?: string | null }) {
  const { t, formatDateTime } = useLocale();
  const { colors } = useTheme();
  // Sidebar navigation (no header bell) vs. list and conversation side by side (pane width).
  const { isTablet, split, contentWidth } = useLayout();
  const reduceMotion = useReducedMotion();
  const router = useRouter();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const notEncrypted = useNotEncrypted();
  const ask = useAsk();
  const {
    executive, executiveLoaded, selectExecutive, showExecutive, sharedList, setSharedList, captains, captainsLoaded, captainNames, draftCaptainId, setDraftCaptainId, quickActions, showThinking, setShowThinking, loadCaptainTools,
    threads, listLoading, listError, search, setSearch, includeArchived, setIncludeArchived, listHasMore, loadMoreThreads,
    reloadThreads, activity, setOpenConversationId, lastConversationId, lastThreadLoaded, updateThread, changeCliPolicy, summarize, deleteThread,
  } = ask;

  const [conversationId, setConversationId] = useState<string | null>(routeConversationId);
  const [listOpen, setListOpen] = useState(false);
  // Android back in the list's search closes the keyboard first, then the list.
  const onListBack = useModalBack(useCallback(() => setListOpen(false), []));
  const [optionsOpen, setOptionsOpen] = useState(false);
  const [executivesOpen, setExecutivesOpen] = useState(false);
  const [captainMenuOpen, setCaptainMenuOpen] = useState(false);
  // Where the captain bar ends: the dropdown hangs from it, over the transcript.
  const [captainBarBottom, setCaptainBarBottom] = useState(0);
  const captainBarRef = useRef<View | null>(null);
  const [renameOpen, setRenameOpen] = useState(false);
  const [renameValue, setRenameValue] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<Conversation | null>(null);
  const [highlightedWorkId, setHighlightedWorkId] = useState<string | null>(null);
  const [toolsFor, setToolsFor] = useState<{ captainId: string; tools: CaptainToolAccessResult | null } | null>(null);
  const [greeting] = useState(() => randomGreeting());
  const messageListRef = useRef<MessageListHandle>(null);
  const composerRef = useRef<ComposerHandle>(null);
  // Each saved conversation keeps its own unsent draft; a new conversation always starts empty.
  const draftsRef = useRef<Record<string, string>>({});
  const shownThreadRef = useRef<string | null>(conversationId);
  const createdThreadRef = useRef<string | null>(null);

  // A deep link to a conversation (or a new route param) opens it.
  const [seenRoute, setSeenRoute] = useState(routeConversationId);
  if (routeConversationId !== seenRoute) {
    setSeenRoute(routeConversationId);
    if (routeConversationId) setConversationId(routeConversationId);
  }

  // /executives?executive= names whom to talk to: a new conversation with it, unless it is the one on screen already.
  useEffect(() => { if (routeExecutiveId) showExecutive(routeExecutiveId); }, [routeExecutiveId, showExecutive]);
  const [seenExecutive, setSeenExecutive] = useState<string | null>(null);
  if (routeExecutiveId && routeExecutiveId !== seenExecutive) {
    setSeenExecutive(routeExecutiveId);
    if (conversationId !== null) setConversationId(null);
  }

  // A prefilled /executives (?prompt=) starts a new conversation with the text in the composer (applied below, once the
  // composer shows the new conversation). A prefilled /conversations/:id (Plan This on a backlog item) puts the text in
  // that conversation's composer.
  const [seenPrefill, setSeenPrefill] = useState<string | null>(null);
  const appliedPrefillRef = useRef<string | null>(null);
  if (prefill && prefill !== seenPrefill) {
    setSeenPrefill(prefill);
    if (conversationId !== null && !routeConversationId) setConversationId(null);
  }

  // The bare /executives route reopens the last conversation once per app session (not when it carries a prompt or an executive).
  if (!routeConversationId && !routeExecutiveId && !prefill && lastThreadLoaded && claimLastThreadRestore() && lastConversationId && conversationId === null) {
    setConversationId(lastConversationId);
  }

  // The conversation on screen (unread stays zero, approval toasts skip it). Both /executives and /conversations/:conversationId can be in
  // the stack at once, so only the focused one registers.
  useFocusEffect(useCallback(() => {
    setOpenConversationId(conversationId);
    return () => setOpenConversationId(null);
  }, [conversationId, setOpenConversationId]));

  const onCreated = useCallback((id: string) => { createdThreadRef.current = id; setConversationId(id); }, []);
  const conversation = useAskConversation({ conversationId, onCreated });
  const { conv } = conversation;
  const thread = conv.thread;
  // An open conversation decides whom the bar shows.
  const threadExecutiveId = thread?.employeeId ?? null;
  useEffect(() => { if (threadExecutiveId) showExecutive(threadExecutiveId); }, [threadExecutiveId, showExecutive]);
  // A conversation that another person shared in this office: both write in it, and only that person changes it.
  const me = user?.user?.id ?? null;
  const guest = !!thread?.userId && !!me && thread.userId !== me;
  const frozen = executive?.status === 'Frozen';
  const executiveText = executive ? [executive.name, jobTitle(executive)].filter(Boolean).join(', ') : executiveLoaded ? t('None') : t('Loading...');
  const activeCaptainId = thread ? (thread.captainId ?? '') : draftCaptainId;
  const activeCaptain = captains.find((c) => c.id === activeCaptainId) ?? null;

  // Whether the captain can reach Armada over MCP (it cannot propose actions otherwise).
  useEffect(() => {
    if (!activeCaptainId) return undefined;
    let active = true;
    void loadCaptainTools(activeCaptainId).then((result) => { if (active) setToolsFor({ captainId: activeCaptainId, tools: result }); });
    return () => { active = false; };
  }, [activeCaptainId, loadCaptainTools]);
  const tools = toolsFor && toolsFor.captainId === activeCaptainId ? toolsFor.tools : null;

  // Switching conversations swaps the composer draft; a new conversation starts empty and focused. The conversation a
  // send or quick action just created keeps the composer as it is.
  useEffect(() => {
    const previous = shownThreadRef.current;
    if (previous === conversationId) return;
    shownThreadRef.current = conversationId;
    if (conversationId && conversationId === createdThreadRef.current) { createdThreadRef.current = null; return; }
    if (previous) draftsRef.current[previous] = composerRef.current?.getText() ?? '';
    composerRef.current?.reset({ text: conversationId ? draftsRef.current[conversationId] ?? '' : '', focus: conversationId === null });
  }, [conversationId]);

  // Runs after the effect above, so the prompt replaces the cleared draft of the new conversation.
  useEffect(() => {
    if (!seenPrefill || conversationId !== (routeConversationId || null) || appliedPrefillRef.current === seenPrefill) return;
    appliedPrefillRef.current = seenPrefill;
    composerRef.current?.reset({ text: seenPrefill, focus: true });
  }, [conversationId, routeConversationId, seenPrefill]);

  const { mcpMissing, ungated } = askCaptainAccess(activeCaptainId, tools);
  const readiness = readinessNote(t, useTurnReadiness(thread?.employeeId ?? executive?.id, activeCaptainId, conv.waitDetail), executive?.name, formatDateTime);
  // The captain cannot change mid-turn, so the dropdown closes when a turn starts.
  const captainMenuShown = captainMenuOpen && !conv.turnActive;

  async function applyUpdate(target: Conversation, patch: Parameters<typeof updateThread>[1]) {
    const merged = await updateThread(target, patch);
    if (merged && merged.id === conv.conversationId) conversation.applyThread(merged);
    return merged;
  }

  const threadActions = {
    onRename: (th: Conversation, title: string) => { void applyUpdate(th, { title }); },
    onTogglePin: (th: Conversation) => { void applyUpdate(th, { pinned: !th.pinned }); },
    onSummarize: (th: Conversation) => { void summarize(th); },
    onToggleArchive: (th: Conversation) => { void applyUpdate(th, { archived: !th.archived }); },
    onDelete: (th: Conversation) => setDeleteTarget(th),
  };

  function changeCaptain(captainId: string) {
    if (thread) void applyUpdate(thread, { captainId: captainId || null });
    else setDraftCaptainId(captainId);
  }

  const closeCaptainMenu = useCallback(() => {
    setCaptainMenuOpen(false);
    focusElement(captainBarRef);
  }, []);

  function selectThread(th: Conversation) {
    setListOpen(false);
    setConversationId(th.id);
  }

  /** Talk to another executive, in a new conversation. */
  function changeExecutive(next: NonNullable<typeof executive>) {
    if (next.id === executive?.id) return;
    selectExecutive(next);
    if (conversationId !== null) setConversationId(null);
  }

  /** Start a new conversation (New, /new, /clear): the composer is cleared and focused. */
  function newConversation(keepCaptain = false) {
    setListOpen(false);
    if (keepCaptain && thread?.captainId) setDraftCaptainId(thread.captainId);
    if (conversationId === null) composerRef.current?.reset({ focus: true });
    else setConversationId(null);
  }

  function localCommand(command: AskLocalCommand, args: string): Promise<AskCommandOutcome> {
    return runLocalCommand(command, args, {
      hasThread: !!thread,
      archived: !!thread?.archived,
      turnActive: conv.turnActive,
      captains,
      showThinking,
      newConversation: () => newConversation(true),
      openHelp: () => composerRef.current?.reset({ text: '/', focus: true }),
      summarize: () => (thread ? summarize(thread) : undefined),
      rename: (title) => (thread ? applyUpdate(thread, { title }) : undefined),
      archive: () => (thread ? applyUpdate(thread, { archived: true }) : undefined),
      setCaptain: (captainId) => { setCaptainMenuOpen(false); changeCaptain(captainId); },
      openCaptainPicker: () => setCaptainMenuOpen(true),
      setShowThinking,
    });
  }

  async function deleteConversation(target: Conversation) {
    if (await deleteThread(target) && target.id === conv.conversationId) setConversationId(null);
  }

  function commitRename() {
    setRenameOpen(false);
    const next = renameValue.trim();
    if (thread && next && next !== thread.title) void applyUpdate(thread, { title: next });
  }

  function selectWork(work: TrackedWork) {
    if (messageListRef.current?.scrollToWork(work.id)) {
      setHighlightedWorkId(work.id);
      setTimeout(() => setHighlightedWorkId((current) => (current === work.id ? null : current)), HIGHLIGHT_MS);
      return;
    }
    router.push(workRoute(work.entityType, work.entityId) as Href);
  }

  const emptyState = thread ? (
    <View style={styles.empty}><AppText muted>{t('Send the first message to begin.')}</AppText></View>
  ) : (
    <View style={styles.empty} testID="ask-empty">
      <AppText variant="title" accessibilityRole="header" style={styles.center}>{t(greeting)}</AppText>
      <AppText muted style={styles.center}>
        {activeCaptain || executive
          ? t('{{name}} answers questions about your fleet. Type one, or start work with a quick action.', { name: executive?.name ?? activeCaptain?.name ?? '' })
          : t('Ask anything about your fleet, or start work with a quick action.')}
      </AppText>
      <View style={styles.quickRow}>
        {quickActions.map((action) => (
          <Button
            key={action.name}
            label={action.command || `/${action.name}`}
            variant="secondary"
            accessibilityHint={action.description ? t(action.description) : undefined}
            onPress={() => composerRef.current?.choose(action)}
            testID={`ask-empty-${action.name}`}
            style={styles.quickButton}
          />
        ))}
      </View>
    </View>
  );

  const conversationPane = (
    // Measures its own place in the window, so the composer clears the keyboard in a split pane and in landscape.
    <KeyboardAvoidingPane testID="ask-conversation-pane">
      {/* Everything above the composer shares what is left and clips: on a phone in landscape with the keyboard up
          (about 140 dp), the captain bar and banners alone used to push the composer under the keyboard. */}
      <View style={styles.aboveComposer} testID="ask-above-composer">
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={t('Executive: {{name}}. Change executive', { name: executiveText })}
        accessibilityValue={frozen ? { text: t('Frozen') } : undefined}
        onPress={() => setExecutivesOpen(true)}
        style={[styles.captainBar, { borderBottomColor: colors.border, backgroundColor: colors.surface }]}
        testID="executive-bar"
      >
        <Icon name="people-outline" size={18} color="textMuted" />
        <AppText variant="caption" muted>{t('Executive')}</AppText>
        <AppText variant="body" numberOfLines={2} style={styles.fill} testID="executive-bar-name">{executiveText}</AppText>
        {frozen ? <StatusBadge label={t('Frozen')} tone="warning" /> : null}
        <Icon name="chevron-down" size={16} color="textMuted" />
      </Pressable>
      <Pressable
        ref={captainBarRef}
        accessibilityRole="button"
        accessibilityLabel={t('Captain: {{name}}. Change captain', { name: activeCaptain ? captainLabel(activeCaptain) : t('Any free captain') })}
        accessibilityState={{ expanded: captainMenuShown, disabled: conv.turnActive }}
        disabled={conv.turnActive}
        onPress={() => (captainMenuShown ? closeCaptainMenu() : setCaptainMenuOpen(true))}
        onLayout={(event: LayoutChangeEvent) => setCaptainBarBottom(event.nativeEvent.layout.y + event.nativeEvent.layout.height)}
        style={[styles.captainBar, { borderBottomColor: colors.border, backgroundColor: colors.surface }]}
        testID="ask-captain-bar"
      >
        <Icon name="person-circle-outline" size={18} color="textMuted" />
        <AppText variant="caption" muted>{t('Captain')}</AppText>
        <AppText variant="body" numberOfLines={2} style={styles.fill} testID="ask-captain-bar-name">
          {activeCaptain ? captainLabel(activeCaptain) : t('Any free captain')}
        </AppText>
        <Icon name={captainMenuShown ? 'chevron-up' : 'chevron-down'} size={16} color="textMuted" />
      </Pressable>
      {ungated ? (
        <Banner tone="warning" title={t('Actions from this captain run without approval cards.')} message={t('This runtime uses its own Armada connection, so anything it does through Armada tools happens immediately.')} testID="ask-ungated-note" />
      ) : null}
      {thread?.cliPermission?.fallbackReason ? (
        <Banner tone="info" title={fallbackReasonText(t, thread.cliPermission.fallbackReason) ?? ''} testID="ask-cli-fallback-note" />
      ) : null}
      {readiness && !conv.waitDetail ? (
        <Pressable accessibilityRole={readiness.fix ? 'link' : 'text'} disabled={!readiness.fix} onPress={() => { if (readiness.fix) router.push(readiness.fix.to as Href); }} testID="ask-readiness">
          <Banner tone={readiness.stuck ? 'warning' : 'info'} title={readiness.text} message={readiness.fix?.label} />
        </Pressable>
      ) : null}
      {mcpMissing ? (
        <Pressable accessibilityRole="link" onPress={() => void Linking.openURL(instructionsDocUrl(activeCaptain?.runtime)).catch(() => undefined)}>
          <Banner tone="info" title={t('This captain is not connected to Armada over MCP, so it can answer but cannot propose actions. Quick actions still work.')} message={t('How to connect')} testID="ask-mcp-note" />
        </Pressable>
      ) : null}

      <WorkStrip work={conv.trackedWork} onSelect={selectWork} />

      {conversation.error ? (
        <View style={styles.fill}>
          <ErrorState title={conversation.error} retryLabel={conversationId ? t('Retry') : undefined} onRetry={conversationId ? conversation.reload : undefined} />
          <Button label={t('Start a new conversation')} variant="ghost" onPress={() => newConversation()} />
        </View>
      ) : conversation.loading && conv.messages.length === 0 ? (
        <LoadingState label={t('Loading conversation...')} />
      ) : (
        <MessageList
          ref={messageListRef}
          messages={conv.messages}
          me={me}
          proposals={conv.proposals}
          trackedWork={conv.trackedWork}
          snapshots={conv.snapshots}
          hasMore={conv.hasMore}
          loadingOlder={conversation.loadingOlder}
          onLoadOlder={() => void conversation.loadOlder()}
          streaming={conv.streaming}
          turnActive={conv.turnActive}
          queuedMessageIds={conv.queuedMessageIds}
          waitDetail={readiness && conv.waitDetail ? readiness.text : conv.waitDetail}
          waitingText={conversation.waitingText}
          captainName={activeCaptain?.name ?? null}
          speakerName={executive?.name ?? null}
          captainNames={captainNames}
          onProposalDecided={conversation.proposalDecided}
          highlightedWorkId={highlightedWorkId}
          emptyState={emptyState}
          turnError={conv.turnError}
          cliPermissions={conv.cliPermissions}
          onCliDecided={conversation.cliDecided}
          cliResolution={thread?.cliPermission ?? null}
        />
      )}

      {captainMenuShown ? (
        <>
          {/* Tapping anywhere else over the transcript closes the dropdown; screen readers close it from the bar. */}
          <Pressable
            style={[StyleSheet.absoluteFill, { top: captainBarBottom }]}
            onPress={closeCaptainMenu}
            accessible={false}
            importantForAccessibility="no"
            testID="ask-captain-menu-scrim"
          />
          <View style={[styles.captainDropdown, { top: captainBarBottom }]}>
            <CaptainMenu value={activeCaptainId} captains={captains} onSelect={changeCaptain} onClose={closeCaptainMenu} />
          </View>
        </>
      ) : null}
      </View>

      {guest ? <AppText muted style={[styles.guest, { borderTopColor: colors.border }]} testID="conversation-guest">{t('{{name}} shared this conversation with you. You can both write in it, and only {{name}} can change it.', { name: thread?.userName || thread?.userId })}</AppText> : null}
      <Composer
        guest={guest}
        ref={composerRef}
        quickActions={quickActions}
        turnActive={conv.turnActive}
        stopping={conversation.stopping}
        onStop={conversation.stop}
        onSend={(text) => { messageListRef.current?.scrollToBottom(); return conversation.send(text); }}
        onQuickAction={async (action, args) => {
          const ok = await conversation.runQuickAction(action, args);
          if (ok) messageListRef.current?.scrollToBottom();
          return ok;
        }}
        onLocalCommand={localCommand}
        actionBusy={conversation.actionBusy}
        onOpenImport={() => router.push('/vessels/import' as Href)}
        showThinking={showThinking}
        onShowThinkingChange={setShowThinking}
      />
    </KeyboardAvoidingPane>
  );

  const threadList = (
    <ThreadList
      threads={threads}
      selectedId={conversationId}
      activity={activity}
      loading={listLoading}
      error={listError}
      search={search}
      onSearchChange={setSearch}
      includeArchived={includeArchived}
      onIncludeArchivedChange={setIncludeArchived}
      sharedList={sharedList}
      onSharedListChange={setSharedList}
      hasMore={listHasMore}
      onLoadMore={loadMoreThreads}
      onRetry={reloadThreads}
      onSelect={selectThread}
      onNew={() => newConversation()}
      {...threadActions}
      onDelete={(th) => void deleteConversation(th)}
    />
  );

  // The mark of an http:// server stays in the header. Where that would leave the title less than half of it, the list moves
  // into the menu, whose button then carries the unread count.
  const marked = notEncrypted && !isTablet;
  const listInMenu = !split && !isTablet && titleIsCramped(contentWidth, marked ? 3 : 2);
  const headerButtons = (split || listInMenu ? 0 : 1) + (isTablet && executive ? 1 : 0) + (isTablet && guest ? 0 : 1) + (marked ? 1 : 0);
  const unreadElsewhere = threads.reduce((sum, th) => sum + (th.id === conversationId ? 0 : (th.unreadCount ?? 0)), 0);

  return (
    <SafeAreaView edges={['left', 'right']} style={[styles.fill, { backgroundColor: colors.background }]} testID="ask-screen">
      <Stack.Screen
        options={{
          title: thread?.title || executive?.name || t('Executives'),
          headerTitleStyle: [{ color: colors.text }, webTitleStyle(contentWidth, headerButtons)],
          headerRight: () => (
            <View style={styles.headerRow}>
              {!split && !listInMenu ? (
                <IconButton icon="chatbubbles-outline" label={t('Show conversations')} badge={unreadElsewhere} onPress={() => setListOpen(true)} testID="ask-open-list" />
              ) : null}
              {isTablet && executive ? <IconButton icon="information-circle-outline" label={t('Open the page of {{name}}', { name: executive.name })} onPress={() => router.push(`/executives/${encodeURIComponent(executive.id)}?tab=desk` as Href)} testID="executive-open" /> : null}
              {!isTablet || !guest ? <IconButton icon="options-outline" label={t('More conversation actions')} badge={listInMenu ? unreadElsewhere : undefined} onPress={() => setOptionsOpen(true)} testID="ask-open-options" /> : null}
              {!isTablet ? <NotEncryptedIndicator compact /> : null}
            </View>
          ),
        }}
      />
      <SplitView master={threadList} detail={conversationPane} />

      <Modal supportedOrientations={MODAL_ORIENTATIONS} visible={listOpen && !split} animationType={reduceMotion ? 'fade' : 'slide'} presentationStyle="pageSheet" onRequestClose={onListBack}>
        {/* A modal is a new native root: swipe actions in the list need their own gesture root. */}
        <GestureHandlerRootView style={styles.fill} testID="ask-list-sheet">
        <SafeAreaView style={[styles.fill, { backgroundColor: colors.background }]} edges={['top', 'bottom', 'left', 'right']}>
          <View style={[styles.modalHead, { borderBottomColor: colors.border }]}>
            <AppText variant="heading" accessibilityRole="header" style={styles.fill}>{t('Conversations')}</AppText>
            <IconButton icon="close" label={t('Close conversation list')} color="textMuted" onPress={() => setListOpen(false)} testID="ask-close-list" />
          </View>
          {threadList}
        </SafeAreaView>
        </GestureHandlerRootView>
      </Modal>

      {executivesOpen ? <ExecutiveSheet selectedId={executive?.id ?? null} onSelect={changeExecutive} onClose={() => setExecutivesOpen(false)} /> : null}

      <ConversationOptionsSheet
        open={optionsOpen}
        onClose={() => setOptionsOpen(false)}
        readOnly={guest}
        onOpenList={listInMenu ? { unread: unreadElsewhere, open: () => setListOpen(true) } : null}
        onOpenExecutive={!isTablet && executive ? { name: executive.name, open: () => router.push(`/executives/${encodeURIComponent(executive.id)}?tab=desk` as Href) } : null}
        onOpenNotifications={isTablet ? null : () => router.push('/notification-center')}
        thread={thread}
        captains={captains}
        draftCaptainId={draftCaptainId}
        onDraftCaptainChange={setDraftCaptainId}
        onCaptainChange={(captainId) => changeCaptain(captainId ?? '')}
        onCliPolicyChange={(policy) => {
          if (!thread) return;
          void changeCliPolicy(thread, policy).then((merged) => { if (merged) conversation.applyThread(merged); });
        }}
        canBypassCli={!!isAdmin || !!isTenantAdmin}
        busy={conv.turnActive}
        onStartRename={() => { setRenameValue(thread?.title ?? ''); setRenameOpen(true); }}
        onToggleShared={(th) => { void applyUpdate(th, { shared: !th.shared }); }}
        {...threadActions}
      />

      <BottomSheet open={renameOpen} title={t('Rename conversation')} onClose={() => setRenameOpen(false)} closeLabel={t('Cancel')} testID="ask-rename-sheet">
        <TextField
          label={t('Conversation title')}
          value={renameValue}
          maxLength={200}
          onChangeText={setRenameValue}
          autoFocus
          returnKeyType="done"
          onSubmitEditing={commitRename}
          testID="ask-rename-title"
        />
        <Button label={t('Rename')} disabled={!renameValue.trim()} onPress={commitRename} testID="ask-rename-confirm" />
      </BottomSheet>

      {/* The options sheet's Delete; the conversation list confirms its own deletes (see DeleteConversationDialog). */}
      <DeleteConversationDialog
        target={deleteTarget}
        onCancel={() => setDeleteTarget(null)}
        onConfirm={(target) => { setDeleteTarget(null); void deleteConversation(target); }}
      />
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  aboveComposer: { flex: 1, minHeight: 0, overflow: 'hidden' },
  center: { textAlign: 'center' },
  empty: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: spacing.md, padding: spacing.lg },
  quickRow: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'center', gap: spacing.sm },
  quickButton: { marginBottom: 0 },
  headerRow: { flexDirection: 'row', alignItems: 'center' },
  captainBar: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingHorizontal: spacing.md, paddingVertical: spacing.sm, borderBottomWidth: StyleSheet.hairlineWidth, minHeight: 44 },
  guest: { padding: spacing.md, borderTopWidth: StyleSheet.hairlineWidth },
  captainDropdown: { position: 'absolute', left: 0, right: 0 },
  modalHead: { flexDirection: 'row', alignItems: 'center', paddingLeft: spacing.lg, paddingRight: spacing.xs, borderBottomWidth: StyleSheet.hairlineWidth },
});
