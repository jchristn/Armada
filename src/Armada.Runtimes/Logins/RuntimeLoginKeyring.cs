namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Whether the host has an OS credential store a harness can use (ML-3.10). macOS and Windows always do. On Linux the
    /// Secret Service needs a desktop session bus, so a headless host (no DBUS_SESSION_BUS_ADDRESS) has none; a host
    /// default login that would live there is then reported SignedOut with "no keyring available" instead of an error.
    /// Logins with their own directory never depend on a keyring (Armada forces each harness's file store). Thread safe once
    /// configured.
    /// </summary>
    public class RuntimeLoginKeyring
    {
        #region Public-Members

        /// <summary>
        /// Variables of which at least one must be set for a Linux host to have a keyring. Default DBUS_SESSION_BUS_ADDRESS.
        /// Null resets to the default.
        /// </summary>
        public List<string> LinuxSessionVariables
        {
            get => _LinuxSessionVariables;
            set => _LinuxSessionVariables = value ?? new List<string> { "DBUS_SESSION_BUS_ADDRESS" };
        }

        /// <summary>
        /// Harnesses whose host default login can live in the OS keyring on Linux. Default Codex and Antigravity. Null resets
        /// to the default.
        /// </summary>
        public List<AgentRuntimeEnum> KeyringRuntimes
        {
            get => _KeyringRuntimes;
            set => _KeyringRuntimes = value ?? new List<AgentRuntimeEnum> { AgentRuntimeEnum.Codex, AgentRuntimeEnum.Antigravity };
        }

        /// <summary>
        /// Detail recorded for a login that needs a keyring the host does not have.
        /// </summary>
        public string NoKeyringDetail { get; set; } = "no keyring available: this Linux host has no desktop session, so the harness cannot read a sign-in from the OS keyring. Use a login with its own directory.";

        #endregion

        #region Private-Members

        private List<string> _LinuxSessionVariables = new List<string> { "DBUS_SESSION_BUS_ADDRESS" };
        private List<AgentRuntimeEnum> _KeyringRuntimes = new List<AgentRuntimeEnum> { AgentRuntimeEnum.Codex, AgentRuntimeEnum.Antigravity };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the host has a usable OS credential store.
        /// </summary>
        /// <param name="platform">Host platform.</param>
        /// <param name="lookup">Reads a host environment variable.</param>
        /// <returns>True when a keyring is available.</returns>
        /// <exception cref="ArgumentNullException">lookup is null.</exception>
        public bool IsAvailable(HostPlatformEnum platform, Func<string, string?> lookup)
        {
            if (lookup == null) throw new ArgumentNullException(nameof(lookup));
            if (platform != HostPlatformEnum.Linux) return true;
            foreach (string variable in _LinuxSessionVariables)
                if (!String.IsNullOrWhiteSpace(lookup(variable))) return true;
            return false;
        }

        /// <summary>
        /// Apply the no-keyring rule to a probe result: a host default login of a keyring harness on a host without a keyring
        /// that did not verify as signed in becomes SignedOut with <see cref="NoKeyringDetail"/>.
        /// </summary>
        /// <param name="result">The probe result.</param>
        /// <param name="context">The probe context.</param>
        /// <returns>The result, changed when the rule applies.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public RuntimeLoginProbeResult Apply(RuntimeLoginProbeResult result, RuntimeLoginProbeContext context)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (result.Status == RuntimeLoginStatusEnum.SignedIn) return result;
            if (context.Mode != RuntimeLoginModeEnum.HostDefault || !_KeyringRuntimes.Contains(context.Runtime)) return result;
            if (IsAvailable(context.Platform, context.EnvironmentLookup)) return result;
            return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, NoKeyringDetail);
        }

        #endregion
    }
}
