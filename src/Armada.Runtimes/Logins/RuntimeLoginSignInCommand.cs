namespace Armada.Runtimes.Logins
{
    using System.Collections.Generic;

    /// <summary>
    /// A sign-in command before it is written for a shell: the login's variables (set first, in order), the executable and
    /// its arguments. Never carries a secret. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginSignInCommand
    {
        /// <summary>
        /// Variables to set for the command, in order.
        /// </summary>
        public List<KeyValuePair<string, string>> Variables { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>
        /// Executable name or path.
        /// </summary>
        public string Executable { get; set; } = "";

        /// <summary>
        /// Arguments.
        /// </summary>
        public List<string> Arguments { get; } = new List<string>();
    }
}
