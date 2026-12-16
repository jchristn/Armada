import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';

interface ThemeState {
  darkMode: boolean;
  toggleTheme: () => void;
}

const ThemeContext = createContext<ThemeState | null>(null);

/** Same key as the dashboard, so a person's choice carries over on the same origin. */
const STORAGE_KEY = 'armada_theme';

function initialDarkMode(): boolean {
  try {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored !== null) return stored === 'dark';
  } catch {
    // Storage can be blocked; fall back to the system preference.
  }
  return window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false;
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [darkMode, setDarkMode] = useState<boolean>(initialDarkMode);

  useEffect(() => {
    const theme = darkMode ? 'dark' : 'light';
    document.documentElement.setAttribute('data-theme', theme);
    const favicon = document.getElementById('favicon') as HTMLLinkElement | null;
    if (favicon) favicon.href = darkMode ? '/img/logo-light-grey.png' : '/img/logo-dark-grey.png';
  }, [darkMode]);

  const toggleTheme = useCallback(() => {
    setDarkMode((prev) => {
      const next = !prev;
      try {
        localStorage.setItem(STORAGE_KEY, next ? 'dark' : 'light');
      } catch {
        // Ignore blocked storage.
      }
      return next;
    });
  }, []);

  return <ThemeContext.Provider value={{ darkMode, toggleTheme }}>{children}</ThemeContext.Provider>;
}

export function useTheme(): ThemeState {
  const ctx = useContext(ThemeContext);
  if (!ctx) throw new Error('useTheme must be used within ThemeProvider');
  return ctx;
}
