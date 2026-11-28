namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What a launch must change so the harness runs as a runtime login: inherited variables to remove, variables to set
    /// (always applied last, so the login wins over caller, runtime and isolation values for credential locations) and
    /// arguments to add. Built by <see cref="RuntimeLoginEnvironmentPlanner"/>; empty for a captain with no login or a host
    /// default login, which launches exactly as in 1.5.0. Holds an API key value in memory only for the launch; never log
    /// <see cref="EnvironmentOverrides"/>. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginLaunchPlan
    {
        #region Public-Members

        /// <summary>
        /// The login (rlg_ prefix), or null when the captain has none.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The login's mode. HostDefault when there is no login.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.HostDefault;

        /// <summary>
        /// The resolved login directory on this host, or null for a host default login.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Whether the launch is bound to its own login (ConfigDirectory or ApiKey mode): inherited credentials are stripped
        /// and the login's variables applied.
        /// </summary>
        public bool IsBound => Mode != RuntimeLoginModeEnum.HostDefault && !String.IsNullOrEmpty(ConfigDirectory);

        /// <summary>
        /// Inherited environment variables removed before anything else is applied.
        /// </summary>
        public List<string> RemoveVariables { get; } = new List<string>();

        /// <summary>
        /// Prefixes of inherited environment variables removed with <see cref="RemoveVariables"/> (Antigravity:
        /// ANTIGRAVITY_, AGY_LLM_GATEWAY_ and AGY_CDE_).
        /// </summary>
        public List<string> RemoveVariablePrefixes { get; } = new List<string>();

        /// <summary>
        /// Whether the launch must pass the harness's account-isolation capability check before it starts (an Antigravity
        /// Google-account login: the installed agy must honor the profile directory and the file token store).
        /// </summary>
        public bool RequiresAccountIsolation { get; set; } = false;

        /// <summary>
        /// Variables set last. May contain an API key: never log the values.
        /// </summary>
        public Dictionary<string, string> EnvironmentOverrides { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Names in <see cref="EnvironmentOverrides"/> whose values are secrets.
        /// </summary>
        public List<string> SensitiveVariables { get; } = new List<string>();

        /// <summary>
        /// Arguments added to the harness command line (never secrets).
        /// </summary>
        public List<string> ExtraArguments { get; } = new List<string>();

        /// <summary>
        /// A warning about the login directory's access (other users can read it), or null.
        /// </summary>
        public string? AccessWarning { get; set; } = null;

        /// <summary>
        /// Whether the plan changes nothing.
        /// </summary>
        public bool IsEmpty => RemoveVariables.Count == 0 && RemoveVariablePrefixes.Count == 0 && EnvironmentOverrides.Count == 0 && ExtraArguments.Count == 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Remove the inherited credential variables from an environment. Does nothing for an unbound plan.
        /// </summary>
        /// <param name="environment">The child process environment.</param>
        /// <exception cref="ArgumentNullException">environment is null.</exception>
        public void StripInherited(IDictionary<string, string?> environment)
        {
            if (environment == null) throw new ArgumentNullException(nameof(environment));
            if (!IsBound) return;
            List<string> names = new List<string>(environment.Keys);
            foreach (string name in names)
            {
                bool remove = false;
                foreach (string variable in RemoveVariables)
                {
                    if (String.Equals(name, variable, StringComparison.OrdinalIgnoreCase))
                    {
                        remove = true;
                        break;
                    }
                }

                if (!remove)
                {
                    foreach (string prefix in RemoveVariablePrefixes)
                    {
                        if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        {
                            remove = true;
                            break;
                        }
                    }
                }

                if (remove) environment.Remove(name);
            }
        }

        /// <summary>
        /// Set the login's variables on an environment, replacing any value already there.
        /// </summary>
        /// <param name="environment">The child process environment.</param>
        /// <exception cref="ArgumentNullException">environment is null.</exception>
        public void ApplyOverrides(IDictionary<string, string?> environment)
        {
            if (environment == null) throw new ArgumentNullException(nameof(environment));
            foreach (KeyValuePair<string, string> kvp in EnvironmentOverrides)
            {
                environment[kvp.Key] = kvp.Value;
            }
        }

        /// <summary>
        /// A description for logs that names the login, mode, directory and variable names, never their values.
        /// </summary>
        /// <returns>The description.</returns>
        public override string ToString()
        {
            if (!IsBound) return LoginId == null ? "host default login" : "login " + LoginId + " (host default)";
            return "login " + LoginId + " (" + Mode + ") at " + ConfigDirectory + " setting " + String.Join(", ", EnvironmentOverrides.Keys);
        }

        #endregion
    }
}
