namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using Armada.Core.Hosting;
    using Avalonia.Controls;
    using Avalonia.Interactivity;
    using Avalonia.Layout;

    /// <summary>
    /// The About Armada Harbor window: version, links (GitHub, changelog, issues, Discord), identity, and the paths Harbor uses. Framework code-behind (partial
    /// class as Avalonia requires).
    /// </summary>
    public partial class AboutWindow : Window
    {
        #region Private-Members

        private readonly IHarborMenuHost? _Host;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Parameterless constructor for the Avalonia runtime XAML loader / previewer.
        /// </summary>
        public AboutWindow() : this(new HarborAppSettings(), null, null)
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Harbor settings.</param>
        /// <param name="admiral">Local Admiral paths, or null when not resolved.</param>
        /// <param name="host">Menu host, for Copy Diagnostics; null hides nothing but makes the button a no-op.</param>
        public AboutWindow(HarborAppSettings settings, LocalAdmiralInfo? admiral, IHarborMenuHost? host)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            _Host = host;
            InitializeComponent();

            VersionText.Text = "Version " + HarborDiagnostics.Version();

            AddText(HarborGrid, "Name", settings.Name);
            AddValue(HarborGrid, "Harbor ID", new CopyableIdText(settings.HarborId, "Harbor ID") { HorizontalAlignment = HorizontalAlignment.Left });
            AddValue(HarborGrid, "Admiral address", new UrlTextBox(settings.ServerLinkUrl, "Admiral address", true));

            AddText(EnvironmentGrid, "Harbor settings", HarborAppSettings.DefaultPath());
            AddText(EnvironmentGrid, "Armada data", admiral == null ? "-" : admiral.DataDirectory + (admiral.IsLocal ? "" : " (not available: " + admiral.Reason.TrimEnd('.') + ")"));
            AddText(EnvironmentGrid, ".NET", RuntimeInformation.FrameworkDescription);
            AddText(EnvironmentGrid, "OS", RuntimeInformation.OSDescription);
        }

        #endregion

        #region Private-Methods

        private void AddText(Grid grid, string label, string value)
        {
            SelectableTextBlock text = new SelectableTextBlock { Text = value, TextWrapping = Avalonia.Media.TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Top };
            text.Bind(SelectableTextBlock.ForegroundProperty, text.GetResourceObservable("HarborSecondaryTextBrush"));
            AddValue(grid, label, text, VerticalAlignment.Top);
        }

        private void AddValue(Grid grid, string label, Control value, VerticalAlignment labelAlignment = VerticalAlignment.Center)
        {
            int row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            TextBlock labelBlock = new TextBlock { Text = label, FontWeight = Avalonia.Media.FontWeight.SemiBold, VerticalAlignment = labelAlignment };
            Grid.SetRow(labelBlock, row);
            Grid.SetColumn(labelBlock, 0);
            grid.Children.Add(labelBlock);

            Grid.SetRow(value, row);
            Grid.SetColumn(value, 1);
            grid.Children.Add(value);
        }

        private void OpenLink(string url, string what)
        {
            if (PlatformShell.Open(url, out string? error))
            {
                ErrorText.IsVisible = false;
                return;
            }

            ErrorText.Text = "Could not open " + what + ": " + (error ?? "unknown error") + ". The address is " + url + ".";
            ErrorText.IsVisible = true;
        }

        private void OnGitHubClick(object? sender, RoutedEventArgs e)
        {
            OpenLink(HarborLinks.Repository, "GitHub");
        }

        private void OnChangelogClick(object? sender, RoutedEventArgs e)
        {
            OpenLink(HarborLinks.Changelog, "the changelog");
        }

        private void OnReportIssueClick(object? sender, RoutedEventArgs e)
        {
            OpenLink(HarborLinks.ReportIssue, "the issue tracker");
        }

        private void OnDiscordClick(object? sender, RoutedEventArgs e)
        {
            OpenLink(HarborLinks.Discord, "the Discord server");
        }

        private void OnCopyDiagnosticsClick(object? sender, RoutedEventArgs e)
        {
            if (_Host != null && _Host.CanExecute(HarborMenuCommandEnum.CopyDiagnostics))
                _Host.Execute(HarborMenuCommandEnum.CopyDiagnostics);
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e)
        {
            Close();
        }

        #endregion
    }
}
