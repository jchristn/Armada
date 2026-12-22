namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading.Tasks;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;

    /// <summary>
    /// Asks for a secret's value, and for a new secret its name and kind. The value goes to this computer's store only.
    /// </summary>
    public class HarborSecretDialog : Window
    {
        #region Private-Members

        private static readonly SecretKindEnum[] _Kinds = { SecretKindEnum.Token, SecretKindEnum.Password, SecretKindEnum.RegistryKey, SecretKindEnum.File, SecretKindEnum.KeyPair, SecretKindEnum.SigningKey, SecretKindEnum.WebhookSecret, SecretKindEnum.Other };
        private readonly bool _IsNew;
        private readonly Func<HarborSecretDialog, Task<string?>> _Save;
        private readonly TextBox _Name = new TextBox { PlaceholderText = "npm.publish" };
        private readonly ComboBox _Kind = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly TextBox _Value = new TextBox { PasswordChar = '\u2022' };
        private readonly TextBox _Expires = new TextBox { PlaceholderText = "2027-03-31, or leave empty" };
        private readonly TextBlock _Error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        private readonly Button _Submit;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Parameterless constructor for the Avalonia runtime loader / previewer.
        /// </summary>
        public HarborSecretDialog() : this(null, dialog => Task.FromResult<string?>(null))
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="record">The secret whose value is entered, or null for a new secret.</param>
        /// <param name="save">Saves what was typed. Gives the problem to show, or null when it is done.</param>
        /// <exception cref="ArgumentNullException">save is null.</exception>
        public HarborSecretDialog(HostSecretRecord? record, Func<HarborSecretDialog, Task<string?>> save)
        {
            _IsNew = record == null;
            _Save = save ?? throw new ArgumentNullException(nameof(save));
            string title = record == null ? HarborText.T("Add a secret to this computer") : record.Protected == null ? HarborText.T("Enter the value of {{name}}", "name", record.Name) : HarborText.T("Replace the value of {{name}}", "name", record.Name);
            Title = title;
            Width = 460;
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            StackPanel root = new StackPanel { Margin = new Avalonia.Thickness(20), Spacing = 12 };
            root.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            string note = HarborText.T("The value stays on this computer, encrypted. The Admiral learns that it is here and when it expires, never what it is.");
            if (record?.Protected != null) note += " " + HarborText.T("The old value is gone once this is saved.");
            root.Children.Add(HarborUi.Note(note));
            if (_IsNew)
            {
                List<string> kinds = new List<string>();
                foreach (SecretKindEnum kind in _Kinds) kinds.Add(HarborSecretsView.KindName(kind));
                _Kind.ItemsSource = kinds;
                _Kind.SelectedIndex = 0;
                AddRow(root, "Name", _Name);
                AddRow(root, "Kind", _Kind);
            }

            AddRow(root, "Value", _Value);
            AddRow(root, "Expires", _Expires);
            root.Children.Add(_Error);

            Button cancel = new Button { Content = "Cancel", IsCancel = true };
            cancel.Click += (sender, args) => Close();
            _Submit = new Button { Content = record == null ? "Add secret" : "Save value", IsDefault = true };
            // The step that goes on is the primary action, as on the dashboard (and Enter presses it).
            _Submit.Classes.Add("accent");
            _Submit.Click += (sender, args) => _ = SubmitAsync();
            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(cancel);
            buttons.Children.Add(_Submit);
            root.Children.Add(buttons);
            Content = root;
            Opened += (sender, args) => (_IsNew ? _Name : _Value).Focus();
            // The typed value does not stay in the window after Cancel, an error or closing it.
            Closed += (sender, args) => _Value.Text = String.Empty;
        }

        #endregion

        #region Public-Members

        /// <summary>
        /// The name that was typed.
        /// </summary>
        public string SecretName
        {
            get { return (_Name.Text ?? String.Empty).Trim(); }
        }

        /// <summary>
        /// The kind that was chosen.
        /// </summary>
        public SecretKindEnum Kind
        {
            get { return _Kinds[Math.Max(0, _Kind.SelectedIndex)]; }
        }

        /// <summary>
        /// The value that was typed.
        /// </summary>
        public string Value
        {
            get { return _Value.Text ?? String.Empty; }
        }

        /// <summary>
        /// When it expires, in UTC, or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; private set; } = null;

        #endregion

        #region Private-Methods

        private static void AddRow(StackPanel root, string label, Control input)
        {
            StackPanel row = new StackPanel { Spacing = 4 };
            row.Children.Add(new TextBlock { Text = label, FontWeight = FontWeight.SemiBold });
            row.Children.Add(input);
            AutomationProperties.SetName(input, label);
            root.Children.Add(row);
        }

        private async Task SubmitAsync()
        {
            ExpiresUtc = null;
            string expires = (_Expires.Text ?? String.Empty).Trim();
            if (expires.Length > 0)
            {
                if (!DateTime.TryParseExact(expires, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal, out DateTime at))
                {
                    HarborUi.SetMessage(_Error, "Write the expiry as a date such as 2027-03-31.", true);
                    return;
                }

                ExpiresUtc = at;
            }

            if (_IsNew && SecretName.Length == 0)
            {
                HarborUi.SetMessage(_Error, "Give the secret a name.", true);
                return;
            }

            _Submit.IsEnabled = false;
            HarborUi.SetMessage(_Error, null, false);
            try
            {
                string? problem = await _Save(this).ConfigureAwait(true);
                if (problem != null)
                {
                    HarborUi.SetMessage(_Error, problem, true);
                    return;
                }

                _Value.Text = String.Empty;
                Close();
            }
            finally
            {
                _Submit.IsEnabled = true;
            }
        }

        #endregion
    }
}
