import { useEffect, useRef, type MouseEvent, type ReactNode } from 'react';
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
 * while the sections above it load, until the person scrolls or clicks.
 */
export default function SettingsSections({ sections }: SettingsSectionsProps) {
  const { t } = useLocale();
  const [params, setParams] = useSearchParams();
  const box = useRef<HTMLDivElement>(null);
  const visible = sections.filter((section) => !section.hidden);
  const requested = params.get(SETTINGS_PART_PARAM);
  const shown = visible.map((section) => section.id).join(',');

  useEffect(() => {
    const target = requested ? document.getElementById(`settings-part-${requested}`) : null;
    if (!target || !box.current) return undefined;
    let stopped = false;
    const place = () => { if (!stopped) bringToTop(target); };
    place();
    const observer = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(place);
    observer?.observe(box.current);
    const stop = () => { stopped = true; observer?.disconnect(); };
    STOP_EVENTS.forEach((name) => window.addEventListener(name, stop, { passive: true }));
    const timer = window.setTimeout(stop, 4000);
    return () => {
      stop();
      window.clearTimeout(timer);
      STOP_EVENTS.forEach((name) => window.removeEventListener(name, stop));
    };
  }, [requested, shown]);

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
      {visible.map((section) => (
        <section key={section.id} id={`settings-part-${section.id}`} className="settings-part" aria-label={t(section.title)}>
          {section.render()}
        </section>
      ))}
    </div>
  );
}
