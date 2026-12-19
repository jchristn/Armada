namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Armada.Helm.Commands;

    /// <summary>
    /// Reads the value and the expiry of a secret for the commands that write one. The value never comes from an argument, so it
    /// stays out of the shell's history and of the process list.
    /// </summary>
    internal static class SecretInput
    {
        /// <summary>
        /// The value from a file, standard input or a prompt without echo. Null after the problem was printed.
        /// </summary>
        internal static async Task<string?> ReadValueAsync(SecretValueSettings settings, CancellationToken token)
        {
            string? value;
            try
            {
                value = await ReadAsync(settings, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                HelmConsole.Error.MarkupLine("[red]The file could not be read:[/] " + Markup.Escape(ex.Message));
                return null;
            }

            if (!String.IsNullOrEmpty(value)) return value;
            HelmConsole.Error.MarkupLine("[red]No value.[/] Pipe it in, use --from-file <path>, or type it when asked.");
            return null;
        }

        /// <summary>
        /// An expiry from a date or a number of days. False after the problem was printed.
        /// </summary>
        internal static bool TryReadExpiry(string? text, out DateTime? expires)
        {
            expires = null;
            if (String.IsNullOrWhiteSpace(text)) return true;
            string trimmed = text.Trim();
            if (trimmed.EndsWith('d') && Int32.TryParse(trimmed.AsSpan(0, trimmed.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int days) && days > 0 && days <= 36500)
            {
                expires = DateTime.UtcNow.AddDays(days);
                return true;
            }

            if (DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeLocal, out DateTime at))
            {
                expires = at;
                return true;
            }

            HelmConsole.Error.MarkupLine("[red]Unknown expiry.[/] Use a date such as 2027-03-31, or a number of days such as 90d.");
            return false;
        }

        private static async Task<string?> ReadAsync(SecretValueSettings settings, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(settings.FromFile)) return await File.ReadAllTextAsync(settings.FromFile, token).ConfigureAwait(false);
            if (!Console.IsInputRedirected) return HelmSecretInput.Read("Value of " + settings.Name + ":");
            string text = await Console.In.ReadToEndAsync(token).ConfigureAwait(false);
            if (text.EndsWith("\r\n", StringComparison.Ordinal)) return text.Substring(0, text.Length - 2);
            return text.EndsWith('\n') ? text.Substring(0, text.Length - 1) : text;
        }
    }
}
