import { Link, Outlet } from 'react-router-dom';
import { useSession } from '../context/SessionContext';
import { useTheme } from '../context/ThemeContext';
import { ThemeToggle } from './ThemeToggle';

/** Pages for people who are not signed in: a centered column with the logo. */
export function PublicLayout() {
  const { darkMode } = useTheme();
  const { session, config } = useSession();
  return (
    <div className="public-shell">
      <a href="#main" className="skip-link">Skip to content</a>
      <header className="public-header">
        <Link to="/" className="public-brand" aria-label="Armada home">
          <img src={darkMode ? '/img/logo-light-grey.png' : '/img/logo-dark-grey.png'} alt="" className="public-logo" />
          <span>Armada</span>
        </Link>
        <nav className="public-nav" aria-label="Site">
          <Link to="/downloads">Downloads</Link>
          {session?.SignedIn
            ? <Link to={session.IsStaff ? '/staff/accounts' : '/getting-started'}>Your account</Link>
            : <Link to="/login">Sign in</Link>}
          <ThemeToggle />
        </nav>
      </header>
      <main id="main" className="public-main" tabIndex={-1}>
        <Outlet />
      </main>
      <footer className="public-footer">
        <span>Armada {__APP_VERSION__}</span>
        {config?.SupportEmail && <a href={`mailto:${config.SupportEmail}`}>{config.SupportEmail}</a>}
        <a href="https://github.com/jchristn/Armada" target="_blank" rel="noreferrer">GitHub</a>
      </footer>
    </div>
  );
}
