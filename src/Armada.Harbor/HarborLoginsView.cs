namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Logins;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Input.Platform;
    using Avalonia.Media;

    /// <summary>
    /// The Logins tab of the Status window (ML-10.2): this computer's logins per harness with status and account, from
    /// discovery and probing here joined with the Admiral's records of the logins it tracks on this Harbor. Each row offers
    /// Sign in (a terminal in the login's directory running its sign-in command), Verify, and Adopt or Adopt default when
    /// the Admiral does not track it yet.
    /// </summary>
    public class HarborLoginsView : UserControl
    {
        #region Private-Members

        private readonly HarborSession _Session;
        private readonly HarborLoginMonitor _Monitor;
        private readonly TextBlock _Summary;
        private readonly TextBlock _Error;
        private readonly StackPanel _Groups = new StackPanel { Spacing = 14 };
        private readonly Button _Refresh;
        private readonly List<HarborLoginRow> _Rows = new List<HarborLoginRow>();
        private bool _Busy = false;
        private RuntimeLoginLocalEntry? _NoteEntry = null;
        private string? _NoteText = null;
        private bool _NoteIsError = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="session">Harbor session.</param>
        /// <exception cref="ArgumentNullException">session is null.</exception>
        public HarborLoginsView(HarborSession session)
        {
            _Session = session ?? throw new ArgumentNullException(nameof(session));
            _Monitor = session.Logins;

            _Summary = HarborUi.Note("");
            _Error = HarborUi.Note("");
            _Error.IsVisible = false;
            _Refresh = HarborUi.RefreshButton(() => _ = _Monitor.RefreshAsync(), "Find and check this computer's logins again");

            StackPanel body = new StackPanel { Spacing = 10 };
            body.Children.Add(_Summary);
            body.Children.Add(_Error);
            body.Children.Add(_Groups);

            TextBlock about = new TextBlock
            {
                Text = "Sign in opens a terminal in the login's directory with the harness's sign-in command ready. Finish the sign-in there (Armada never sees what you type or the browser sign-in), then choose Verify. Credentials stay where the harness keeps them on this computer."
            };

            Content = HarborUi.Page(
                HarborUi.Card("Logins on this computer", body, _Refresh),
                HarborUi.Notice(about));

            AttachedToVisualTree += (sender, args) =>
            {
                _Monitor.Changed += OnMonitorChanged;
                Render();
                if (!_Monitor.LastScanUtc.HasValue && !_Monitor.Scanning) _ = _Monitor.RefreshAsync();
            };
            DetachedFromVisualTree += (sender, args) => _Monitor.Changed -= OnMonitorChanged;
        }

        #endregion

        #region Private-Methods

        private void OnMonitorChanged(object? sender, EventArgs e)
        {
            Render();
        }

        private void Render()
        {
            _Refresh.IsEnabled = !_Monitor.Scanning;
            _Summary.Text = Summary();
            HarborUi.SetMessage(_Error, _Monitor.ScanError, true);

            _Groups.Children.Clear();
            _Rows.Clear();
            List<RuntimeLoginLocalEntry> entries = _Monitor.Entries;
            if (entries.Count == 0)
            {
                if (_Monitor.LastScanUtc.HasValue)
                    _Groups.Children.Add(HarborUi.Note("No logins were found on this computer. Install a harness CLI (for example Claude Code or Codex), or add a login for this Harbor in the dashboard under Captains > Logins."));
                return;
            }

            AgentRuntimeEnum? current = null;
            StackPanel? group = null;
            foreach (RuntimeLoginLocalEntry entry in entries)
            {
                if (group == null || current != entry.Runtime)
                {
                    current = entry.Runtime;
                    group = new StackPanel();
                    group.Children.Add(GroupHeading(entry.Runtime, entries));
                    _Groups.Children.Add(group);
                }

                RuntimeLoginUsageSummary? usage = entry.LoginId != null && _Monitor.Usage.TryGetValue(entry.LoginId, out RuntimeLoginUsageSummary? found) ? found : null;
                HarborLoginRow row = new HarborLoginRow(entry, _Monitor.AdmiralAvailable, usage);
                row.SignIn += r => _ = SignInAsync(r);
                row.Verify += r => _ = RunAsync(r.Entry, HarborText.T("Checking this login with {{runtime}}'s status command (up to {{seconds}} seconds)...", "runtime", RuntimeLoginLocalInventory.RuntimeName(r.Entry.Runtime), "seconds", _Session.Settings.RuntimeLogins.ProbeTimeoutSeconds), () => _Monitor.VerifyAsync(r.Entry));
                row.Adopt += r => _ = RunAsync(r.Entry, HarborText.T("Asking the Admiral to track this login..."), () => _Monitor.AdoptAsync(r.Entry));
                row.SetBusy(!_Busy);
                if (_NoteEntry != null && SameLogin(entry, _NoteEntry)) row.ShowNote(_NoteText, _NoteIsError);
                _Rows.Add(row);
                group.Children.Add(row);
            }
        }

        private static Control GroupHeading(AgentRuntimeEnum runtime, List<RuntimeLoginLocalEntry> entries)
        {
            // A small capitalized label with the count, in the secondary color, so a harness heading never reads as one
            // more account line.
            int count = entries.Count(e => e.Runtime == runtime);
            TextBlock heading = new TextBlock
            {
                Text = RuntimeLoginLocalInventory.RuntimeName(runtime).ToUpperInvariant() + "  " + HarborText.T("{count, plural, one {# login} other {# logins}}", "count", count),
                FontSize = 11,
                FontWeight = FontWeight.SemiBold,
                LetterSpacing = 0.6,
                Margin = new Thickness(0, 4, 0, 2)
            };
            heading.Bind(TextBlock.ForegroundProperty, heading.GetResourceObservable("HarborSecondaryTextBrush"));
            return heading;
        }

        private string Summary()
        {
            if (_Monitor.Scanning && !_Monitor.LastScanUtc.HasValue) return HarborText.T("Looking for logins on this computer...");
            List<string> parts = new List<string>();
            if (_Monitor.Scanning) parts.Add(HarborText.T("Checking again..."));
            else if (_Monitor.LastScanUtc.HasValue) parts.Add(HarborText.T("Checked {{time}}.", "time", HarborUi.LocalTime(_Monitor.LastScanUtc.Value)));
            if (_Monitor.AdmiralNote != null) parts.Add(_Monitor.AdmiralNote);
            else if (_Monitor.LastScanUtc.HasValue) parts.Add(HarborText.T("Includes the logins the Admiral tracks on this Harbor."));
            return String.Join(" ", parts);
        }

        private async Task RunAsync(RuntimeLoginLocalEntry entry, string progress, Func<Task<string>> action)
        {
            if (_Busy) return;
            SetBusy(true);
            Note(entry, progress, false);
            try
            {
                string message = await action().ConfigureAwait(true);
                Note(entry, message, false);
                _Session.Window.ReportActivity(message);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is OperationCanceledException)
            {
                Note(entry, ex.Message, true);
            }
            finally
            {
                SetBusy(false);
                Render();
            }
        }

        private async Task SignInAsync(HarborLoginRow row)
        {
            if (_Busy) return;
            RuntimeLoginLocalEntry entry = row.Entry;
            Window? owner = TopLevel.GetTopLevel(this) as Window;
            if (entry.Mode == RuntimeLoginModeEnum.HostDefault)
            {
                bool confirmed = await HarborDialog.ConfirmAsync(
                    owner,
                    HarborText.T("Sign in to the host default login?"),
                    HarborText.T("This is {{runtime}}'s default login for this computer's user. Signing in here changes the account every captain without its own login uses, and your own use of the CLI. To keep accounts apart, add a login with its own directory in the dashboard instead.", "runtime", RuntimeLoginLocalInventory.RuntimeName(entry.Runtime)),
                    HarborText.T("Open Terminal")).ConfigureAwait(true);
                if (!confirmed) return;
            }

            RuntimeLoginTerminalOutcome outcome = _Monitor.OpenSignIn(entry);
            if (outcome.Opened)
            {
                string message = HarborText.T("A terminal opened in {{folder}}. Finish the sign-in there, then choose Verify.", "folder", outcome.WorkingDirectory);
                Note(entry, message, false);
                _Session.Window.ReportActivity("Sign-in terminal opened for " + RuntimeLoginLocalInventory.RuntimeName(entry.Runtime) + " login " + entry.Label);
                return;
            }

            string error = outcome.Error ?? HarborText.T("No terminal could be opened.");
            if (outcome.Command != null && await CopyAsync(outcome.Command).ConfigureAwait(true))
                error += " " + HarborText.T("The sign-in command was copied to the clipboard.");
            Note(entry, error, true);
        }

        private async Task<bool> CopyAsync(string text)
        {
            IClipboard? clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard == null) return false;
            try
            {
                await clipboard.SetTextAsync(text).ConfigureAwait(true);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private void Note(RuntimeLoginLocalEntry entry, string? text, bool isError)
        {
            _NoteEntry = entry;
            _NoteText = text;
            _NoteIsError = isError;
            foreach (HarborLoginRow row in _Rows)
            {
                if (SameLogin(row.Entry, entry)) row.ShowNote(text, isError);
                else row.ShowNote(null, false);
            }
        }

        private static bool SameLogin(RuntimeLoginLocalEntry a, RuntimeLoginLocalEntry b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (!String.IsNullOrEmpty(a.LoginId) && String.Equals(a.LoginId, b.LoginId, StringComparison.Ordinal)) return true;
            return a.Runtime == b.Runtime && a.Mode == b.Mode && String.Equals(a.ConfigDirectory, b.ConfigDirectory, StringComparison.Ordinal);
        }

        private void SetBusy(bool busy)
        {
            _Busy = busy;
            foreach (HarborLoginRow row in _Rows) row.SetBusy(!busy);
        }

        #endregion
    }
}
