import { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { setUnauthorizedHandler } from '../api/client';
import { useSession } from '../context/SessionContext';

/** Sends the person to sign-in when a signed-in request returns 401, keeping the page they were on. */
export function UnauthorizedRedirect() {
  const navigate = useNavigate();
  const { clearSession } = useSession();

  useEffect(() => {
    setUnauthorizedHandler(() => {
      const { pathname, search } = window.location;
      if (pathname === '/login' || pathname === '/staff/login') return;
      clearSession();
      const target = pathname.startsWith('/staff') ? '/staff/login' : '/login';
      navigate(`${target}?next=${encodeURIComponent(pathname + search)}`, { replace: true });
    });
    return () => setUnauthorizedHandler(null);
  }, [navigate, clearSession]);

  return null;
}
