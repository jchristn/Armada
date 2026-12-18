namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;

    /// <summary>
    /// Account/host limits under Activity, with captain-scoped capture and expiring cooldown. Snapshots are grouped by
    /// the runtime login of the captains that reported them (ML-8.5), with captains on the host default login last.
    /// </summary>
    public class UsageLimitsScreen : OpsDetailScreen
    {
        private readonly string? _CaptainId;
        private readonly OpsDocumentView _Usage = new OpsDocumentView();
        private List<UsageSnapshotView>? _Views;
        private int _Page = 1;
        private int _Pages = 1;
        private bool _Capturing;
        private DateTime _NextEligible;
        private string? _Message;
        private Dictionary<string, RuntimeLoginSummary> _LoginByCaptain = new Dictionary<string, RuntimeLoginSummary>(StringComparer.Ordinal);

        /// <summary>Create a limits view. The captainId query opens one captain's accounts.</summary>
        public UsageLimitsScreen(RouteMatch route, TuiContext context) : base(route, context, "UsageLimitsScreen", "Limits")
        {
            _CaptainId = route.Query.TryGetValue("captainId", out string? id) ? id : null;
            _Usage.Builder = BuildDocument;
            AddPanel("usage", "Usage", _Usage);
            OpsScreenAction captureAction = Action("capture", "Capture now", Capture, "c", () => !String.IsNullOrEmpty(_CaptainId) && (Context.Session.IsGlobalAdmin || Context.Session.IsTenantAdmin), true);
            captureAction.EnabledWhen = () => !_Capturing && Context.Clock.UtcNow >= _NextEligible;
            captureAction.DynamicLabel = () => Context.Clock.UtcNow < _NextEligible ? "Capture cooldown" : "Capture now";
            Action("previous", "Previous", () => { _Page--; Load(); }, "[", () => _Page > 1, true);
            Action("next", "Next", () => { _Page++; Load(); }, "]", () => _Page < _Pages, true);
            SubscribeCoalesced("usage.snapshot", Load);
            SubscribeCoalesced("captain.changed", LoadLogins);
            SubscribeCoalesced("login.changed", LoadLogins);
            LoadLogins();
            Load();
        }
        /// <inheritdoc />
        public override void Load()
        {
            Call((client, token) => client.Usage.GetLatestAsync(new UsageQuery { CaptainId = _CaptainId, MaxResults = 25, Skip = (_Page - 1) * 25 }, token), result =>
            {
                _Views = result?.Objects ?? new List<UsageSnapshotView>();
                _Pages = ArmadaPaging.Window(_Page, 25, result?.TotalRecords ?? 0).TotalPages;
                Loaded = true; LoadError = null; _Message = null; Heading = Tr("Limits");
                _Usage.Invalidate();
            }, null, error => { Loaded = true; Heading = Tr("Limits"); _Message = FailureText.Of(Context.Loc, "Usage could not be loaded.", error); _Usage.Invalidate(); });
        }
        private OpsDocument BuildDocument(OpsDocument doc)
        {
            List<UsageLoginGroup> groups = UsageLoginGrouping.Group(_Views, _LoginByCaptain);
            if (_Views == null || _Views.Count == 0 || _Message != null || (groups.Count == 1 && groups[0].Login == null))
                return UsagePresentation.Build(doc, _Views, _Message, Context.Clock.UtcNow);
            foreach (UsageLoginGroup group in groups)
            {
                doc.Section(UsageLoginGrouping.Title(group, Tr));
                UsagePresentation.Build(doc, group.Views, null, Context.Clock.UtcNow);
            }

            return doc;
        }

        private void LoadLogins()
        {
            Call((client, token) => ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), client.Captains.ListAsync, token), result =>
            {
                Dictionary<string, RuntimeLoginSummary> map = new Dictionary<string, RuntimeLoginSummary>(StringComparer.Ordinal);
                foreach (Captain captain in result?.Objects ?? new List<Captain>())
                    if (captain.Login != null) map[captain.Id] = captain.Login;
                _LoginByCaptain = map;
                _Usage.Invalidate();
            }, null, error => { });
        }

        private void Capture()
        {
            if (_Capturing || Context.Clock.UtcNow < _NextEligible) return;
            _Capturing = true;
            Call((client, token) => client.Usage.CaptureCaptainAsync(_CaptainId!, null, token), receipt =>
            {
                _Capturing = false;
                _NextEligible = receipt?.NextEligibleUtc ?? (receipt?.Status == "Passive" ? DateTime.MinValue : Context.Clock.UtcNow.AddSeconds(60));
                _Message = Tr(receipt?.Status == "Passive" ? "Fresh" : "Capture queued");
                _Usage.Invalidate();
            }, null, error =>
            {
                _Capturing = false;
                if (error is ArmadaApiException api && api.StatusCode == 429) { _NextEligible = UsageCooldown.Resolve(api, Context.Clock.UtcNow); _Message = Tr("Capture cooldown"); }
                else _Message = Tr("Capture failed") + ": " + error.Message;
                _Usage.Invalidate();
            });
        }
    }
}
