import { useEffect, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { logout } from '../api/client';
import { useSession } from '../context/SessionContext';
import { navItemsFor, type NavItem } from '../lib/navigation';
import { AccountBanner } from './AccountBanner';
import { ThemeToggle } from './ThemeToggle';

/** Signed-in pages: a sidebar (a menu on phones), the account banner and the page. */
export function PortalLayout() {
  const { session, config, clearSession } = useSession();
  const navigate = useNavigate();
  const location = useLocation();
  const [menuOpen, setMenuOpen] = useState(false);
  const items = navItemsFor(session, config);

  useEffect(() => {
    setMenuOpen(false);
  }, [location.pathname]);

  const sections: Array<{ name: NavItem['section']; items: NavItem[] }> = [];
  for (const item of items) {
    let section = sections.find((s) => s.name === item.section);
    if (!section) {
      section = { name: item.section, items: [] };
      sections.push(section);
    }
    section.items.push(item);
  }

  async function signOut() {
    try {
      await logout();
    } catch {
      // Best effort: the session ends locally either way.
    }
    const staff = session?.IsStaff;
    clearSession();
    navigate(staff ? '/staff/login' : '/login', { replace: true });
  }

  const name = [session?.FirstName, session?.LastName].filter(Boolean).join(' ') || session?.Email || '';

  return (
    <div className="portal-shell">
      <a href="#main" className="skip-link">Skip to content</a>
      <aside className={`sidebar${menuOpen ? ' sidebar-open' : ''}`}>
        <div className="sidebar-brand">
          <img src="/img/logo-light-grey.png" alt="" className="sidebar-logo" />
          <span className="sidebar-title">Armada</span>
          <button
            type="button"
            className="sidebar-menu-btn"
            aria-expanded={menuOpen}
            aria-controls="portal-nav"
            onClick={() => setMenuOpen((open) => !open)}
          >
            {menuOpen ? 'Close' : 'Menu'}
          </button>
        </div>
        <nav id="portal-nav" className="sidebar-nav" aria-label="Portal">
          {sections.map((section) => (
            <div key={section.name} className="sidebar-section">
              <div className="sidebar-section-header" aria-hidden="true">{section.name}</div>
              <ul>
                {section.items.map((item) => (
                  <li key={item.to}>
                    <NavLink to={item.to} end={item.to === '/support'} className={({ isActive }) => `sidebar-nav-item${isActive ? ' active' : ''}`}>
                      {item.label}
                    </NavLink>
                  </li>
                ))}
              </ul>
            </div>
          ))}
          <div className="sidebar-footer">
            <div className="sidebar-user">
              <span className="sidebar-user-name">{name}</span>
              {session?.TenantName && <span className="sidebar-user-tenant">{session.TenantName}{session.IsTenantAdmin ? ', admin' : ''}</span>}
              {session?.IsStaff && <span className="sidebar-user-tenant">Armada staff</span>}
            </div>
            <ThemeToggle className="sidebar-action" />
            <button type="button" className="sidebar-action" onClick={signOut}>Sign out</button>
          </div>
        </nav>
      </aside>
      <main id="main" className="portal-main" tabIndex={-1}>
        <AccountBanner />
        <Outlet />
      </main>
    </div>
  );
}
