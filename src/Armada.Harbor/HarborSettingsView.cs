namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Hosting;
    using Armada.Core.Services.Localization;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;

    /// <summary>
    /// The General tab of the Settings window: this computer's Harbor settings (~/.armada-harbor/settings.json) and the
    /// appearance. Saving validates, writes the file atomically with a backup, applies the values, and reconnects the
    /// link when a link setting changed. Restore Previous Version puts back a version an earlier save replaced.
    /// </summary>
    public class HarborSettingsView : UserControl
    {
        #region Private-Members

        private readonly HarborSession _Session;
        private readonly TextBox _Name = new TextBox();
        private readonly CopyableIdText _HarborId = new CopyableIdText(null, "Harbor ID");
        private readonly UrlTextBox _LinkUrl = new UrlTextBox(null, "Admiral address");
        private readonly UrlTextBox _DashboardUrl = new UrlTextBox(null, "Dashboard address");
        private readonly CopyableIdText _TenantId = new CopyableIdText(null, "Tenant ID", true);
        private readonly CopyableIdText _UserId = new CopyableIdText(null, "User ID", true);
        private readonly TextBox _AccessKey = new TextBox { PasswordChar = '\u2022', PlaceholderText = "None: no sign-in (same-computer Admiral only)" };
        private readonly TextBox _Secret = new TextBox { PasswordChar = '\u2022', PlaceholderText = "None" };
        private readonly Button _Pair;
        private readonly Button _Unpair;
        private readonly TextBlock _PairMessage = new TextBlock { TextWrapping = TextWrapping.Wrap, IsVisible = false };
        private readonly TextBlock _PairedState = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        private readonly CheckBox _ShowSecrets = new CheckBox { Content = "Show" };
        private readonly TextBox _Capabilities = new TextBox { PlaceholderText = "git" };
        private readonly NumericUpDown _Heartbeat = new NumericUpDown { Minimum = 0, Maximum = 600000, Increment = 1000, FormatString = "0", MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Left };
        private readonly NumericUpDown _MaxJobs = new NumericUpDown { Minimum = 1, Maximum = 64, Increment = 1, FormatString = "0", MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Left };
        private readonly ComboBox _Appearance = new ComboBox { MinWidth = 180 };
        private readonly ComboBox _Language = new ComboBox { MinWidth = 180 };
        private readonly TextBlock _Message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        private bool _Loading = false;
        private HarborAppearanceEnum _SavedAppearance = HarborAppearanceEnum.System;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="session">Harbor session.</param>
        public HarborSettingsView(HarborSession session)
        {
            _Session = session ?? throw new ArgumentNullException(nameof(session));

            Grid identity = Form();
            AddField(identity, "Name", _Name, "How this computer appears on the Admiral's Harbors page.");
            _HarborId.HorizontalAlignment = HorizontalAlignment.Left;
            _HarborId.Margin = new Thickness(0, 2, 0, 0);
            AddField(identity, "Harbor ID", _HarborId, null, "This computer's Harbor ID (hbr_), assigned when it first registered with the Admiral. Missions and logs on the Admiral name it by this ID. Click to copy.");
            _TenantId.Input.PlaceholderText = "None";
            _UserId.Input.PlaceholderText = "None";

            Grid connection = Form();
            AddField(connection, "Admiral address", _LinkUrl, "Where this computer connects to the Admiral: ws://host:7890/v1.0/harbor/connect (wss:// over TLS).");
            AddField(connection, "Dashboard address", _DashboardUrl, "Opened by the Dashboard button.");

            Grid keyRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            keyRow.Children.Add(_AccessKey);
            AutomationProperties.SetName(_AccessKey, "Harbor token");
            AutomationProperties.SetName(_ShowSecrets, "Show Harbor token and secret");
            Grid.SetColumn(_ShowSecrets, 1);
            _ShowSecrets.Margin = new Thickness(8, 0, 0, 0);
            keyRow.Children.Add(_ShowSecrets);
            _ShowSecrets.IsCheckedChanged += (sender, args) =>
            {
                char mask = _ShowSecrets.IsChecked == true ? '\0' : '\u2022';
                _AccessKey.PasswordChar = mask;
                _Secret.PasswordChar = mask;
            };
            _Pair = HarborUi.Button("Pair This Harbor...", () => _ = PairAsync(), "Sign in to the Admiral and let it give this Harbor its own Harbor token");
            _Unpair = HarborUi.Button("Unpair...", () => _ = UnpairAsync(), "Revoke the Harbor token on the Admiral, remove it from this computer and disconnect");
            StackPanel pairing = new StackPanel { Spacing = 8 };
            pairing.Children.Add(_PairedState);
            StackPanel pairButtons = HarborUi.ButtonRow();
            pairButtons.Children.Add(_Pair);
            pairButtons.Children.Add(_Unpair);
            pairing.Children.Add(pairButtons);
            pairing.Children.Add(_PairMessage);
            AddField(connection, "Pairing", pairing, "Sign in once with your Armada account. The Admiral creates a Harbor token for this Harbor only, and Harbor keeps that instead of your session.");
            AddField(connection, "Harbor token", keyRow, "This Harbor's own token. Pairing fills it in. Or create one with: armada token create --kind harbor --harbor <this Harbor's ID>. Needed when the Admiral is on another computer or requires sign-in.");
            AddField(connection, "Secret", _Secret, null, "Not needed for a Harbor token: leave it empty. Stored on this computer only.");
            AddField(connection, "Tenant ID", _TenantId, "Tenant to register under. The Harbor token decides the tenant.");
            AddField(connection, "User ID", _UserId, "For information only; the Admiral takes the owner from the Harbor token.");

            Grid work = Form();
            AddField(work, "Jobs at once", _MaxJobs, "How many agents may run on this computer at the same time.", "How many captains and git jobs may run on this computer at the same time (1 to 64). More jobs finish sooner but share this computer's CPU and memory.");
            AddField(work, "Tools offered", _Capabilities, "Comma-separated tools this computer offers, such as git. Agent runtimes are offered automatically.");
            AddField(work, "Heartbeat (ms)", _Heartbeat, "How often this computer tells the Admiral it is alive. 0 turns heartbeats off.", "Milliseconds between the messages that tell the Admiral this computer is still connected, for example 30000 for every 30 seconds. With heartbeats off (0), a dropped connection is noticed later.");

            Grid look = Form();
            AddField(look, "Color scheme", _Appearance, "Follow the system, or always light or dark. Applies right away.");
            AddField(look, "Language", _Language, "Follow the system, or always one language. Applies when you save, without a restart.");
            FillChoices();
            _Appearance.SelectionChanged += (sender, args) =>
            {
                // Preview at once; Save keeps it (Revert puts the saved one back).
                if (!_Loading && _Appearance.SelectedIndex >= 0 && Application.Current is App app) app.ApplyAppearance((HarborAppearanceEnum)_Appearance.SelectedIndex);
            };

            StackPanel buttons = HarborUi.ButtonRow();
            Button save = HarborUi.Button("Save", Save, "Save these settings on this computer. If a connection setting changed while connected, the link reconnects with the new values.");
            save.Classes.Add("accent");
            buttons.Children.Add(save);
            buttons.Children.Add(HarborUi.Button("Revert", () => Load(_Session.Settings), "Discard unsaved changes"));
            buttons.Children.Add(HarborUi.Button("Restore Previous Version...", () => _ = RestorePreviousAsync(), "Choose a version of this file from before an earlier save and put it back"));
            buttons.Children.Add(HarborUi.Button("Reload from File", ReloadFromFile, "Read the settings file again (after editing it by hand)"));
            buttons.Children.Add(HarborUi.Button("Open File", OpenFile, "Open settings.json in a text editor"));
            buttons.Children.Add(HarborUi.Button("Show in Folder", RevealFile, "Show Harbor's settings file in Finder or Explorer"));

            StackPanel footer = new StackPanel { Spacing = 8 };
            footer.Children.Add(new ScrollViewer
            {
                Content = buttons,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
            });
            footer.Children.Add(_Message);

            Content = HarborUi.Page(
                HarborUi.Note(HarborText.T("These settings are for Harbor on this computer, stored in {{path}}. Saving keeps the previous version and reconnects when a connection setting changed.", "path", HarborAppSettings.DefaultPath())),
                HarborUi.Card("This computer", identity, null),
                HarborUi.Card("Connection to the Admiral", connection, null),
                HarborUi.Card("Work", work, null),
                HarborUi.Card("Appearance", look, null),
                footer);
            Load(_Session.Settings);

            AttachedToVisualTree += (sender, args) =>
            {
                _Session.Changed += OnSessionChanged;
                HarborText.Changed += OnLanguageChanged;
            };

            // An appearance previewed but not saved does not outlive the window.
            DetachedFromVisualTree += (sender, args) =>
            {
                HarborText.Changed -= OnLanguageChanged;
                _Session.Changed -= OnSessionChanged;
                if (Application.Current is App app) app.ApplyAppearance(_Session.Settings.Appearance);
            };
        }

        #endregion

        #region Private-Methods

        // Combo box items are drawn by a template, so they are translated here; a language is named in itself.
        private void FillChoices()
        {
            bool loading = _Loading;
            _Loading = true;
            int appearance = _Appearance.SelectedIndex;
            int language = _Language.SelectedIndex;
            _Appearance.ItemsSource = new string[] { HarborText.T("Follow the system"), HarborText.T("Light"), HarborText.T("Dark") };
            List<string> languages = new List<string> { HarborText.T("Follow the system") };
            foreach (Armada.Client.Models.I18nLocaleMeta meta in HarborText.Languages) languages.Add(String.IsNullOrEmpty(meta.NativeLabel) ? meta.Code : meta.NativeLabel);
            _Language.ItemsSource = languages;
            _Appearance.SelectedIndex = appearance;
            _Language.SelectedIndex = language;
            _Loading = loading;
        }

        private void OnLanguageChanged(object? sender, EventArgs args)
        {
            FillChoices();
        }

        private static int LanguageIndex(string? setting)
        {
            if (Armada.Client.Localization.LocaleChoice.IsAuto(setting)) return 0;
            for (int i = 0; i < HarborText.Languages.Count; i++)
                if (String.Equals(HarborText.Languages[i].Code, setting!.Trim(), StringComparison.Ordinal)) return i + 1;
            return 0;
        }

        private static string LanguageAt(int index)
        {
            if (index <= 0 || index > HarborText.Languages.Count) return Armada.Client.Localization.LocaleChoice.Auto;
            return HarborText.Languages[index - 1].Code;
        }

        private void OnSessionChanged(object? sender, EventArgs e)
        {
            ShowPairing();

            // The color scheme was saved elsewhere (View > Appearance); show it here without touching other edits.
            HarborAppearanceEnum saved = _Session.Settings.Appearance;
            if (saved == _SavedAppearance) return;
            _SavedAppearance = saved;
            _Loading = true;
            _Appearance.SelectedIndex = (int)saved;
            _Loading = false;
        }

        private static Grid Form()
        {
            return new Grid { ColumnDefinitions = new ColumnDefinitions("160,*"), RowSpacing = 12 };
        }

        private static void AddField(Grid form, string label, Control input, string? help, string? tip = null)
        {
            int row = form.RowDefinitions.Count;
            form.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            TextBlock labelBlock = new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 8, 0), VerticalAlignment = VerticalAlignment.Top, TextWrapping = TextWrapping.Wrap };
            string? hover = tip ?? help;
            if (!String.IsNullOrEmpty(hover))
            {
                ToolTip.SetTip(labelBlock, hover);
                if (ToolTip.GetTip(input) == null) ToolTip.SetTip(input, hover);
            }

            Grid.SetRow(labelBlock, row);
            form.Children.Add(labelBlock);
            if (String.IsNullOrEmpty(AutomationProperties.GetName(input))) AutomationProperties.SetName(input, label);

            StackPanel cell = new StackPanel { Spacing = 2 };
            cell.Children.Add(input);
            if (!String.IsNullOrEmpty(help)) cell.Children.Add(HarborUi.Help(help!));
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, 1);
            form.Children.Add(cell);
        }

        private void Load(HarborAppSettings settings)
        {
            _Loading = true;
            _Name.Text = settings.Name;
            _HarborId.Id = settings.HarborId;
            _LinkUrl.Text = settings.ServerLinkUrl;
            _DashboardUrl.Text = settings.DashboardUrl;
            _TenantId.Id = settings.TenantId;
            _UserId.Id = settings.UserId;
            _AccessKey.Text = settings.AccessKey;
            _Secret.Text = settings.Secret;
            _Capabilities.Text = String.Join(", ", settings.Capabilities ?? new List<string>());
            _Heartbeat.Value = settings.HeartbeatIntervalMs;
            _MaxJobs.Value = settings.MaxConcurrentJobs;
            _Appearance.SelectedIndex = (int)settings.Appearance;
            _Language.SelectedIndex = LanguageIndex(settings.Language);
            _SavedAppearance = settings.Appearance;
            _Loading = false;
            ShowPairing();
            if (Application.Current is App app) app.ApplyAppearance(settings.Appearance);
            SetMessage(null, false);
            SetPairMessage(null, false);
        }

        private HarborAppSettings Read()
        {
            HarborAppSettings edited = _Session.Settings.Clone();
            edited.Name = (_Name.Text ?? String.Empty).Trim();
            edited.ServerLinkUrl = (_LinkUrl.Text ?? String.Empty).Trim();
            edited.DashboardUrl = (_DashboardUrl.Text ?? String.Empty).Trim();
            edited.TenantId = (_TenantId.Id ?? String.Empty).Trim();
            edited.UserId = (_UserId.Id ?? String.Empty).Trim();
            edited.AccessKey = (_AccessKey.Text ?? String.Empty).Trim();
            edited.Secret = (_Secret.Text ?? String.Empty).Trim();
            edited.Capabilities = (_Capabilities.Text ?? String.Empty)
                .Split(new char[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            edited.HeartbeatIntervalMs = (int)(_Heartbeat.Value ?? 0);
            edited.MaxConcurrentJobs = (int)(_MaxJobs.Value ?? 1);
            edited.Appearance = _Appearance.SelectedIndex < 0 ? HarborAppearanceEnum.System : (HarborAppearanceEnum)_Appearance.SelectedIndex;
            edited.Language = LanguageAt(_Language.SelectedIndex);
            return edited;
        }

        private void Save()
        {
            HarborAppSettings edited = Read();
            bool wasLinked = _Session.Window.IsLinkRunning;
            if (!_Session.ApplySettings(edited, out List<string> errors))
            {
                SetMessage(String.Join("\n", errors), true);
                return;
            }

            Load(_Session.Settings);
            SetMessage(wasLinked ? HarborText.T("Saved. The link reconnects if a link setting changed.") : HarborText.T("Saved."), false);
        }

        private async Task PairAsync()
        {
            // Pairing talks to the address on this page, so what is on the page is saved first.
            if (!_Session.ApplySettings(Read(), out List<string> errors))
            {
                SetPairMessage(String.Join("\n", errors), true);
                return;
            }

            _Pair.IsEnabled = false;
            try
            {
                Window? owner = TopLevel.GetTopLevel(this) as Window;
                if (!await HarborSignInDialog.EnsureAsync(owner, _Session.Person).ConfigureAwait(true))
                {
                    SetPairMessage("Not paired: nobody signed in.", true);
                    return;
                }

                HarborPairing pairing = await _Session.Person.PairAsync(_Session.Settings.HarborId, _Session.Settings.Name).ConfigureAwait(true);
                if (pairing.AccessKey == null)
                {
                    SetPairMessage(HarborText.T("Not paired. {{problem}}", "problem", HarborText.Say(pairing.ProblemMessage)), true);
                    return;
                }

                HarborAppSettings paired = _Session.Settings.Clone();
                paired.AccessKey = pairing.AccessKey;
                paired.Secret = String.Empty;
                if (!_Session.ApplySettings(paired, out errors))
                {
                    // The new token is stored nowhere, so it must not stay valid on the Admiral.
                    if (pairing.CredentialId != null) await _Session.Person.RevokeCredentialAsync(pairing.CredentialId).ConfigureAwait(true);
                    SetPairMessage(HarborText.T("Not paired. {{problem}}", "problem", String.Join("\n", errors)), true);
                    return;
                }

                Load(_Session.Settings);
                // An earlier token of this Harbor (a settings backup holds it) stops working once the new one is saved.
                ServerMessage? earlier = pairing.CredentialId == null ? null : await _Session.Person.RevokeEarlierAsync(_Session.Settings.HarborId, pairing.CredentialId).ConfigureAwait(true);
                if (earlier != null)
                {
                    SetPairMessage(HarborText.T("Paired, but an earlier Harbor token of this Harbor is still valid. {{problem}}", "problem", HarborText.Say(earlier)), true);
                    return;
                }

                SetPairMessage(_Session.Window.IsLinkRunning ? "The link reconnects with it." : "Choose Connect in the main window.", false);
            }
            finally
            {
                _Pair.IsEnabled = true;
            }
        }

        private void ShowPairing()
        {
            bool paired = !String.IsNullOrWhiteSpace(_Session.Settings.AccessKey);
            _PairedState.Text = paired ? "Paired: this Harbor has its own Harbor token." : "Not paired: this Harbor has no Harbor token.";
            _Pair.Content = paired ? "Pair Again..." : "Pair This Harbor...";
            _Unpair.IsVisible = paired;
        }

        private async Task UnpairAsync()
        {
            Window? owner = TopLevel.GetTopLevel(this) as Window;
            int running = _Session.Window.LiveJobIds().Count;
            string message = running == 0
                ? HarborText.T("The Admiral revokes the Harbor token, and Harbor removes it from this computer and disconnects. No work is sent here while it is disconnected. Unsaved changes on this page are discarded. Pair again at any time; this Harbor keeps its ID.")
                : HarborText.T("The Admiral revokes the Harbor token, and Harbor removes it from this computer and disconnects. {count, plural, one {One job is running on this computer; the Admiral loses sight of it.} other {# jobs are running on this computer; the Admiral loses sight of them.}} No work is sent here while it is disconnected. Unsaved changes on this page are discarded. Pair again at any time; this Harbor keeps its ID.", "count", running);
            if (!await HarborDialog.ConfirmAsync(owner, "Unpair this Harbor?", message, "Unpair").ConfigureAwait(true)) return;

            _Pair.IsEnabled = false;
            _Unpair.IsEnabled = false;
            try
            {
                if (!await HarborSignInDialog.EnsureAsync(owner, _Session.Person).ConfigureAwait(true))
                {
                    await UnpairHereAsync(owner, HarborText.T("Nobody signed in.")).ConfigureAwait(true);
                    return;
                }

                ServerMessage? unpaired = await _Session.Person.UnpairAsync(_Session.Settings.HarborId).ConfigureAwait(true);
                string? problem = unpaired == null ? null : HarborText.Say(unpaired);
                if (problem != null) await UnpairHereAsync(owner, problem).ConfigureAwait(true);
                else if (ForgetCredential()) SetPairMessage("The Admiral revoked the Harbor token. Pair again to connect.", false);
            }
            finally
            {
                _Pair.IsEnabled = true;
                _Unpair.IsEnabled = true;
            }
        }

        private async Task UnpairHereAsync(Window? owner, string problem)
        {
            // The Admiral may be gone for good; then its credential must still be removable from this computer.
            bool forget = await HarborDialog.ConfirmAsync(owner, "Remove the Harbor token from this computer only?",
                HarborText.T("{{problem}} The Admiral still accepts the Harbor token until you revoke it on the dashboard, in Settings > Access.", "problem", problem), "Remove Here Only").ConfigureAwait(true);
            if (!forget) SetPairMessage(HarborText.T("Still paired. {{problem}}", "problem", problem), true);
            else if (ForgetCredential()) SetPairMessage("Removed from this computer only. Revoke the Harbor token on the dashboard, in Settings > Access.", true);
        }

        private bool ForgetCredential()
        {
            _Session.Window.Disconnect();
            HarborAppSettings unpaired = _Session.Settings.Clone();
            unpaired.AccessKey = String.Empty;
            unpaired.Secret = String.Empty;
            if (!_Session.ApplySettings(unpaired, out List<string> errors))
            {
                SetPairMessage(HarborText.T("The Harbor token is still on this computer. {{problem}}", "problem", String.Join("\n", errors)), true);
                return false;
            }

            Load(_Session.Settings);
            return true;
        }

        private async Task RestorePreviousAsync()
        {
            Window? owner = TopLevel.GetTopLevel(this) as Window;
            string path = HarborAppSettings.DefaultPath();
            SettingsBackupEntry? chosen = await RestoreVersionDialog.ChooseAsync(owner, path).ConfigureAwait(true);
            if (chosen == null) return;

            HarborAppSettings? restored = HarborAppSettings.TryLoadFile(chosen.Path, out string? readError);
            if (restored == null)
            {
                SetMessage(HarborText.T("Could not read that version: {{error}}", "error", readError), true);
                return;
            }

            // A version from before the Harbor ID was set keeps this Harbor's identity.
            if (String.IsNullOrWhiteSpace(restored.HarborId)) restored.HarborId = _Session.Settings.HarborId;
            List<string> problems = restored.Validate();
            if (problems.Count > 0)
            {
                SetMessage(HarborText.T("That version has problems, so it was not restored:\n{{problems}}", "problems", String.Join("\n", problems)), true);
                return;
            }

            string when = HarborUi.LocalTime(chosen.TakenUtc);
            bool confirmed = await HarborDialog.ConfirmAsync(owner, "Restore this version?",
                _Session.Window.IsLinkRunning
                    ? HarborText.T("Replace Harbor's settings with the version saved before {{when}}? Unsaved changes on this page are discarded, and the current version is kept so you can switch back. Harbor reconnects if a connection setting changes.", "when", when)
                    : HarborText.T("Replace Harbor's settings with the version saved before {{when}}? Unsaved changes on this page are discarded, and the current version is kept so you can switch back.", "when", when),
                "Restore").ConfigureAwait(true);
            if (!confirmed) return;

            // Saved like any edit: validated, written atomically, with the current file kept as a backup.
            if (!_Session.ApplySettings(restored, out List<string> errors))
            {
                SetMessage(String.Join("\n", errors), true);
                return;
            }

            Load(_Session.Settings);
            SetMessage(HarborText.T("Restored the version saved before {{when}}.", "when", when), false);
        }

        private void ReloadFromFile()
        {
            HarborAppSettings? fromFile = HarborAppSettings.TryLoadFile(HarborAppSettings.DefaultPath(), out string? readError);
            if (fromFile == null)
            {
                SetMessage(HarborText.T("The settings file could not be read; nothing was applied: {{error}}", "error", readError), true);
                return;
            }

            fromFile.HarborId = String.IsNullOrWhiteSpace(fromFile.HarborId) ? _Session.Settings.HarborId : fromFile.HarborId;
            if (!_Session.ApplySettings(fromFile, out List<string> errors))
            {
                SetMessage(HarborText.T("The settings file has problems; nothing was applied:\n{{problems}}", "problems", String.Join("\n", errors)), true);
                return;
            }

            Load(_Session.Settings);
            SetMessage(HarborText.T("Reloaded from {{path}}.", "path", HarborAppSettings.DefaultPath()), false);
        }

        private void OpenFile()
        {
            SettingsFileStore.WriteIfMissing(HarborAppSettings.DefaultPath(), _Session.Settings.Save);
            if (!PlatformShell.OpenInTextEditor(HarborAppSettings.DefaultPath(), out string? error))
                SetMessage(HarborText.T("Could not open the file: {{error}}", "error", error), true);
            else
                SetMessage("Opened in your editor. Click Reload from File after saving it there.", false);
        }

        private void RevealFile()
        {
            SettingsFileStore.WriteIfMissing(HarborAppSettings.DefaultPath(), _Session.Settings.Save);
            if (!PlatformShell.Reveal(HarborAppSettings.DefaultPath(), out string? error))
                SetMessage(HarborText.T("Could not show the file: {{error}}", "error", error), true);
        }

        private void SetPairMessage(string? text, bool isError)
        {
            // Beside the buttons: the message at the end of the page is out of sight from there.
            HarborUi.SetMessage(_PairMessage, text, isError);
            _PairMessage.IsVisible = !String.IsNullOrEmpty(text);
        }

        private void SetMessage(string? text, bool isError)
        {
            HarborUi.SetMessage(_Message, text, isError);
        }

        #endregion
    }
}
