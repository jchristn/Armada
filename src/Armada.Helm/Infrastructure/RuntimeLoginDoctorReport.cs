namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The runtime login section of <c>armada doctor</c> (ML-3.7): logins grouped by host and harness with their status,
    /// account, expiry and bound captains, a failure for every captain bound to a signed-out or expired login, and
    /// warnings for an unreachable host, a verification error or a sign-in that expires soon. Built from what the Admiral
    /// returns; never contacts a host. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginDoctorReport
    {
        #region Public-Members

        /// <summary>
        /// Report lines in display order.
        /// </summary>
        public List<RuntimeLoginDoctorLine> Lines { get; } = new List<RuntimeLoginDoctorLine>();

        /// <summary>
        /// Number of logins that fail (captains bound to a signed-out or expired login), counted once per login.
        /// </summary>
        public int Failures => Lines.Count(l => l.Level == RuntimeLoginDoctorLevelEnum.Fail && l.Depth == 1);

        /// <summary>
        /// Number of logins that need attention, counted once per login.
        /// </summary>
        public int Warnings => Lines.Count(l => l.Level == RuntimeLoginDoctorLevelEnum.Warn && l.Depth == 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build the report.
        /// </summary>
        /// <param name="logins">Every runtime login the caller can see.</param>
        /// <param name="captains">Every captain the caller can see.</param>
        /// <param name="expiryWarningDays">Days before expiry to warn (RuntimeLogins.ExpiryWarningDays).</param>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="harborNames">Harbor names by id, or null to show ids.</param>
        /// <returns>The report.</returns>
        /// <exception cref="ArgumentNullException">logins or captains is null.</exception>
        public static RuntimeLoginDoctorReport Build(IEnumerable<RuntimeLogin> logins, IEnumerable<Captain> captains, int expiryWarningDays, DateTime nowUtc, IDictionary<string, string>? harborNames = null)
        {
            if (logins == null) throw new ArgumentNullException(nameof(logins));
            if (captains == null) throw new ArgumentNullException(nameof(captains));
            RuntimeLoginDoctorReport report = new RuntimeLoginDoctorReport();
            List<Captain> allCaptains = captains.Where(c => c != null).ToList();
            List<RuntimeLogin> all = logins.Where(l => l != null).ToList();

            IEnumerable<IGrouping<string, RuntimeLogin>> hosts = all
                .OrderBy(l => l.HarborId == null ? "" : l.HarborId, StringComparer.Ordinal)
                .GroupBy(l => l.HarborId ?? "");
            foreach (IGrouping<string, RuntimeLogin> host in hosts)
            {
                string hostLabel = host.Key.Length == 0 ? "Admiral host" : "Harbor " + HarborLabel(host.Key, harborNames);
                foreach (IGrouping<AgentRuntimeEnum, RuntimeLogin> harness in host.OrderBy(l => l.Runtime.ToString(), StringComparer.Ordinal).GroupBy(l => l.Runtime))
                {
                    report.Add(RuntimeLoginDoctorLevelEnum.Info, 0, hostLabel + ", " + harness.Key + ": " + harness.Count() + " login(s)");
                    foreach (RuntimeLogin login in harness.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase))
                        report.AddLogin(login, allCaptains, expiryWarningDays, nowUtc);
                }
            }

            return report;
        }

        #endregion

        #region Private-Methods

        private void AddLogin(RuntimeLogin login, List<Captain> captains, int expiryWarningDays, DateTime nowUtc)
        {
            List<Captain> bound = captains.Where(c => String.Equals(c.LoginId, login.Id, StringComparison.Ordinal)).OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
            bool signedOut = login.Status == RuntimeLoginStatusEnum.SignedOut || login.Status == RuntimeLoginStatusEnum.Expired;
            bool expiresSoon = login.LoginExpiresUtc.HasValue && login.LoginExpiresUtc.Value > nowUtc && login.LoginExpiresUtc.Value - nowUtc <= TimeSpan.FromDays(Math.Max(1, expiryWarningDays));

            RuntimeLoginDoctorLevelEnum level;
            if (signedOut) level = bound.Count > 0 ? RuntimeLoginDoctorLevelEnum.Fail : RuntimeLoginDoctorLevelEnum.Warn;
            else if (login.Status == RuntimeLoginStatusEnum.Unreachable || login.Status == RuntimeLoginStatusEnum.Error || expiresSoon) level = RuntimeLoginDoctorLevelEnum.Warn;
            else if (login.Status == RuntimeLoginStatusEnum.SignedIn) level = RuntimeLoginDoctorLevelEnum.Pass;
            else level = RuntimeLoginDoctorLevelEnum.Info;

            string account = String.IsNullOrWhiteSpace(login.AccountEmail) ? "" : " as " + login.AccountEmail;
            string expiry = login.LoginExpiresUtc.HasValue
                ? (login.LoginExpiresUtc.Value <= nowUtc ? ", expired " : ", expires ") + login.LoginExpiresUtc.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : "";
            string inactive = login.Active ? "" : " (inactive)";
            Add(level, 1, login.Name + " (" + login.Id + ", " + login.Mode + "): " + login.Status + account + expiry + inactive);

            if (bound.Count > 0)
                Add(RuntimeLoginDoctorLevelEnum.Info, 2, "Captains: " + String.Join(", ", bound.Select(c => c.Name + " (" + c.State + ")")));
            else
                Add(RuntimeLoginDoctorLevelEnum.Info, 2, "Captains: none");

            if (signedOut && bound.Count > 0)
                Add(RuntimeLoginDoctorLevelEnum.Fail, 2, bound.Count + " captain(s) are on a " + login.Status + " login and cannot run. Fix: open the login's sign-in instructions, sign in on its host, then verify it.");
            if (!String.IsNullOrWhiteSpace(login.StatusDetail))
                Add(RuntimeLoginDoctorLevelEnum.Info, 2, login.StatusDetail!.Trim());
            if (expiresSoon)
                Add(RuntimeLoginDoctorLevelEnum.Warn, 2, "The sign-in expires within " + Math.Max(1, expiryWarningDays) + " day(s). Sign in again before then.");
        }

        private void Add(RuntimeLoginDoctorLevelEnum level, int depth, string text)
        {
            Lines.Add(new RuntimeLoginDoctorLine { Level = level, Depth = depth, Text = text });
        }

        private static string HarborLabel(string harborId, IDictionary<string, string>? names)
        {
            if (names != null && names.TryGetValue(harborId, out string? name) && !String.IsNullOrWhiteSpace(name)) return name + " (" + harborId + ")";
            return harborId;
        }

        #endregion
    }
}
