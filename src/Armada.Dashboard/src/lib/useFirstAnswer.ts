import { useCallback, useEffect, useRef, useState } from 'react';
import { createConversation, enumerateConversationMessages, enumerateEmployees, getConversation, sendConversationMessage } from 'armada-ai-client';
import { readFirstReply } from './firstAnswer';

export const FIRST_ANSWER_POLL_MS = 2000;
/** After this long the wizard says that nobody has to wait for the answer. */
export const FIRST_ANSWER_SLOW_MS = 60000;

export type FirstAnswerState = 'idle' | 'asking' | 'waiting' | 'answered' | 'failed';

export interface FirstAnswer {
  state: FirstAnswerState;
  /** Empty until the conversation exists. It outlives a failure, so that a second try stays in the same one. */
  conversationId: string;
  /** The answer, or what has arrived of it. */
  text: string;
  error: string;
  slow: boolean;
  /** The agent waits for a permission that only the conversation's page can give. */
  needsPermission: boolean;
  /** Why the turn has not started, in the server's words. Empty once it runs. */
  waitDetail: string;
}

const IDLE: FirstAnswer = { state: 'idle', conversationId: '', text: '', error: '', slow: false, needsPermission: false, waitDetail: '' };

/**
 * Asks the built-in executive one question and follows the conversation until the answer or an error is stored. Only a
 * stored error counts as a failure: a slow or a queued turn keeps waiting, and a failed poll is tried again.
 */
export function useFirstAnswer(): { executive: string; answer: FirstAnswer; ask: (vesselId: string | null, captainId: string, question: string) => Promise<void>; reset: () => void } {
  const [executive, setExecutive] = useState('Ask Armada');
  const [answer, setAnswer] = useState<FirstAnswer>(IDLE);
  const [messageId, setMessageId] = useState('');
  const opened = useRef({ key: '', id: '' });
  const mounted = useRef(true);

  useEffect(() => {
    mounted.current = true;
    enumerateEmployees({ isBuiltIn: true, hasOffice: true, maxResults: 1 })
      .then((page) => { if (mounted.current && page.objects?.[0]?.name) setExecutive(page.objects[0].name); })
      .catch(() => undefined);
    return () => { mounted.current = false; };
  }, []);

  /** Asks about the vessel, or with no vessel (null) when the person has no repository yet. */
  const ask = useCallback(async (vesselId: string | null, captainId: string, question: string) => {
    const key = `${vesselId ?? '-'} ${captainId}`;
    setMessageId('');
    setAnswer({ ...IDLE, state: 'asking', conversationId: opened.current.key === key ? opened.current.id : '' });
    try {
      if (opened.current.key !== key) {
        const conversation = await createConversation(vesselId ? { vesselId, captainId } : { captainId });
        opened.current = { key, id: conversation.id };
      }

      const sent = await sendConversationMessage(opened.current.id, question);
      if (!mounted.current) return;
      setMessageId(sent.messageId);
      setAnswer({ ...IDLE, state: 'waiting', conversationId: opened.current.id });
    } catch (error: unknown) {
      if (!mounted.current) return;
      setAnswer({ ...IDLE, state: 'failed', conversationId: opened.current.key === key ? opened.current.id : '', error: error instanceof Error ? error.message : '' });
    }
  }, []);

  /** Forget the question and its answer, for another vessel. The turn itself goes on. */
  const reset = useCallback(() => {
    opened.current = { key: '', id: '' };
    setMessageId('');
    setAnswer(IDLE);
  }, []);

  const waiting = answer.state === 'waiting';
  const conversationId = answer.conversationId;
  useEffect(() => {
    if (!waiting || !conversationId || !messageId) return undefined;
    let stopped = false;
    let timer: ReturnType<typeof setTimeout> | undefined;
    const startedMs = Date.now();
    const poll = async () => {
      try {
        const reply = readFirstReply(await enumerateConversationMessages(conversationId, { maxResults: 20 }), messageId);
        if (stopped) return;
        if (reply) {
          setAnswer({ ...IDLE, conversationId, state: reply.state, text: reply.state === 'answered' ? reply.text : '', error: reply.state === 'failed' ? reply.text : '' });
          return;
        }

        const detail = await getConversation(conversationId);
        if (stopped) return;
        setAnswer((current) => ({ ...current, text: detail.activeTurn?.text ?? current.text, needsPermission: (detail.pendingCliPermissionCount ?? 0) > 0, waitDetail: detail.activeTurn?.waitDetail ?? '' }));
      } catch {
        // The next poll tries again. Somebody whose server is gone sees that the wait is long and can leave.
      }

      if (stopped) return;
      if (Date.now() - startedMs >= FIRST_ANSWER_SLOW_MS) setAnswer((current) => ({ ...current, slow: true }));
      timer = setTimeout(() => void poll(), FIRST_ANSWER_POLL_MS);
    };
    timer = setTimeout(() => void poll(), FIRST_ANSWER_POLL_MS);
    return () => {
      stopped = true;
      if (timer) clearTimeout(timer);
    };
  }, [waiting, conversationId, messageId]);

  return { executive, answer, ask, reset };
}
