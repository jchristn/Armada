namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;
    using Armada.Client;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Asks the person at this computer to sign in to the Admiral, or, for an act that needs fresh proof, for the password
    /// again. Nothing typed here is stored.
    /// </summary>
    public class HarborSignInDialog : Window
    {
        #region Private-Members

        private readonly HarborPersonSession? _Person;
        private readonly TextBox _Email = new TextBox { PlaceholderText = "you@company.com" };
        private readonly ComboBox _Tenant = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly TextBox _Password = new TextBox { PasswordChar = '\u2022' };
        private readonly TextBox _Code = new TextBox { PasswordChar = '\u2022', PlaceholderText = "Instead of the email and password" };
        private readonly StackPanel _TenantRow = new StackPanel { Spacing = 4, IsVisible = false };
        private readonly TextBlock _Error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        private readonly Button _Submit;
        private List<TenantListEntry> _Tenants = new List<TenantListEntry>();
        private string _LookedUp = String.Empty;
        private string? _Answer = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="person">The session to sign in, or null to ask only for the password.</param>
        public HarborSignInDialog(HarborPersonSession? person)
        {
            _Person = person;
            string title = person != null ? "Sign in to the Admiral" : "Enter your password again";
            Title = title;
            Width = 460;
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            StackPanel root = new StackPanel { Margin = new Avalonia.Thickness(20), Spacing = 12 };
            root.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold });
            root.Children.Add(HarborUi.Note(person != null
                ? "Pairing this Harbor, changing the Admiral's settings, restarting it and managing logins is done in your name, not with this Harbor's own credential. Harbor also counts what waits for you in the tray. It keeps the session until it quits."
                : "This needs proof that you are present. You are asked again after a while without such an act."));
            if (person != null)
            {
                AddRow(root, "Email", _Email);
                _TenantRow.Children.Add(new TextBlock { Text = "Tenant", FontWeight = FontWeight.SemiBold });
                _TenantRow.Children.Add(_Tenant);
                AutomationProperties.SetName(_Tenant, "Tenant");
                root.Children.Add(_TenantRow);
            }

            AddRow(root, "Password", _Password);
            if (person != null) AddRow(root, "One-time code", _Code);
            root.Children.Add(_Error);

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right };
            Button cancel = new Button { Content = "Cancel", IsCancel = true };
            cancel.Click += (sender, args) => Close();
            _Submit = new Button { Content = person != null ? "Sign in" : "Continue", IsDefault = true };
            // The step that goes on is the primary action, as on the dashboard (and Enter presses it).
            _Submit.Classes.Add("accent");
            _Submit.Click += (sender, args) => _ = SubmitAsync();
            buttons.Children.Add(cancel);
            buttons.Children.Add(_Submit);
            root.Children.Add(buttons);
            Content = root;
            Opened += (sender, args) => (person != null ? _Email : _Password).Focus();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Sign in when nobody is yet.
        /// </summary>
        /// <param name="owner">Owner window, or null.</param>
        /// <param name="person">Session to sign in.</param>
        /// <returns>True when a person is signed in.</returns>
        /// <exception cref="ArgumentNullException">person is null.</exception>
        public static async Task<bool> EnsureAsync(Window? owner, HarborPersonSession person)
        {
            if (person == null) throw new ArgumentNullException(nameof(person));
            if (!person.IsSignedIn) await HarborDialog.ShowAsync(new HarborSignInDialog(person), owner).ConfigureAwait(true);
            return person.IsSignedIn;
        }

        /// <summary>
        /// Ask for the password again.
        /// </summary>
        /// <param name="owner">Owner window, or null.</param>
        /// <returns>The password, or null when the person gave up.</returns>
        public static async Task<string?> AskPasswordAsync(Window? owner)
        {
            HarborSignInDialog dialog = new HarborSignInDialog(null);
            await HarborDialog.ShowAsync(dialog, owner).ConfigureAwait(true);
            return dialog._Answer;
        }

        #endregion

        #region Private-Methods

        private static void AddRow(StackPanel root, string label, TextBox input)
        {
            StackPanel row = new StackPanel { Spacing = 4 };
            row.Children.Add(new TextBlock { Text = label, FontWeight = FontWeight.SemiBold });
            row.Children.Add(input);
            AutomationProperties.SetName(input, label);
            root.Children.Add(row);
        }

        private async Task SubmitAsync()
        {
            if (_Person == null)
            {
                if (String.IsNullOrEmpty(_Password.Text)) return;
                _Answer = _Password.Text;
                Close();
                return;
            }

            _Submit.IsEnabled = false;
            HarborUi.SetMessage(_Error, null, false);
            try
            {
                string? problem = await SignInAsync(_Person).ConfigureAwait(true);
                if (_Person.IsSignedIn) Close();
                else HarborUi.SetMessage(_Error, problem, true);
            }
            finally
            {
                _Submit.IsEnabled = true;
            }
        }

        private async Task<string?> SignInAsync(HarborPersonSession person)
        {
            string code = (_Code.Text ?? String.Empty).Trim();
            if (code.Length > 0) return Problem(await person.SignInAsync(new AuthenticateRequest { Code = code }).ConfigureAwait(true));

            string email = (_Email.Text ?? String.Empty).Trim();
            if (email.Length == 0 || String.IsNullOrEmpty(_Password.Text)) return "Enter your email and password, or a one-time code.";
            if (!String.Equals(email, _LookedUp, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    _Tenants = await person.LookupTenantsAsync(email).ConfigureAwait(true);
                }
                catch (ArmadaApiException ex)
                {
                    return HarborText.T("Could not look up the tenants of this email: {{error}}", "error", HarborUi.ApiErrorDetail(ex));
                }

                _LookedUp = email;
                _Tenant.ItemsSource = _Tenants.ConvertAll(tenant => tenant.Name);
                _Tenant.SelectedIndex = _Tenants.Count == 1 ? 0 : -1;
                _TenantRow.IsVisible = _Tenants.Count > 1;
            }

            if (_Tenants.Count == 0) return "No tenants found for this email.";
            if (_Tenant.SelectedIndex < 0) return "This email belongs to more than one tenant. Choose one.";
            AuthenticateRequest request = new AuthenticateRequest { TenantId = _Tenants[_Tenant.SelectedIndex].Id, Email = email, Password = _Password.Text };
            return Problem(await person.SignInAsync(request).ConfigureAwait(true));
        }

        private static string? Problem(ServerMessage? message)
        {
            return message == null ? null : HarborText.Say(message);
        }

        #endregion
    }
}
