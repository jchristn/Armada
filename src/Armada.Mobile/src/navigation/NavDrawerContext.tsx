import { createContext, useCallback, useContext, useMemo, useRef, useState, type ReactNode, type RefObject } from 'react';
import type { HostInstance } from 'react-native';

/** The phone's menu drawer: whether it is open, and how to open and close it. */
export interface NavDrawerState {
  /** False outside the app shell (screen tests, sign-in): nothing offers to open it there. */
  available: boolean;
  isOpen: boolean;
  /** Opens the drawer; screen-reader focus returns to `from` (the control that opened it) when it closes. */
  openDrawer: (from?: RefObject<HostInstance | null>) => void;
  closeDrawer: () => void;
  /** The control that opened the drawer, if it said. */
  returnFocusRef: RefObject<HostInstance | null>;
}

const NONE: RefObject<HostInstance | null> = { current: null };

const NavDrawerContext = createContext<NavDrawerState>({
  available: false,
  isOpen: false,
  openDrawer: () => undefined,
  closeDrawer: () => undefined,
  returnFocusRef: NONE,
});

/** Holds the drawer's open state for the phone shell (AppTabsLayout). */
export function NavDrawerProvider({ children }: { children: ReactNode }) {
  const [isOpen, setOpen] = useState(false);
  const returnFocusRef = useRef<HostInstance | null>(null);
  const openDrawer = useCallback((from?: RefObject<HostInstance | null>) => {
    returnFocusRef.current = from?.current ?? null;
    setOpen(true);
  }, []);
  const closeDrawer = useCallback(() => setOpen(false), []);
  const value = useMemo(() => ({ available: true, isOpen, openDrawer, closeDrawer, returnFocusRef }), [isOpen, openDrawer, closeDrawer]);
  return <NavDrawerContext.Provider value={value}>{children}</NavDrawerContext.Provider>;
}

export function useNavDrawer(): NavDrawerState {
  return useContext(NavDrawerContext);
}
