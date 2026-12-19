namespace Armada.Helm.Infrastructure
{
    using System;
    using System.IO;
    using Armada.Core.Services;

    /// <summary>
    /// Says where the first sign-in of this machine's Admiral is, while nobody has used it: a password after an installation, a
    /// one-time code after an upgrade from 1.x.
    /// </summary>
    internal static class FirstSignInNotice
    {
        /// <summary>
        /// The line to show.
        /// </summary>
        /// <param name="dataDirectory">Data directory of the Admiral.</param>
        /// <returns>The line, or null when there is no first sign-in to use.</returns>
        internal static string? Read(string dataDirectory)
        {
            string path = Path.Combine(dataDirectory, FirstCredentialService.NoticeFileName);
            try
            {
                if (!File.Exists(path)) return null;
                bool code = File.ReadAllText(path).Contains("sign-in code", StringComparison.OrdinalIgnoreCase);
                return "The " + (code ? "one-time code" : "password") + " for the first sign-in is in " + path + ". Read it, then run: armada login" + (code ? " --code" : "");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
