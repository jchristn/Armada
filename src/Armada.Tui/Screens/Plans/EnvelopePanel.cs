namespace Armada.Tui.Screens.Plans
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The largest task an employee does reliably, per duty and kind of captain: what somebody set beside what Armada measured,
    /// setting it and taking over the measured size. Not thread-safe; use on the UI loop thread.
    /// </summary>
    public class EnvelopePanel
    {
        #region Public-Members

        /// <summary>
        /// The sizes.
        /// </summary>
        public ArmadaGrid<EnvelopeRow> Grid { get; } = new ArmadaGrid<EnvelopeRow>(r => r.Key);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private Dictionary<string, string> _Captains = new Dictionary<string, string>(StringComparer.Ordinal);
        private Employee? _Employee = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public EnvelopePanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.ShowPagingBar = false;
            Grid.EmptyText = "No size is set and none was measured yet, so a plan cannot say whether a slice is too large for it.";
            Grid.AddColumn(new GridColumn<EnvelopeRow>("duty", "Work", r => DutyOf(r)) { Weight = 2, MinWidth = 10, Primary = true });
            Grid.AddColumn(new GridColumn<EnvelopeRow>("on", "Captain", r => On(r)) { Weight = 2, MinWidth = 9 });
            Grid.AddColumn(new GridColumn<EnvelopeRow>("set", "Set size", r => Set(r, false)) { Weight = 4, MinWidth = 17, CompactValue = r => Set(r, true) });
            Grid.AddColumn(new GridColumn<EnvelopeRow>("measured", "Measured size", r => Measured(r, false)) { Weight = 4, MinWidth = 17, CompactValue = r => Measured(r, true), Style = (r, t) => t.Muted });
            Grid.AddColumn(new GridColumn<EnvelopeRow>("passes", "First try", r => Passes(r)) { Width = 9, Style = (r, t) => t.Muted });
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show an employee, or read it again.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="captains">Captains, for their names.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Show(Employee employee, IReadOnlyList<Captain> captains)
        {
            ArgumentNullException.ThrowIfNull(captains);
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            _Captains = captains.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            string id = employee.Id;
            Grid.Loader = async (query, token) =>
            {
                EmployeeEnvelopeView? view = await _Context.Client.Envelopes.ReadAsync(id, token).ConfigureAwait(false);
                List<EnvelopeRow> rows = view == null ? new List<EnvelopeRow>() : EnvelopeRow.From(view);
                return new GridPage<EnvelopeRow>(rows, rows.Count);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Set a size for a duty and kind of captain, or change the selected one.
        /// </summary>
        /// <param name="fresh">Start empty instead of with the selected row.</param>
        public void Edit(bool fresh)
        {
            if (_Employee != null) new EnvelopeDialogs(_Context).Set(_Employee, fresh ? null : Grid.Current, () => Grid.Reload());
        }

        /// <summary>
        /// Whether the selected row has a measured size somebody could take over.
        /// </summary>
        /// <returns>True when there is one that is not in use.</returns>
        public bool CanAccept()
        {
            EnvelopeMeasurement? measured = Grid.Current?.Measured;
            return measured != null && !measured.Accepted && measured.SizeBand.HasValue;
        }

        /// <summary>
        /// Use the measured size of the selected row from now on.
        /// </summary>
        public void Accept()
        {
            if (_Employee != null && Grid.Current != null && CanAccept()) new EnvelopeDialogs(_Context).Accept(_Employee, Grid.Current, DutyOf(Grid.Current) + ", " + On(Grid.Current), Measured(Grid.Current, false), () => Grid.Reload());
        }

        /// <summary>
        /// Remove the size that was set on the selected row.
        /// </summary>
        public void Clear()
        {
            if (_Employee != null && Grid.Current?.Configured != null) new EnvelopeDialogs(_Context).Clear(_Employee, Grid.Current, DutyOf(Grid.Current) + ", " + On(Grid.Current), () => Grid.Reload());
        }

        #endregion

        #region Private-Methods

        private string DutyOf(EnvelopeRow row)
        {
            return row.Duty.HasValue ? DutyText.Name(row.Duty.Value, _Context.Loc.T) : _Context.Loc.T("Any work");
        }

        private string On(EnvelopeRow row)
        {
            if (row.Configured?.CaptainTarget != null) return PlanSliceText.Captain(_Context.Loc, row.Configured.CaptainTarget, id => _Captains.TryGetValue(id, out string? name) ? name : null, id => null);
            return _Context.Loc.T(row.Tier.HasValue ? row.Tier.Value.ToString() : "Any captain");
        }

        private string Set(EnvelopeRow row, bool brief)
        {
            EmployeeEnvelope? set = row.Configured;
            if (set == null) return _Context.Loc.T("Not set");
            string size = PlanSliceText.Size(_Context.Loc, set.MaxFiles, set.MaxSteps, brief && (set.MaxFiles.HasValue || set.MaxSteps.HasValue) ? null : set.MaxContextTokens);
            return size.Length > 0 ? size : String.Join(", ", set.Capabilities);
        }

        private string Measured(EnvelopeRow row, bool brief)
        {
            EnvelopeMeasurement? measured = row.Measured;
            if (measured == null) return "-";
            string size = PlanSliceText.Size(_Context.Loc, measured.MaxFiles, measured.MaxSteps, brief && (measured.MaxFiles.HasValue || measured.MaxSteps.HasValue) ? null : measured.MaxContextTokens);
            return size.Length > 0 ? size : _Context.Loc.T(measured.SizeBand.HasValue ? "Any size" : "Not enough work yet");
        }

        private string Passes(EnvelopeRow row)
        {
            EnvelopeMeasurement? measured = row.Measured;
            return measured == null || measured.SampleCount == 0 ? "-" : _Context.Loc.T("{{passed}} of {{count}}", LocalizationArgs.Of("passed", _Context.Loc.FormatNumber(measured.FirstPassCount), "count", _Context.Loc.FormatNumber(measured.SampleCount)));
        }

        #endregion
    }
}
