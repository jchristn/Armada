namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// What the Harbor app shows about its capability flags (RS-7.13, RS-12.19): the flags this Harbor advertises, the
    /// flags the Admiral expects that it lacks, and the update prompt when any are missing.
    /// </summary>
    public class HarborCapabilityReport
    {
        #region Public-Members

        /// <summary>
        /// The name of the value of <see cref="DetailMessages"/> that holds the feature's description.
        /// </summary>
        public const string FeatureValue = "feature";

        /// <summary>
        /// Flags this Harbor advertises, in declaration order.
        /// </summary>
        public List<string> Advertised { get; } = new List<string>();

        /// <summary>
        /// Flags the Admiral expects that this Harbor does not advertise.
        /// </summary>
        public List<string> Missing { get; } = new List<string>();

        /// <summary>
        /// True when the Admiral expects a flag this Harbor lacks.
        /// </summary>
        public bool UpdateRecommended => Missing.Count > 0;

        /// <summary>
        /// One-line summary, such as "Harbor features: 13 advertised." or "... 2 the Admiral expects are missing.".
        /// </summary>
        public string Summary
        {
            get { return SummaryMessage.Text; }
        }

        /// <summary>
        /// <see cref="Summary"/> as a message the Harbor app words in its language.
        /// </summary>
        public ServerMessage SummaryMessage
        {
            get
            {
                string advertised = Advertised.Count.ToString(CultureInfo.InvariantCulture);
                if (Missing.Count == 0) return new ServerMessage(HarborMessages.CapabilitySummary, "advertised", advertised);
                if (Missing.Count == 1) return new ServerMessage(HarborMessages.CapabilitySummaryOneMissing, "advertised", advertised);
                return new ServerMessage(HarborMessages.CapabilitySummaryMissing, "advertised", advertised, "missing", Missing.Count.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// The update prompt, or null when nothing is missing.
        /// </summary>
        public string? UpdatePrompt
        {
            get { return UpdatePromptMessage?.Text; }
        }

        /// <summary>
        /// <see cref="UpdatePrompt"/> as a message, or null. Its <c>features</c> value joins the English feature
        /// descriptions (<see cref="HarborCapabilityCatalog.Describe"/>); a client words each one and fills it again.
        /// </summary>
        public ServerMessage? UpdatePromptMessage
        {
            get
            {
                if (Missing.Count == 0) return null;
                return new ServerMessage(Missing.Count == 1 ? HarborMessages.UpdatePromptOne : HarborMessages.UpdatePromptMany, "features", String.Join(", ", Missing.Select(HarborCapabilityCatalog.Describe)));
            }
        }

        /// <summary>
        /// One line per known feature: its description, flag and state.
        /// </summary>
        public List<string> Details
        {
            get { return DetailMessages.Select(m => m.Text).ToList(); }
        }

        /// <summary>
        /// <see cref="Details"/> as messages. The <c>feature</c> value (<see cref="FeatureValue"/>, absent for a flag this Harbor does not know) and the <c>state</c> value are catalog phrases a client words.
        /// </summary>
        public List<ServerMessage> DetailMessages
        {
            get
            {
                List<ServerMessage> lines = new List<ServerMessage>();
                HashSet<string> advertised = new HashSet<string>(Advertised, StringComparer.OrdinalIgnoreCase);
                HashSet<string> missing = new HashSet<string>(Missing, StringComparer.OrdinalIgnoreCase);
                foreach (string flag in HarborCapabilityFlags.All)
                {
                    string state = missing.Contains(flag) ? HarborMessages.CapabilityMissing : (advertised.Contains(flag) ? HarborMessages.CapabilityYes : HarborMessages.CapabilityNotUsed);
                    lines.Add(new ServerMessage(HarborMessages.CapabilityLine, FeatureValue, HarborCapabilityCatalog.Describe(flag), "flag", flag, "state", state));
                }

                foreach (string flag in Missing)
                    if (!HarborCapabilityFlags.All.Contains(flag, StringComparer.OrdinalIgnoreCase)) lines.Add(new ServerMessage(HarborMessages.CapabilityUnknownLine, "flag", flag, "state", HarborMessages.CapabilityMissing));
                return lines;
            }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public HarborCapabilityReport()
        {
        }

        /// <summary>
        /// Build a report from the capabilities this Harbor advertises and the flags the Admiral's handshake
        /// acknowledgement listed as missing.
        /// </summary>
        /// <param name="capabilities">Capabilities this Harbor advertises; null advertises none.</param>
        /// <param name="missing">Flags the Admiral listed as missing, or null when none are.</param>
        /// <returns>The report.</returns>
        public static HarborCapabilityReport Build(IEnumerable<HarborCapability>? capabilities, IEnumerable<string>? missing)
        {
            HarborCapabilityReport report = new HarborCapabilityReport();
            foreach (string flag in HarborCapabilityFlags.All)
                if (HarborCapabilityFlags.Supports(capabilities, flag)) report.Advertised.Add(flag);
            if (missing != null)
            {
                foreach (string flag in missing)
                    if (!String.IsNullOrWhiteSpace(flag) && !report.Missing.Contains(flag, StringComparer.OrdinalIgnoreCase)) report.Missing.Add(flag);
            }

            return report;
        }

        #endregion
    }
}
