namespace Armada.Harbor
{
    using System;
    using Armada.Core.Harbor;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;

    /// <summary>
    /// The banner that says a freeze holds work on this computer, with a button to the dashboard's list of freezes. Hidden while
    /// nothing is frozen.
    /// </summary>
    public class HarborFreezeBanner : Border
    {
        private readonly TextBlock _Title = new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        private readonly TextBlock _Detail = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap };
        private readonly Button _Open;
        private string? _Link = null;

        /// <summary>
        /// Raised with the dashboard page to open.
        /// </summary>
        public event Action<string>? OpenLink;

        /// <summary>
        /// Instantiate, hidden.
        /// </summary>
        public HarborFreezeBanner()
        {
            IsVisible = false;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(10, 8);
            Bind(BorderBrushProperty, this.GetResourceObservable("HarborWarningBrush"));
            _Title.Bind(TextBlock.ForegroundProperty, _Title.GetResourceObservable("HarborWarningBrush"));
            _Detail.Bind(TextBlock.ForegroundProperty, _Detail.GetResourceObservable("HarborTextBrush"));
            AutomationProperties.SetLiveSetting(_Title, AutomationLiveSetting.Polite);

            _Open = HarborUi.Button("See Freezes", () =>
            {
                if (_Link != null) OpenLink?.Invoke(_Link);
            }, "See in the dashboard what is frozen, who froze it and why. A person releases it there.");
            _Open.VerticalAlignment = VerticalAlignment.Center;

            StackPanel text = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(_Title);
            text.Children.Add(_Detail);
            Grid row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
            row.Children.Add(text);
            Grid.SetColumn(_Open, 1);
            row.Children.Add(_Open);
            Child = row;
        }

        /// <summary>
        /// Show a notice, or hide the banner.
        /// </summary>
        /// <param name="notice">The notice, or null when nothing is frozen.</param>
        public void Show(HarborFreezeNotice? notice)
        {
            IsVisible = notice != null;
            _Link = notice?.DashboardLink;
            _Open.IsVisible = _Link != null;
            if (notice == null) return;
            _Title.Text = HarborText.Say(notice.TitleMessage);
            _Detail.Text = HarborText.Say(notice.DetailMessage);
        }
    }
}
