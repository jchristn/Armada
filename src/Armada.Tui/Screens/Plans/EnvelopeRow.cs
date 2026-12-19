namespace Armada.Tui.Screens.Plans
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What an employee does reliably for one duty on one kind of captain: the size somebody set beside the size Armada measured.
    /// </summary>
    public class EnvelopeRow
    {
        #region Public-Members

        /// <summary>
        /// The envelope somebody set, or null.
        /// </summary>
        public EmployeeEnvelope? Configured { get; set; } = null;

        /// <summary>
        /// What Armada measured, or null.
        /// </summary>
        public EnvelopeMeasurement? Measured { get; set; } = null;

        /// <summary>
        /// Duty, or null for every duty.
        /// </summary>
        public DutyEnum? Duty
        {
            get { return Configured != null ? Configured.Duty : Measured?.Duty; }
        }

        /// <summary>
        /// Tier, or null for every tier.
        /// </summary>
        public CaptainTierEnum? Tier
        {
            get { return Configured != null ? Configured.Tier : Measured?.Tier; }
        }

        /// <summary>
        /// Key of the row.
        /// </summary>
        public string Key
        {
            get { return Duty + "/" + Tier + "/" + Configured?.CaptainTarget?.Kind + Configured?.CaptainTarget?.CaptainId + Configured?.CaptainTarget?.LoginId + Configured?.CaptainTarget?.Runtime + Configured?.CaptainTarget?.Model; }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Put what was measured beside what was set.
        /// </summary>
        /// <param name="view">What the server says about the employee.</param>
        /// <returns>Rows: each envelope that was set, then each measurement nobody set one for.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="view"/> is null.</exception>
        public static List<EnvelopeRow> From(EmployeeEnvelopeView view)
        {
            ArgumentNullException.ThrowIfNull(view);
            List<EnvelopeRow> rows = view.Configured.Select(c => new EnvelopeRow
            {
                Configured = c,
                Measured = c.CaptainTarget == null ? view.Measured.FirstOrDefault(m => m.Duty == c.Duty && m.Tier == c.Tier) : null
            }).ToList();
            HashSet<EnvelopeMeasurement> used = rows.Where(r => r.Measured != null).Select(r => r.Measured!).ToHashSet();
            rows.AddRange(view.Measured.Where(m => !used.Contains(m)).Select(m => new EnvelopeRow { Measured = m }));
            return rows;
        }

        #endregion
    }
}
