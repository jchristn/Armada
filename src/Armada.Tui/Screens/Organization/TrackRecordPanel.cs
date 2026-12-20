namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// How well an employee catches planted defects on each captain, how its findings fared and how its own work went. A rate
    /// shows its counts and its likely range, and what nobody measured is said in words. Not thread-safe; use on the UI thread.
    /// </summary>
    public class TrackRecordPanel
    {
        /// <summary>
        /// The track record.
        /// </summary>
        public LinkDetailView View { get; } = new LinkDetailView();

        /// <summary>
        /// The last track record read, or null.
        /// </summary>
        public EmployeeTrackRecordReport? Record { get; private set; } = null;

        private readonly TuiContext _Context;
        private Employee? _Employee = null;
        private Dictionary<string, string> _Captains = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public TrackRecordPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            View.CopyRequested += (s, v) => _Context.Clipboard.Copy(v, "Value");
            View.Row("", T("Loading..."), t => t.Muted);
        }

        /// <summary>
        /// Load the track record of an employee. What went wrong is said in the panel.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="captains">Captains, for their names.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Show(Employee employee, IReadOnlyList<Captain> captains)
        {
            ArgumentNullException.ThrowIfNull(captains);
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            _Captains = captains.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            ScreenOps.Quiet<string?>(_Context, async () =>
            {
                try
                {
                    Record = await _Context.Client.Employees.GetTrackRecordAsync(employee.Id).ConfigureAwait(false);
                    return null;
                }
                catch (Armada.Client.ArmadaApiException ex)
                {
                    return ex.Message;
                }
            }, Fill);
        }

        /// <summary>
        /// Whether the person may measure this employee: an administrator, for an employee that checks work and runs here.
        /// </summary>
        /// <returns>True when a measurement can be started.</returns>
        public bool CanMeasure()
        {
            return _Employee != null && ReviewerBatteryDialogs.CanStart(_Context) && TrackRecordWords.ChecksWork(_Employee)
                && _Employee.Status != EmployeeStatusEnum.Retired && _Employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote;
        }

        private void Fill(string? error)
        {
            View.Reset();
            if (error != null || Record == null || _Employee == null)
            {
                View.Row("", error ?? T("The track record could not be read."), t => t.Error);
                return;
            }

            bool checks = TrackRecordWords.ChecksWork(_Employee);
            long attempts = Record.Records.Sum(r => r.SampleCount);
            if (checks) View.Row("", T("How well this employee catches defects. Armada gives it changes with planted defects and clean ones, so the right answers are known."), t => t.Muted);
            if (checks && Record.Detection.Count == 0)
            {
                View.Row("", T("Nobody has measured yet how well this employee catches defects."));
                if (CanMeasure()) View.Row("", T("Press M to measure it. You see first what runs."), t => t.Muted);
            }

            foreach (ReviewerDetection row in Record.Detection) Measured(row);
            if (!checks && attempts == 0 && Record.Findings.Raised == 0)
            {
                View.Row("", T("This employee has finished no work yet, so there is nothing to show."));
                return;
            }

            View.Section("In its real work");
            if (checks || Record.Findings.Raised > 0)
            {
                View.Row("Findings that held up", Record.Findings.Raised == 0 ? T("None reported yet") : Rate(Record.Precision));
                if (Record.Findings.Unsettled > 0) View.Row("", _Context.Loc.T("Not settled yet: {{count}}. Until then they count as not held up.", LocalizationArgs.Of("count", _Context.Loc.FormatNumber(Record.Findings.Unsettled))), t => t.Muted);
            }

            if (attempts > 0) View.Row("Attempts that succeeded", _Context.Loc.T("{{count}} of {{of}}", LocalizationArgs.Of("count", _Context.Loc.FormatNumber(Record.Records.Sum(r => r.SuccessCount)), "of", _Context.Loc.FormatNumber(attempts))));
        }

        private void Measured(ReviewerDetection row)
        {
            bool earlier = !String.IsNullOrEmpty(row.RevisionId) && !String.IsNullOrEmpty(_Employee!.CurrentRevisionId) && row.RevisionId != _Employee.CurrentRevisionId;
            View.Section("On a captain");
            string name = _Captains.TryGetValue(row.CaptainId, out string? known) ? known : row.CaptainId;
            View.Link("Captain", name + ", " + (TrackRecordWords.Model(row.ModelIdentity) ?? T("Default model")), () => _Context.Navigate("/captains/" + Uri.EscapeDataString(row.CaptainId)));
            View.Row("Planted defects found", Rate(row.DetectionRate));
            View.Row("Clean changes stopped", Rate(row.FalsePositiveRate));
            View.Row("Measured", EntityUi.When(_Context, row.LastReviewUtc) + ", " + T(earlier ? "Earlier definition" : "Definition in use"), t => earlier ? t.Warning : t.Text);
            if (row.Unreviewed > 0) View.Row("", _Context.Loc.T("Changes without an answer: {{count}}. They count in neither number.", LocalizationArgs.Of("count", _Context.Loc.FormatNumber(row.Unreviewed))), t => t.Muted);
        }

        // One number when enough was counted, the likely range when it was not.
        private string Rate(TrackRecordRate rate)
        {
            if (!rate.Rate.HasValue) return T("Not measured");
            Dictionary<string, object?> values = LocalizationArgs.Of("count", _Context.Loc.FormatNumber(rate.Count), "of", _Context.Loc.FormatNumber(rate.Of));
            values["low"] = TrackRecordWords.Percent(rate.Lower ?? 0);
            values["high"] = TrackRecordWords.Percent(rate.Upper ?? 1);
            return TrackRecordWords.IsFew(rate)
                ? _Context.Loc.T("{{low}} to {{high}}", values) + " (" + _Context.Loc.T("{{count}} of {{of}}, too few to be sure", values) + ")"
                : TrackRecordWords.Percent(rate.Rate.Value) + " (" + _Context.Loc.T("{{count}} of {{of}}, likely {{low}} to {{high}}", values) + ")";
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }
    }
}
