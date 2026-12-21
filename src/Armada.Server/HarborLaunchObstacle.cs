namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// What keeps an interactive launch from a Harbor: the cause, the Harbors whose return would clear it, and the text
    /// a person reads. Used by <see cref="CaptainLaunchRouter"/> to decide whether waiting can help and to say what is wrong.
    /// </summary>
    public sealed class HarborLaunchObstacle
    {
        #region Public-Members

        /// <summary>
        /// Why no Harbor could take the launch.
        /// </summary>
        public HarborUnavailableCauseEnum Cause { get; private set; } = HarborUnavailableCauseEnum.Unknown;

        /// <summary>
        /// Harbors that could run the launch if they were connected (set for <see cref="HarborUnavailableCauseEnum.Disconnected"/>).
        /// </summary>
        public List<Harbor> Missing { get; } = new List<Harbor>();

        #endregion

        #region Private-Members

        private string _Detail = String.Empty;
        private List<Harbor> _Connected = new List<Harbor>();
        private bool _Pinned = false;

        #endregion

        #region Constructors-and-Factories

        private HarborLaunchObstacle()
        {
        }

        /// <summary>
        /// An obstacle that only the routing decision's reason describes.
        /// </summary>
        /// <param name="reason">The reason.</param>
        /// <returns>The obstacle.</returns>
        public static HarborLaunchObstacle Unknown(string reason)
        {
            return new HarborLaunchObstacle { _Detail = reason ?? String.Empty };
        }

        /// <summary>
        /// Every capable Harbor is at its job limit.
        /// </summary>
        /// <param name="reason">The routing reason, which names the Harbors and their slots.</param>
        /// <returns>The obstacle.</returns>
        public static HarborLaunchObstacle AtCapacity(string reason)
        {
            return new HarborLaunchObstacle { Cause = HarborUnavailableCauseEnum.AtCapacity, _Detail = reason ?? String.Empty };
        }

        /// <summary>
        /// Find the obstacle of a launch that routing just refused for another reason than capacity.
        /// </summary>
        /// <param name="candidates">Registered Harbors the launch may use, connected or not.</param>
        /// <param name="isConnected">Whether a Harbor has a live link.</param>
        /// <param name="request">The routing request that was refused.</param>
        /// <returns>The obstacle.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static HarborLaunchObstacle Find(List<Harbor> candidates, Func<string, bool> isConnected, HarborRoutingRequest request)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            if (isConnected == null) throw new ArgumentNullException(nameof(isConnected));
            if (request == null) throw new ArgumentNullException(nameof(request));

            HarborLaunchObstacle result = new HarborLaunchObstacle();
            result._Pinned = !String.IsNullOrWhiteSpace(request.ExistingHarborId);
            result._Connected = candidates.Where(h => isConnected(h.Id)).ToList();
            if (candidates.Count == 0)
            {
                result.Cause = HarborUnavailableCauseEnum.NotPaired;
                return result;
            }

            List<Harbor> relevant = result._Pinned ? candidates.Where(h => h.Id == request.ExistingHarborId).ToList() : candidates;
            if (relevant.Count == 0)
            {
                result.Cause = HarborUnavailableCauseEnum.NeededHarborNotPaired;
                result._Detail = request.ExistingHarborId!;
                return result;
            }

            // The router's own rules, asked as if the Harbor were connected and idle: what is left is the missing link.
            HarborRouter router = new HarborRouter();
            result.Missing.AddRange(relevant.Where(h => router.Select(new List<Harbor> { h }, id => true, id => 0, request).Success));
            if (result.Missing.Count > 0)
            {
                result.Cause = HarborUnavailableCauseEnum.Disconnected;
                return result;
            }

            result.Cause = HarborUnavailableCauseEnum.Ineligible;
            result._Detail = String.Join("; ", relevant.Select(h => Name(h) + " " + WhyNot(h, request)));
            return result;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Say what is wrong and what to do about it.
        /// </summary>
        /// <param name="waited">Whether Armada waited for a Harbor to reconnect before it gave up.</param>
        /// <returns>One or more sentences, without a trailing space.</returns>
        public string Describe(bool waited)
        {
            switch (Cause)
            {
                case HarborUnavailableCauseEnum.AtCapacity:
                    return "No Harbor slot is available to run this captain. " + _Detail;
                case HarborUnavailableCauseEnum.NotPaired:
                    return "No Harbor is paired with your account to run this captain. Open Harbor on the computer that runs your agents and pair it.";
                case HarborUnavailableCauseEnum.NeededHarborNotPaired:
                    return "The Harbor this captain must run on (" + _Detail + ") is not paired with this account. Pair it again, or choose another Harbor or captain.";
                case HarborUnavailableCauseEnum.Ineligible:
                    return "No paired Harbor can run this captain: " + _Detail + ".";
                case HarborUnavailableCauseEnum.Disconnected:
                    return DescribeDisconnected(waited);
                default:
                    return "Armada could not choose a Harbor to run this captain: " + _Detail.TrimEnd('.') + ".";
            }
        }

        #endregion

        #region Private-Methods

        private string DescribeDisconnected(bool waited)
        {
            string names = String.Join(", ", Missing.Select(Name));
            bool one = Missing.Count == 1;
            string text = (one ? "The Harbor " + names + " is paired but not connected" : "The Harbors that can run this captain (" + names + ") are paired but not connected") + ". ";
            if (_Connected.Count > 0)
                text += "Connected now: " + String.Join(", ", _Connected.Select(Name)) + ", which cannot run it"
                    + (_Pinned ? " because this captain must run on " + names : "") + ". ";
            text += waited
                ? "Armada waited for " + (one ? "it" : "one") + " to reconnect. The connection may only be interrupted, so try again in a moment. If it keeps failing, open Harbor on that computer."
                : "Open Harbor on that computer, then try again.";
            return text;
        }

        private static string Name(Harbor harbor)
        {
            return harbor.Name == harbor.Id ? harbor.Id : harbor.Name + " (" + harbor.Id + ")";
        }

        private static string WhyNot(Harbor harbor, HarborRoutingRequest request)
        {
            if (!harbor.Enabled) return "is disabled";
            if (request.ExcludedHarborIds.Contains(harbor.Id)) return "was already asked and cannot take it";
            List<string> needed = new List<string>(request.RequiredCapabilities);
            if (!String.IsNullOrWhiteSpace(request.RequestedRuntime)) needed.Insert(0, request.RequestedRuntime!);
            List<string> lacking = needed.Where(name => !harbor.Capabilities.Any(c => c.Available && String.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase))).ToList();
            if (lacking.Count > 0) return "does not have " + String.Join(", ", lacking);
            return harbor.PublishingHost ? "is reserved for publishing" : "cannot take it";
        }

        #endregion
    }
}
