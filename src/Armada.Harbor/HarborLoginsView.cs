namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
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
        private readonly TextBlock _Message;
        private readonly StackPanel _Groups = new StackPanel { Spacing = 14 };
        private readonly Button _Refresh;
        private readonly List<HarborLoginRow> _Rows = new List<HarborLoginRow>();
        private bool _Busy = false;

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
            _Message = HarborUi.Note("");
            _Message.IsVisible = false;
            _Refresh = HarborUi.RefreshButton(() => _ = _Monitor.RefreshAsync(), "Find and check this computer's logins again");

            StackPanel body = new StackPanel { Spacing = 10 };
            body.Children.Add(_Summary);
            body.Children.Add(_Message);
            body.Children.Add(_Groups);

            TextBlock about = new TextBlock
            {
                Text = "Sign in opens a terminal in the login's directory with the harness's sign-in command ready. Finish the "
                    + "sign-in there (Armada never sees what you type or the browser sign-in), then choose Verify. Credentials "
                    + "stay where the harness keeps them on this computer."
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
                    TextBlock heading = new TextBlock
                    {
                        Text = RuntimeLoginLocalInventory.RuntimeName(entry.Runtime),
                        FontWeight = FontWeight.SemiBold,
                        Margin = new Thickness(0, 0, 0, 2)
                    };
                    group.Children.Add(heading);
                    _Groups.Children.Add(group);
                }

                HarborLoginRow row = new HarborLoginRow(entry, _Monitor.AdmiralAvailable);
                row.SignIn += r => _ = SignInAsync(r);
                row.Verify += r => _ = RunAsync(() => _Monitor.VerifyAsync(r.Entry));
                row.Adopt += r => _ = RunAsync(() => _Monitor.AdoptAsync(r.Entry));
                row.SetBusy(!_Busy);
                _Rows.Add(row);
                group.Children.Add(row);
            }
        }

        private string Summary()
        {
            if (_Monitor.Scanning && !_Monitor.LastScanUtc.HasValue) return "Looking for logins on this computer...";
            List<string> parts = new List<string>();
            if (_Monitor.Scanning) parts.Add("Checking again...");
            else if (_Monitor.LastScanUtc.HasValue) parts.Add("Checked " + HarborUi.LocalTime(_Monitor.LastScanUtc.Value) + ".");
            if (_Monitor.ScanError != null) parts.Add(_Monitor.ScanError);
            if (_Monitor.AdmiralNote != null) parts.Add(_Monitor.AdmiralNote);
            else if (_Monitor.LastScanUtc.HasValue) parts.Add("Includes the logins the Admiral tracks on this Harbor.");
            return String.Join(" ", parts);
        }

        private async Task RunAsync(Func<Task<string>> action)
        {
            if (_Busy) return;
            SetBusy(true);
            try
            {
                string message = await action().ConfigureAwait(true);
                HarborUi.SetMessage(_Message, message, false);
                _Session.Window.ReportActivity(message);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is OperationCanceledException)
            {
                HarborUi.SetMessage(_Message, ex.Message, true);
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
                    "Sign in to the host default login?",
                    "This is " + RuntimeLoginLocalInventory.RuntimeName(entry.Runtime) + "'s default login for this computer's user. "
                        + "Signing in here changes the account every captain without its own login uses, and your own use of the CLI. "
                        + "To keep accounts apart, add a login with its own directory in the dashboard instead.",
                    "Open Terminal").ConfigureAwait(true);
                if (!confirmed) return;
            }

            RuntimeLoginTerminalOutcome outcome = _Monitor.OpenSignIn(entry);
            if (outcome.Opened)
            {
                string message = "A terminal opened in " + outcome.WorkingDirectory + ". Finish the sign-in there, then choose Verify.";
                HarborUi.SetMessage(_Message, message, false);
                _Session.Window.ReportActivity("Sign-in terminal opened for " + RuntimeLoginLocalInventory.RuntimeName(entry.Runtime) + " login " + entry.Label);
                return;
            }

            string error = outcome.Error ?? "No terminal could be opened.";
            if (outcome.Command != null && await CopyAsync(outcome.Command).ConfigureAwait(true))
                error += " The sign-in command was copied to the clipboard.";
            HarborUi.SetMessage(_Message, error, true);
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

        private void SetBusy(bool busy)
        {
            _Busy = busy;
            foreach (HarborLoginRow row in _Rows) row.SetBusy(!busy);
        }

        #endregion
    }
}
