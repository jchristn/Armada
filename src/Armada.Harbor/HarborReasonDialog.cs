namespace Armada.Harbor
{
    using System;
    using System.Threading.Tasks;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;

    /// <summary>
    /// Asks why a secret's value is shown. The reason goes to the Admiral's record of reveals.
    /// </summary>
    public class HarborReasonDialog : Window
    {
        private readonly TextBox _Reason = new TextBox { PlaceholderText = "Setting it up in the registry's site" };
        private string? _Answer = null;

        /// <summary>
        /// Parameterless constructor for the Avalonia runtime loader / previewer.
        /// </summary>
        public HarborReasonDialog() : this("")
        {
        }

        private HarborReasonDialog(string name)
        {
            Title = HarborText.T("Show the value of {{name}}", "name", name);
            Width = 460;
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            StackPanel root = new StackPanel { Margin = new Avalonia.Thickness(20), Spacing = 12 };
            root.Children.Add(new TextBlock { Text = Title, FontSize = 16, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            root.Children.Add(HarborUi.Note("This computer asks you to unlock it next. The Admiral records that the value was shown, when and why, and never the value."));
            root.Children.Add(new TextBlock { Text = "Reason", FontWeight = FontWeight.SemiBold });
            AutomationProperties.SetName(_Reason, "Reason");
            root.Children.Add(_Reason);
            Button cancel = new Button { Content = "Cancel", IsCancel = true };
            cancel.Click += (sender, args) => Close();
            Button submit = new Button { Content = "Continue", IsDefault = true, IsEnabled = false };
            // The step that goes on is the primary action, as on the dashboard (and Enter presses it).
            submit.Classes.Add("accent");
            submit.Click += (sender, args) =>
            {
                _Answer = (_Reason.Text ?? String.Empty).Trim();
                Close();
            };
            _Reason.TextChanged += (sender, args) => submit.IsEnabled = !String.IsNullOrWhiteSpace(_Reason.Text);
            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(cancel);
            buttons.Children.Add(submit);
            root.Children.Add(buttons);
            Content = root;
            Opened += (sender, args) => _Reason.Focus();
        }

        /// <summary>
        /// Ask.
        /// </summary>
        /// <param name="owner">Owner window, or null.</param>
        /// <param name="name">Name of the secret.</param>
        /// <returns>The reason, or null when the person gave up.</returns>
        public static async Task<string?> AskAsync(Window? owner, string name)
        {
            HarborReasonDialog dialog = new HarborReasonDialog(name);
            await HarborDialog.ShowAsync(dialog, owner).ConfigureAwait(true);
            return String.IsNullOrEmpty(dialog._Answer) ? null : dialog._Answer;
        }
    }
}
