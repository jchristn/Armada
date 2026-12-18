import { useEffect, useState } from 'react';
import { isApiStatus, previewCaptainTargetSelection, RequestCancelledError } from 'armada-ai-client';
import type { CaptainSelectionPreview } from 'armada-ai-client/types/models';
import type { CaptainTargetDraft } from './captainTarget';
import { buildTargetPreviewRequest, PREVIEW_DEBOUNCE_MS } from './captainTargetPreview';

export type TargetPreviewStatus = 'idle' | 'loading' | 'ready' | 'unavailable' | 'error';

export interface TargetPreviewState {
  status: TargetPreviewStatus;
  preview: CaptainSelectionPreview | null;
}

/**
 * Live "will run on" preview for a target draft: debounced, with the previous request aborted when the draft
 * changes. `unavailable` means the server has no preview route or no selection service (404, 501, 503); `error` is
 * any other failure. A draft that is incomplete (or disabled) is `idle`. The last preview stays while a new one loads,
 * so the area does not flash.
 */
export function useCaptainTargetPreview(draft: CaptainTargetDraft, options: { employee?: string; vesselId?: string; enabled?: boolean } = {}): TargetPreviewState {
  const [state, setState] = useState<TargetPreviewState>({ status: 'idle', preview: null });
  const request = options.enabled === false ? null : buildTargetPreviewRequest(draft, options);
  const key = request ? JSON.stringify(request) : '';

  useEffect(() => {
    if (!key) {
      setState({ status: 'idle', preview: null });
      return;
    }
    const controller = new AbortController();
    setState((current) => ({ status: 'loading', preview: current.preview }));
    const timer = setTimeout(() => {
      previewCaptainTargetSelection(JSON.parse(key), controller.signal)
        .then((preview) => { if (!controller.signal.aborted) setState({ status: 'ready', preview }); })
        .catch((err: unknown) => {
          if (controller.signal.aborted || err instanceof RequestCancelledError) return;
          const unavailable = isApiStatus(err, 404) || isApiStatus(err, 501) || isApiStatus(err, 503);
          setState({ status: unavailable ? 'unavailable' : 'error', preview: null });
        });
    }, PREVIEW_DEBOUNCE_MS);
    return () => { clearTimeout(timer); controller.abort(); };
  }, [key]);

  return state;
}
