import { Platform, type TextStyle } from 'react-native';

/** What the back button and the margins of a header take. */
const HEADER_EDGES = 76;
/** One button of a header. */
const HEADER_BUTTON = 48;

/** Whether this many buttons leave the title less than half of a header. */
export function titleIsCramped(headerWidth: number, buttons: number): boolean {
  return headerWidth - HEADER_EDGES - buttons * HEADER_BUTTON < headerWidth / 2;
}

/**
 * Keeps a long title clear of the header's buttons in a browser, where the header does not measure them. The phones'
 * own headers do, so they get nothing.
 */
export function webTitleStyle(headerWidth: number, buttons: number): TextStyle | null {
  return Platform.OS === 'web' ? { maxWidth: Math.max(headerWidth - HEADER_EDGES - buttons * HEADER_BUTTON, 0) } : null;
}
