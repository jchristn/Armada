namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;

    /// <summary>
    /// What an Antigravity launch needs to run with one runtime login: extra arguments, environment variables to set,
    /// inherited variables to remove, and whether the account-isolation capability check must pass first. An empty plan
    /// (host default login) changes nothing.
    /// </summary>
    public sealed class AntigravityLoginPlan
    {
        #region Public-Members

        /// <summary>
        /// Arguments to add to the <c>agy</c> command line (for example <c>--gemini_dir</c> and <c>--settings</c>).
        /// </summary>
        public List<string> ExtraArguments { get; } = new List<string>();

        /// <summary>
        /// Environment variables to set, applied after <see cref="RemoveEnvironment"/> and <see cref="RemoveEnvironmentPrefixes"/>.
        /// </summary>
        public Dictionary<string, string> SetEnvironment { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Exact names of inherited environment variables to remove.
        /// </summary>
        public List<string> RemoveEnvironment { get; } = new List<string>();

        /// <summary>
        /// Prefixes of inherited environment variables to remove.
        /// </summary>
        public List<string> RemoveEnvironmentPrefixes { get; } = new List<string>();

        /// <summary>
        /// True for a Google-account login: the launch must pass <see cref="AntigravityCompatibilityProbe"/> first.
        /// </summary>
        public bool RequiresAccountIsolation { get; set; } = false;

        /// <summary>
        /// The login's profile directory passed as <c>--gemini_dir</c>, or null for the host default.
        /// </summary>
        public string? ProfileDirectory { get; set; } = null;

        /// <summary>
        /// True when the plan changes nothing.
        /// </summary>
        public bool IsEmpty => ExtraArguments.Count == 0 && SetEnvironment.Count == 0 && RemoveEnvironment.Count == 0 && RemoveEnvironmentPrefixes.Count == 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the plan to a process start: remove inherited variables, set the login's, and append the arguments.
        /// </summary>
        /// <param name="startInfo">The process start to change.</param>
        /// <exception cref="ArgumentNullException">startInfo is null.</exception>
        public void ApplyTo(ProcessStartInfo startInfo)
        {
            if (startInfo == null) throw new ArgumentNullException(nameof(startInfo));
            ApplyTo(startInfo.Environment);
            foreach (string arg in ExtraArguments) startInfo.ArgumentList.Add(arg);
        }

        /// <summary>
        /// Apply the environment part of the plan to an environment block.
        /// </summary>
        /// <param name="environment">The environment to change.</param>
        /// <exception cref="ArgumentNullException">environment is null.</exception>
        public void ApplyTo(IDictionary<string, string?> environment)
        {
            if (environment == null) throw new ArgumentNullException(nameof(environment));
            List<string> names = new List<string>(environment.Keys);
            foreach (string name in names)
            {
                // Environment names are case-insensitive on Windows and case-sensitive elsewhere.
                StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                bool remove = RemoveEnvironment.Exists(candidate => String.Equals(candidate, name, comparison));
                if (!remove)
                {
                    foreach (string prefix in RemoveEnvironmentPrefixes)
                    {
                        if (name.StartsWith(prefix, comparison))
                        {
                            remove = true;
                            break;
                        }
                    }
                }
                if (remove) environment.Remove(name);
            }

            foreach (KeyValuePair<string, string> entry in SetEnvironment) environment[entry.Key] = entry.Value;
        }

        #endregion
    }
}
