namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Which captains and capture groups the usage capture loop runs (ML-4.8). A captain whose own capture is active runs
    /// while the server-wide UsageCapture switch is on, as in 1.5.0. A captain bound to a runtime login is also refreshed,
    /// whatever its own capture settings and the server-wide switch say, so its login's usage and idle sign-in renewal
    /// continue on the RuntimeLogins.UsageRefreshMinutes schedule with no activity; only usage selection mode
    /// <see cref="UsageSelectionModeEnum.Disabled"/> turns login refresh off. Login refresh always uses the verified
    /// Auto probe, never a captain's Custom command. Thread safe.
    /// </summary>
    public static class UsageCaptureEligibility
    {
        #region Public-Methods

        /// <summary>
        /// Whether bound logins are refreshed: usage selection is not disabled.
        /// </summary>
        /// <param name="settings">Server settings.</param>
        /// <returns>True when login refresh runs.</returns>
        /// <exception cref="ArgumentNullException">settings is null.</exception>
        public static bool LoginRefreshEnabled(ArmadaSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            return settings.EffectiveUsageSelection.Mode != UsageSelectionModeEnum.Disabled;
        }

        /// <summary>
        /// Whether the capture loop runs a captain: its own capture with the switch on, or its runtime login's refresh.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="settings">Server settings.</param>
        /// <returns>True when the captain belongs to a capture group.</returns>
        /// <exception cref="ArgumentNullException">captain or settings is null.</exception>
        public static bool Captures(Captain captain, ArmadaSettings settings)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.UsageCapture.EffectiveEnabled && captain.UsageCaptureActive) return true;
            return !String.IsNullOrEmpty(captain.LoginId) && LoginRefreshEnabled(settings);
        }

        /// <summary>
        /// The captain as the capture loop sees it: itself when its own capture runs, otherwise a copy in Auto mode with
        /// capture enabled, so a login refresh resolves the login's host and uses the verified probe.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="settings">Server settings.</param>
        /// <returns>The captain, or an Auto-mode copy.</returns>
        /// <exception cref="ArgumentNullException">captain or settings is null.</exception>
        public static Captain CaptureView(Captain captain, ArmadaSettings settings)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.UsageCapture.EffectiveEnabled && captain.UsageCaptureActive) return captain;
            Captain view = new Captain(captain.Name, captain.Runtime)
            {
                Id = captain.Id,
                TenantId = captain.TenantId,
                UserId = captain.UserId,
                LoginId = captain.LoginId,
                UsageCaptureEnabled = true,
                UsageCaptureMode = UsageCaptureModeEnum.Auto,
                UsageCaptureCommand = null,
                UsageCaptureHarborId = captain.UsageCaptureHarborId,
                UsageCaptureIntervalSeconds = captain.UsageCaptureIntervalSeconds
            };
            return view;
        }

        /// <summary>
        /// Whether a capture group may run now: the switch is on, or it is a runtime login's group and login refresh runs.
        /// </summary>
        /// <param name="group">Group.</param>
        /// <param name="settings">Server settings.</param>
        /// <returns>True when the group may start an attempt and apply its result.</returns>
        /// <exception cref="ArgumentNullException">group or settings is null.</exception>
        public static bool GroupAllowed(UsageCaptureGroup group, ArmadaSettings settings)
        {
            if (group == null) throw new ArgumentNullException(nameof(group));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.UsageCapture.EffectiveEnabled) return true;
            return !String.IsNullOrEmpty(group.LoginId) && LoginRefreshEnabled(settings);
        }

        #endregion
    }
}
