import { createContext, useContext, useState, useCallback, useEffect, type ReactNode } from 'react';
import type { WhoAmIResult } from 'armada-ai-client/types/models';
import { setAuthToken, setOnUnauthorized, signOut, whoami } from 'armada-ai-client';

const SESSION_STORAGE_KEY = 'armada_session_token';

interface AuthState {
  sessionToken: string | null;
  user: WhoAmIResult | null;
  isAuthenticated: boolean;
  isAdmin: boolean;
  isTenantAdmin: boolean;
  loading: boolean;
  /** The password Armada made, right after the first sign-in with it: the person is asked to choose their own. */
  generatedPassword: string | null;
  login: (token: string, generatedPassword?: string) => Promise<void>;
  /** The person chose a password, or keeps the one Armada made. */
  passwordSettled: () => void;
  logout: () => void;
  /** Re-read whoami (for example after a password change). */
  refresh: () => Promise<void>;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [sessionToken, setSessionToken] = useState<string | null>(() => {
    return localStorage.getItem(SESSION_STORAGE_KEY);
  });
  const [user, setUser] = useState<WhoAmIResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [generatedPassword, setGeneratedPassword] = useState<string | null>(null);
  const passwordSettled = useCallback(() => setGeneratedPassword(null), []);

  const forget = useCallback(() => {
    setSessionToken(null);
    setUser(null);
    setGeneratedPassword(null);
    setAuthToken(null);
    localStorage.removeItem(SESSION_STORAGE_KEY);
  }, []);

  /** The person signs out: the Admiral ends the session too. A token stays valid, so only this browser forgets it. */
  const logout = useCallback(() => {
    void signOut().catch(() => undefined);
    forget();
  }, [forget]);

  useEffect(() => {
    setOnUnauthorized(forget);
  }, [forget]);

  // Restore session on mount
  useEffect(() => {
    const storedToken = localStorage.getItem(SESSION_STORAGE_KEY);
    if (storedToken) {
      setAuthToken(storedToken);
      whoami()
        .then((me) => {
          setUser(me);
          setSessionToken(storedToken);
        })
        .catch(() => {
          // Token is stale, clear it
          localStorage.removeItem(SESSION_STORAGE_KEY);
          setSessionToken(null);
          setAuthToken(null);
        })
        .finally(() => setLoading(false));
    } else {
      setLoading(false);
    }
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const login = useCallback(async (token: string, generated?: string) => {
    setLoading(true);
    try {
      setSessionToken(token);
      setAuthToken(token);
      localStorage.setItem(SESSION_STORAGE_KEY, token);
      const me = await whoami();
      setGeneratedPassword(generated ?? null);
      setUser(me);
    } catch {
      setSessionToken(null);
      setAuthToken(null);
      localStorage.removeItem(SESSION_STORAGE_KEY);
      throw new Error('Login failed');
    } finally {
      setLoading(false);
    }
  }, []);

  const refresh = useCallback(async () => {
    const me = await whoami();
    setUser(me);
  }, []);

  const isAuthenticated = !!sessionToken && !!user;
  const isAdmin = user?.user?.isAdmin ?? false;
  const isTenantAdmin = isAdmin || (user?.user?.isTenantAdmin ?? false);

  return (
    <AuthContext.Provider value={{ sessionToken, user, isAuthenticated, isAdmin, isTenantAdmin, loading, generatedPassword, login, passwordSettled, logout, refresh }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
