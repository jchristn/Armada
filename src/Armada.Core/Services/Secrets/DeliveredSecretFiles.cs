namespace Armada.Core.Services.Secrets
{
    using System;
    using System.IO;
    using System.Text;

    /// <summary>
    /// Takes delivered values out of a text file that a run wrote, such as the final message a CLI saves itself (AG-8.7).
    /// </summary>
    public static class DeliveredSecretFiles
    {
        /// <summary>
        /// Rewrite a file without delivered values. A file that holds none is not touched, and one that cannot be rewritten is
        /// emptied.
        /// </summary>
        /// <param name="path">File, or null.</param>
        /// <returns>True when a value was removed.</returns>
        public static bool Redact(string? path)
        {
            if (String.IsNullOrEmpty(path) || DeliveredSecrets.Current.IsEmpty || !File.Exists(path)) return false;
            try
            {
                string clean = DeliveredSecrets.Redact(File.ReadAllText(path), out bool redacted);
                if (redacted) File.WriteAllText(path, clean, new UTF8Encoding(false));
                return redacted;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Nothing has been read from it yet. Without this, the next reader would pass the value on.
                try { File.WriteAllText(path, String.Empty); }
                catch (Exception failed) when (failed is IOException || failed is UnauthorizedAccessException) { return false; }
                return true;
            }
        }
    }
}
