import { useEffect, useRef, useState, type MouseEvent, type ReactNode } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import { SETTINGS_PART_PARAM } from '../../lib/settingsLayout';

/** One section of a Settings tab: its key in `?part=`, its heading in the index, and what it shows. */
export interface SettingsSection {
  id: string;
  title: string;
  hidden?: boolean;
  render: () => ReactNode;
}

interface SettingsSectionsProps {
  sections: SettingsSection[];
}

const STOP_EVENTS = ['wheel', 'touchstart', 'keydown', 'pointerdown'] as const;

/** A section counts as loaded when it shows no loading line and its height held this long. */
const QUIET_MS = 350;
/** The longest wait for one section before the next is shown anyway. */
const MOST_MS = 2500;
const LOADING = '.loading-indicator, .settings-loading';

/**
 * Scroll the nearest scrolling box (the page's main column, or the window on a phone) so that the element stands at its
 * top. Unlike scrollIntoView it moves no other box, so the top bar and the sidebar stay where they are.
 */
function bringToTop(element: HTMLElement) {
  let box = element.parentElement;
  while (box && box !== document.body) {
    const overflow = getComputedStyle(box).overflowY;
    if ((overflow === 'auto' || overflow === 'scroll') && box.scrollHeight > box.clientHeight) break;
    box = box.parentElement;
  }
  const margin = parseFloat(getComputedStyle(element).scrollMarginTop) || 0;
  if (box && box !== document.body) box.scrollTop += element.getBoundingClientRect().top - box.getBoundingClientRect().top - margin;
  else window.scrollTo?.(0, window.scrollY + element.getBoundingClientRect().top - margin);
}

/**
 * The sections of one Settings tab, one under the other, each under its own heading, with an index of links at the top
 * when there is more than one. `?part=` names the section the page opens at: it is scrolled into view and kept there
 * while the sections above it load, until the person scrolls or clicks. A section is drawn once the one above it has
 * loaded, so no heading moves down while the page fills in (scripts/dashboard/layout-stability.mjs).
 */
export default function SettingsSections({ sections }: SettingsSectionsProps) {
  const { t } = useLocale();
  const [params, setParams] = useSearchParams();
  const box = useRef<HTMLDivElement>(null);
  const visible = sections.filter((section) => !section.hidden);
  const requested = params.get(SETTINGS_PART_PARAM);
  const shown = visible.map((section) => section.id).join(',');
  // Without ResizeObserver (tests, old browsers) every section is drawn at once.
  const [drawn, setDrawn] = useState(() => (typeof ResizeObserver === 'undefined' ? Number.MAX_SAFE_INTEGER : 1));

  useEffect(() => {
    if (drawn >= visible.length || typeof ResizeObserver === 'undefined') return undefined;
    const last = document.getElementById(`settings-part-${visible[drawn - 1]?.id}`);
    if (!last) return undefined;
    let quiet = 0;
    const next = () => setDrawn((count) => Math.max(count, drawn + 1));
    const wait = () => {
      window.clearTimeout(quiet);
      quiet = window.setTimeout(() => { if (last.querySelector(LOADING)) wait(); else next(); }, QUIET_MS);
    };
    const observer = new ResizeObserver(wait);
    observer.observe(last);
    wait();
    const most = window.setTimeout(next, MOST_MS);
    return () => { observer.disconnect(); window.clearTimeout(quiet); window.clearTimeout(most); };
    // `shown` stands for the list of sections.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [drawn, shown]);

  // Once the person scrolls or clicks, the page stops bringing the section back to the top (until another is asked for).
  const moved = useRef(false);
  useEffect(() => { moved.current = false; }, [requested]);

  useEffect(() => {
    const target = requested ? document.getElementById(`settings-part-${requested}`) : null;
    if (!target || !box.current || moved.current) return undefined;
    let stopped = false;
    const place = () => { if (!stopped) bringToTop(target); };
    place();
    const observer = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(place);
    observer?.observe(box.current);
    const stop = () => { stopped = true; observer?.disconnect(); };
    const byPerson = () => { moved.current = true; stop(); };
    STOP_EVENTS.forEach((name) => window.addEventListener(name, byPerson, { passive: true }));
    const timer = window.setTimeout(stop, 4000);
    return () => {
      stop();
      window.clearTimeout(timer);
      STOP_EVENTS.forEach((name) => window.removeEventListener(name, byPerson));
    };
  }, [requested, shown, drawn]);

  const open = (event: MouseEvent<HTMLAnchorElement>, id: string) => {
    event.preventDefault();
    const element = document.getElementById(`settings-part-${id}`);
    if (id === requested && element) bringToTop(element);
    else setParams((current) => { const next = new URLSearchParams(current); next.set(SETTINGS_PART_PARAM, id); return next; }, { replace: true });
  };

  const hrefOf = (id: string) => {
    const next = new URLSearchParams(params);
    next.set(SETTINGS_PART_PARAM, id);
    return `?${next.toString()}`;
  };

  return (
    <div className="settings-sections" ref={box}>
      {visible.length > 1 && (
        <nav className="settings-section-index" aria-label={t('Sections on this tab')}>
          <span className="settings-section-index-label">{t('On this tab')}</span>
          {visible.map((section) => (
            <a key={section.id} href={hrefOf(section.id)} onClick={(event) => open(event, section.id)} aria-current={section.id === requested ? 'location' : undefined}>
              {t(section.title)}
            </a>
          ))}
        </nav>
      )}
      {visible.slice(0, drawn).map((section) => (
        <section key={section.id} id={`settings-part-${section.id}`} className="settings-part" aria-label={t(section.title)}>
          {section.render()}
        </section>
      ))}
    </div>
  );
}
