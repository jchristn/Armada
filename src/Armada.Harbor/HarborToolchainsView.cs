namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Avalonia.Controls;
    using Avalonia.Media;
    using Armada.Client;
    using Armada.Core.Services;
    using Armada.Core.Models;
    using Armada.Core.Services.Publishing;

    /// <summary>
    /// The tools on this computer that releases use, and whether the computer is kept for publishing.
    /// </summary>
    public class HarborToolchainsView : UserControl
    {
        #region Private-Members

        private readonly HarborSession _Session;
        private readonly Grid _Tools = HarborUi.DetailGrid();
        private readonly TextBlock _ToolMessage = HarborUi.Note("");
        private readonly TextBlock _HostState = HarborUi.Note("Sign in to the Admiral to see whether this computer is a publishing host.");
        private readonly TextBlock _HostMessage = HarborUi.Note("");
        private readonly Button _Check;
        private readonly Button _Mark;
        private bool _Read = false;
        private bool? _Publishing = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="session">Harbor session.</param>
        /// <exception cref="ArgumentNullException">session is null.</exception>
        public HarborToolchainsView(HarborSession session)
        {
            _Session = session ?? throw new ArgumentNullException(nameof(session));
            _Check = HarborUi.Button("Check again", () => _ = ReadToolsAsync(), "Ask every tool for its version");
            _Mark = HarborUi.Button("Show state", () => _ = HostAsync(), "Needs a signed-in admin of the Admiral");
            _HostMessage.IsVisible = false;
            _ToolMessage.IsVisible = false;
            StackPanel tools = new StackPanel { Spacing = 10 };
            tools.Children.Add(HarborUi.Help("Builds and releases that run here need the tools that their commands name."));
            tools.Children.Add(_Tools);
            tools.Children.Add(_ToolMessage);
            StackPanel host = new StackPanel { Spacing = 10 };
            host.Children.Add(HarborUi.Help("A publishing host is kept apart: work that receives no secret does not run on it."));
            host.Children.Add(_HostState);
            host.Children.Add(_HostMessage);
            Content = HarborUi.Page(HarborUi.Card("Tools on this computer", tools, _Check), HarborUi.Card("Publishing host", host, _Mark));
            AttachedToVisualTree += (sender, args) =>
            {
                if (_Read) return;
                _Read = true;
                _ = ReadToolsAsync();
            };
        }

        #endregion

        #region Private-Methods

        private async Task ReadToolsAsync()
        {
            _Check.IsEnabled = false;
            HarborUi.SetMessage(_ToolMessage, "Asking the tools for their versions...", false);
            try
            {
                // The rows are only shown here. A Harbor that never reached its Admiral has no id and may have no name yet.
                Harbor host = new Harbor();
                List<HostToolchain> found = await Task.Run(() => ToolchainService.ReadHostAsync(host, new LocalHostCommandExecutor(), OperatingSystem.IsWindows())).ConfigureAwait(true);
                _Tools.Children.Clear();
                _Tools.RowDefinitions.Clear();
                foreach (HostToolchain tool in found) HarborUi.AddRow(_Tools, tool.Tool, tool.Available ? tool.Version : HarborText.T("Not found"));
                int missing = found.Count(t => !t.Available);
                HarborUi.SetMessage(_ToolMessage, missing == 0 ? null : HarborText.T("{{missing}} of {{total}} are not on this computer. Install the ones your releases use.", "missing", missing, "total", found.Count), false);
            }
            catch (Exception ex)
            {
                // Nobody awaits this, so anything not shown here would leave the tab asking forever.
                HarborUi.SetMessage(_ToolMessage, ex.Message, true);
            }
            finally
            {
                _Check.IsEnabled = true;
            }
        }

        // The first press reads the state. Later presses change it, after a question.
        private async Task HostAsync()
        {
            if (String.IsNullOrEmpty(_Session.Settings.HarborId))
            {
                HarborUi.SetMessage(_HostMessage, "Connect this Harbor to its Admiral first.", true);
                return;
            }

            Window? owner = TopLevel.GetTopLevel(this) as Window;
            if (!await HarborSignInDialog.EnsureAsync(owner, _Session.Person).ConfigureAwait(true)) return;
            if (_Publishing != null)
            {
                bool confirmed = await HarborDialog.ConfirmAsync(owner, _Publishing.Value ? "Use this computer for all work again?" : "Keep this computer for publishing?",
                    _Publishing.Value ? "Work that receives no secret can run here again." : "Work that receives no secret no longer runs here. If this is your only Harbor, that work waits.", _Publishing.Value ? "Use for all work" : "Keep for publishing").ConfigureAwait(true);
                if (!confirmed) return;
            }

            _Mark.IsEnabled = false;
            try
            {
                using (ArmadaClient? client = _Session.Person.CreateClient())
                {
                    if (client == null) return;
                    Harbor? harbor = await client.Harbors.GetAsync(_Session.Settings.HarborId).ConfigureAwait(true);
                    if (harbor != null && _Publishing != null && harbor.PublishingHost == _Publishing)
                    {
                        harbor.PublishingHost = !_Publishing.Value;
                        harbor = await client.Harbors.UpdateAsync(harbor.Id, harbor).ConfigureAwait(true);
                    }

                    if (harbor == null)
                    {
                        HarborUi.SetMessage(_HostMessage, "The Admiral did not answer.", true);
                        return;
                    }

                    Show(harbor.PublishingHost);
                    HarborUi.SetMessage(_HostMessage, null, false);
                }
            }
            catch (ArmadaApiException ex)
            {
                HarborUi.SetMessage(_HostMessage, HarborUi.ApiErrorDetail(ex), true);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException)
            {
                HarborUi.SetMessage(_HostMessage, ex.Message, true);
            }
            finally
            {
                _Mark.IsEnabled = true;
            }
        }

        private void Show(bool publishing)
        {
            _Publishing = publishing;
            _HostState.Text = publishing ? "This computer is kept for publishing." : "This computer takes any work.";
            _Mark.Content = publishing ? "Use for all work" : "Keep for publishing";
        }

        #endregion
    }
}
