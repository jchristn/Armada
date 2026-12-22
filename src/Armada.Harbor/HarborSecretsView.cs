namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;
    using Avalonia.Threading;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Security;

    /// <summary>
    /// The Secrets tab of the Status window (AG-8.33): the secrets that live only on this computer, with their expiry and last
    /// use. A person adds, replaces and removes values here, and shows one after unlocking the computer.
    /// </summary>
    public class HarborSecretsView : UserControl
    {
        #region Private-Members

        private const int _ShownSeconds = 30;
        private readonly HarborSession _Session;
        private readonly HostSecretStore _Store;
        private readonly HostUnlock _Unlock = new HostUnlock();
        private readonly TextBlock _Message;
        private readonly StackPanel _Rows = new StackPanel { Spacing = 12 };
        private readonly DispatcherTimer _Timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        private string? _ShownId = null;
        private string? _ShownValue = null;
        private DateTime _ShownUntilUtc = DateTime.MinValue;
        private string _Rendered = String.Empty;
        private bool _Busy = false;
        private Secret? _Created = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="session">Harbor session.</param>
        /// <exception cref="ArgumentNullException">session is null.</exception>
        public HarborSecretsView(HarborSession session)
        {
            _Session = session ?? throw new ArgumentNullException(nameof(session));
            _Store = HarborAppSettings.OpenHeldSecrets();
            _Message = HarborUi.Note("");
            _Message.IsVisible = false;
            StackPanel body = new StackPanel { Spacing = 10 };
            body.Children.Add(_Message);
            body.Children.Add(_Rows);
            TextBlock about = new TextBlock
            {
                Text = "These values are only on this computer, encrypted under a key in its credential store. The Admiral knows their names, when they were entered and when they expire. Back them up where you got them: nobody can get a value back from the Admiral."
            };
            Content = HarborUi.Page(
                HarborUi.Card("Secrets on this computer", body, HarborUi.Button("Add secret", () => _ = AddAsync(), "Create a secret at the Admiral whose value stays on this computer")),
                HarborUi.Notice(about));
            _Timer.Tick += (sender, args) => _ = RenderAsync(false);
            AttachedToVisualTree += (sender, args) =>
            {
                _ = RenderAsync(true);
                _Timer.Start();
            };
            DetachedFromVisualTree += (sender, args) =>
            {
                _Timer.Stop();
                Hide();
            };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The name of a kind, for a person.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>The name.</returns>
        public static string KindName(SecretKindEnum kind)
        {
            switch (kind)
            {
                case SecretKindEnum.Token: return HarborText.T("Token of another system");
                case SecretKindEnum.RegistryKey: return HarborText.T("Registry key");
                case SecretKindEnum.KeyPair: return HarborText.T("Key pair");
                case SecretKindEnum.SigningKey: return HarborText.T("Signing key");
                case SecretKindEnum.WebhookSecret: return HarborText.T("Webhook secret");
                case SecretKindEnum.PeerCredential: return HarborText.T("Credential of a peer");
                default: return kind.ToString();
            }
        }

        #endregion

        #region Private-Methods

        private async Task RenderAsync(bool force)
        {
            if (_ShownId != null && DateTime.UtcNow >= _ShownUntilUtc)
            {
                Hide();
                force = true;
            }

            List<HostSecretRecord> records;
            try
            {
                records = await _Store.ListAsync().ConfigureAwait(true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                HarborUi.SetMessage(_Message, ex.Message, true);
                return;
            }

            // Drawn again only when something changed, so that focus stays where it is.
            string state = System.Text.Json.JsonSerializer.Serialize(records);
            if (!force && state == _Rendered) return;
            _Rendered = state;
            _Rows.Children.Clear();
            if (records.Count == 0)
                _Rows.Children.Add(HarborUi.Note("No secret lives on this computer yet. Add one here, or create one in the dashboard under Settings > Security > Vault for this Harbor and enter its value here."));
            foreach (HostSecretRecord record in records) _Rows.Children.Add(Row(record));
        }

        private Control Row(HostSecretRecord record)
        {
            StackPanel text = new StackPanel { Spacing = 2 };
            text.Children.Add(Verbatim(new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap }, record.Name));
            text.Children.Add(HarborUi.Secondary(Verbatim(new TextBlock { TextWrapping = TextWrapping.Wrap }, Describe(record))));
            if (_ShownId == record.SecretId && _ShownValue != null)
                text.Children.Add(Verbatim(new SelectableTextBlock { FontFamily = new FontFamily("Menlo, Consolas, monospace"), TextWrapping = TextWrapping.Wrap }, _ShownValue));
            StackPanel buttons = HarborUi.ButtonRow();
            if (record.Listed) buttons.Children.Add(HarborUi.Button(record.Protected == null ? "Enter value" : "Replace value", () => _ = EnterAsync(record)));
            if (record.Protected != null)
            {
                buttons.Children.Add(_ShownId == record.SecretId ? HarborUi.Button("Hide", () => { Hide(); _ = RenderAsync(true); }) : HarborUi.Button("Show", () => _ = ShowAsync(record), "Asks you to unlock this computer"));
                buttons.Children.Add(HarborUi.Button("Remove", () => _ = RemoveAsync(record), "Delete the value from this computer"));
            }

            buttons.IsEnabled = !_Busy;
            StackPanel row = new StackPanel { Spacing = 6 };
            row.Children.Add(text);
            row.Children.Add(buttons);
            return row;
        }

        private static TextBlock Verbatim(TextBlock block, string text)
        {
            HarborText.SetVerbatim(block, true);
            block.Text = text;
            return block;
        }

        private static string Describe(HostSecretRecord record)
        {
            List<string> parts = new List<string> { KindName(record.Kind) };
            if (!record.Listed) parts.Add(HarborText.T("the Admiral no longer lists it, so no run gets it"));
            if (record.Protected == null) parts.Add(HarborText.T("no value yet"));
            else if (record.ValueSetUtc != null) parts.Add(HarborText.T("entered {{time}}", "time", HarborUi.LocalTime(record.ValueSetUtc.Value)));
            if (record.ExpiresUtc != null) parts.Add(record.ExpiresUtc <= DateTime.UtcNow ? HarborText.T("expired {{time}}", "time", HarborUi.LocalTime(record.ExpiresUtc.Value)) : HarborText.T("expires {{time}}", "time", HarborUi.LocalTime(record.ExpiresUtc.Value)));
            if (record.Protected != null) parts.Add(record.LastUsedUtc == null ? HarborText.T("not used yet") : HarborText.T("last used {{time}}", "time", HarborUi.LocalTime(record.LastUsedUtc.Value)));
            return String.Join(" \u2022 ", parts) + (String.IsNullOrWhiteSpace(record.Description) ? "" : "\n" + record.Description);
        }

        private Window? Owner
        {
            get { return TopLevel.GetTopLevel(this) as Window; }
        }

        private async Task AddAsync()
        {
            if (!await HarborSignInDialog.EnsureAsync(Owner, _Session.Person).ConfigureAwait(true)) return;
            _Created = null;
            await HarborDialog.ShowAsync(new HarborSecretDialog(null, SaveNewAsync), Owner).ConfigureAwait(true);
            _Created = null;
            await RenderAsync(true).ConfigureAwait(true);
        }

        private async Task<string?> SaveNewAsync(HarborSecretDialog dialog)
        {
            try
            {
                // Checked before anything is created at the Admiral.
                Armada.Core.Services.Secrets.SecretRules.CheckWrittenValue(dialog.Value);
                using (ArmadaClient? client = _Session.Person.CreateClient())
                {
                    if (client == null) return HarborText.T("Sign in to the Admiral first.");
                    // A second try after a local failure (the value could not be sealed, say) goes on with the secret the
                    // first try created, instead of asking the Admiral for one with a name it already has.
                    Secret? secret = _Created != null && String.Equals(_Created.Name, dialog.SecretName, StringComparison.OrdinalIgnoreCase) ? _Created
                        : await client.Secrets.CreateAsync(new SecretWriteRequest { Name = dialog.SecretName, Kind = dialog.Kind, HarborId = _Session.Settings.HarborId }).ConfigureAwait(true);
                    if (secret == null) return HarborText.T("The Admiral did not answer.");
                    _Created = secret;
                    await _Store.AddAsync(new HarborHeldSecretInfo { SecretId = secret.Id, Name = secret.Name, Kind = secret.Kind }).ConfigureAwait(true);
                    return await SaveValueAsync(secret.Id, secret.Name, dialog).ConfigureAwait(true);
                }
            }
            catch (ArmadaApiException ex)
            {
                return HarborUi.ApiErrorDetail(ex);
            }
            catch (Exception ex) when (IsExpected(ex) || ex is System.Net.Http.HttpRequestException || ex is OperationCanceledException)
            {
                return ex.Message;
            }
        }

        private async Task EnterAsync(HostSecretRecord record)
        {
            await HarborDialog.ShowAsync(new HarborSecretDialog(record, dialog => SaveValueAsync(record.SecretId, record.Name, dialog)), Owner).ConfigureAwait(true);
            await RenderAsync(true).ConfigureAwait(true);
        }

        private async Task<string?> SaveValueAsync(string secretId, string name, HarborSecretDialog dialog)
        {
            try
            {
                if (!await _Store.SetAsync(secretId, dialog.Value, dialog.ExpiresUtc).ConfigureAwait(true)) return HarborText.T("The Admiral no longer lists this secret.");
                Hide();
                HarborUi.SetMessage(_Message, HarborText.T("Stored the value of {{name}} on this computer.", "name", name), false);
                return null;
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                return ex.Message;
            }
        }

        private async Task RemoveAsync(HostSecretRecord record)
        {
            bool confirmed = await HarborDialog.ConfirmAsync(Owner, HarborText.T("Remove the value of {{name}}?", "name", record.Name),
                "It is deleted from this computer and exists nowhere else in Armada. Work that needs it stops until a value is entered again.", "Remove").ConfigureAwait(true);
            if (!confirmed) return;
            try
            {
                await _Store.RemoveAsync(record.SecretId).ConfigureAwait(true);
                HarborUi.SetMessage(_Message, HarborText.T("Removed the value of {{name}}.", "name", record.Name), false);
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                HarborUi.SetMessage(_Message, ex.Message, true);
            }

            await RenderAsync(true).ConfigureAwait(true);
        }

        private async Task ShowAsync(HostSecretRecord record)
        {
            if (_Busy) return;
            string? reason = await HarborReasonDialog.AskAsync(Owner, record.Name).ConfigureAwait(true);
            if (reason == null) return;
            _Busy = true;
            await RenderAsync(true).ConfigureAwait(true);
            try
            {
                if (!await _Unlock.AskAsync(HarborText.T("show the value of the secret {{name}}", "name", record.Name)).ConfigureAwait(true))
                {
                    HarborUi.SetMessage(_Message, "The value is not shown: this computer did not confirm that it is you.", true);
                    return;
                }

                string? value = await _Store.RevealAsync(record.SecretId, reason).ConfigureAwait(true);
                if (value == null)
                {
                    HarborUi.SetMessage(_Message, "The value cannot be read with this computer's key. Enter it again.", true);
                    return;
                }

                _ShownId = record.SecretId;
                _ShownValue = value;
                _ShownUntilUtc = DateTime.UtcNow.AddSeconds(_ShownSeconds);
                HarborUi.SetMessage(_Message, HarborText.T("The value of {{name}} is hidden again in {{seconds}} seconds.", "name", record.Name, "seconds", _ShownSeconds), false);
            }
            catch (Exception ex) when (IsExpected(ex) || ex is InvalidOperationException)
            {
                HarborUi.SetMessage(_Message, ex.Message, true);
            }
            finally
            {
                _Busy = false;
                await RenderAsync(true).ConfigureAwait(true);
            }
        }

        private void Hide()
        {
            if (_ShownId == null) return;
            _ShownId = null;
            _ShownValue = null;
            HarborUi.SetMessage(_Message, null, false);
        }

        private static bool IsExpected(Exception ex)
        {
            return ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException || ex is MasterKeyUnavailableException;
        }

        #endregion
    }
}
