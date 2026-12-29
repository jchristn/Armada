import type { AccessibilityActionEvent } from 'react-native';
import type { Translate } from '../../i18n/LocaleContext';
import type { RowActionProps } from '../ui/SwipeRow';

/** What moves a row of the conversation list. A step is null when there is no place to go. */
export interface RowMoves {
  up: (() => void) | null;
  down: (() => void) | null;
  /** Opens the folder picker. */
  toFolder: () => void;
}

/** The moves as actions of a row: screen readers can neither drag it nor long-press it. */
export function moveActions(t: Translate, moves: RowMoves | null): RowActionProps {
  if (!moves) return {};
  const actions = [
    { name: 'move-up', label: t('Move up'), run: moves.up },
    { name: 'move-down', label: t('Move down'), run: moves.down },
    { name: 'move-to-folder', label: t('Move to folder...'), run: moves.toFolder },
  ].filter((action) => action.run);
  return {
    accessibilityActions: actions.map(({ name, label }) => ({ name, label })),
    onAccessibilityAction: (event: AccessibilityActionEvent) => actions.find((action) => action.name === event.nativeEvent.actionName)?.run?.(),
  };
}

const INDENT = 18;

/** How far a row of this level (1 at the top) stands from the edge it starts at. */
export function levelIndent(depth: number): number {
  return (depth - 1) * INDENT;
}
