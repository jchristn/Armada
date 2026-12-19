namespace Armada.Harbor
{
    using System;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Input;
    using Avalonia.Interactivity;
    using Avalonia.Threading;
    using Avalonia.VisualTree;

    /// <summary>
    /// Keeps the keyboard able to leave a tab's page. Avalonia's tab control does not move the focus past the last control
    /// of the selected page with Tab, nor before the first one with Shift+Tab, so a keyboard user could not get back to the
    /// tabs of the Status and Settings windows. Here a Tab or Shift+Tab that leaves the focus where it was on a page moves
    /// it to the selected tab, where the arrow keys choose another; Ctrl+Tab and Ctrl+Shift+Tab choose the next and the
    /// previous tab from anywhere in it. Install once, before any window opens; use on the UI thread.
    /// </summary>
    public static class HarborTabKeyboard
    {
        #region Private-Members

        private static bool _Installed = false;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Install the handler for every tab control of the application. A second call does nothing.
        /// </summary>
        public static void Install()
        {
            if (_Installed) return;
            _Installed = true;
            InputElement.KeyDownEvent.AddClassHandler<TabControl>(OnKeyDown, RoutingStrategies.Bubble);
        }

        /// <summary>
        /// The tab to focus when Tab or Shift+Tab, pressed on a control of a tab's page, left the focus where it was: the
        /// selected tab, or null when the focus moved, is on a tab, is outside the selected page, or is in a text box
        /// that takes Tab as text.
        /// </summary>
        /// <param name="tabs">The tab control.</param>
        /// <param name="before">The control that had the focus when the key was pressed.</param>
        /// <param name="after">The control that has the focus now.</param>
        /// <returns>The selected tab, or null.</returns>
        /// <exception cref="ArgumentNullException">When tabs is null.</exception>
        public static TabItem? EscapeTarget(TabControl tabs, IInputElement? before, IInputElement? after)
        {
            if (tabs == null) throw new ArgumentNullException(nameof(tabs));
            if (before == null || !ReferenceEquals(before, after)) return null;
            if (before is TabItem || before is TextBox { AcceptsTab: true }) return null;
            if (tabs.SelectedItem is not TabItem selected || before is not Visual visual || !IsOnPage(selected, visual)) return null;
            return selected;
        }

        #endregion

        #region Private-Methods

        private static void OnKeyDown(TabControl tabs, KeyEventArgs e)
        {
            if (e.Handled || e.Key != Key.Tab) return;
            if ((e.KeyModifiers & ~KeyModifiers.Shift) == KeyModifiers.Control)
            {
                // Ctrl+Tab and Ctrl+Shift+Tab choose the next and the previous tab, from anywhere in the tab control.
                int count = tabs.ItemCount;
                if (count < 2) return;
                int step = (e.KeyModifiers & KeyModifiers.Shift) != 0 ? count - 1 : 1;
                tabs.SelectedIndex = (Math.Max(tabs.SelectedIndex, 0) + step) % count;
                (tabs.SelectedItem as TabItem)?.Focus(NavigationMethod.Tab);
                e.Handled = true;
                return;
            }

            if ((e.KeyModifiers & ~KeyModifiers.Shift) != KeyModifiers.None) return;
            TopLevel? top = TopLevel.GetTopLevel(tabs);
            IInputElement? before = top?.FocusManager?.GetFocusedElement();
            if (top == null || before == null) return;

            // The window moves the focus after this handler; look once it has had its turn.
            Dispatcher.UIThread.Post(() =>
            {
                TabItem? target = EscapeTarget(tabs, before, top.FocusManager?.GetFocusedElement());
                target?.Focus(NavigationMethod.Tab);
            }, DispatcherPriority.Input);
        }

        private static bool IsOnPage(TabItem selected, Visual visual)
        {
            if (selected.Content is not Visual page) return false;
            return ReferenceEquals(page, visual) || page.IsVisualAncestorOf(visual);
        }

        #endregion
    }
}
