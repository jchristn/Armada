import { useTheme } from '../context/ThemeContext';

export function ThemeToggle({ className = 'btn btn-sm' }: { className?: string }) {
  const { darkMode, toggleTheme } = useTheme();
  return (
    <button type="button" className={className} onClick={toggleTheme} aria-pressed={darkMode}>
      {darkMode ? 'Light theme' : 'Dark theme'}
    </button>
  );
}
