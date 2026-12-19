namespace Armada.Core.Hosting
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Text;

    /// <summary>
    /// Builds the commands that show a desktop notification on each platform. The text can come from outside (an issue's title),
    /// so it is only ever passed as data: an argument, or escaped in the toast's XML.
    /// </summary>
    public static class DesktopNotificationBuilder
    {
        /// <summary>
        /// Longest body shown.
        /// </summary>
        public const int MaxBodyChars = 300;

        private const string _WindowsAppId = "{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\\WindowsPowerShell\\v1.0\\powershell.exe";

        /// <summary>
        /// The command. On Windows a click on the notification opens the address. On Linux the command waits, and writes
        /// "default" when the notification is clicked. On macOS this is the plain form, for a Harbor that does not run from
        /// its app bundle, and a click opens nothing.
        /// </summary>
        /// <param name="platform">Target platform.</param>
        /// <param name="title">First line.</param>
        /// <param name="body">Text under it.</param>
        /// <param name="url">Address a click opens, or null.</param>
        /// <returns>The launch.</returns>
        /// <exception cref="ArgumentNullException">title is null or empty.</exception>
        /// <exception cref="PlatformNotSupportedException">platform is unsupported.</exception>
        public static ShellLaunch Build(HostPlatformEnum platform, string title, string? body, string? url)
        {
            if (String.IsNullOrWhiteSpace(title)) throw new ArgumentNullException(nameof(title));
            string first = Clean(title, 120);
            string text = Clean(body, MaxBodyChars);
            switch (platform)
            {
                case HostPlatformEnum.MacOS:
                    return new ShellLaunch
                    {
                        FileName = "osascript",
                        Arguments = new List<string> { "-e", "on run argv", "-e", "display notification (item 2 of argv) with title (item 1 of argv)", "-e", "end run", "--", first, text }
                    };
                case HostPlatformEnum.Windows:
                    string launch = url == null ? "" : " activationType=\"protocol\" launch=\"" + WebUtility.HtmlEncode(url) + "\"";
                    string xml = "<toast" + launch + "><visual><binding template=\"ToastGeneric\"><text>" + WebUtility.HtmlEncode(first) + "</text><text>" + WebUtility.HtmlEncode(text) + "</text></binding></visual></toast>";
                    string script = "$null = [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]; "
                        + "$null = [Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime]; "
                        + "$x = New-Object Windows.Data.Xml.Dom.XmlDocument; "
                        + "$x.LoadXml([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)) + "'))); "
                        + "[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier('" + _WindowsAppId + "').Show((New-Object Windows.UI.Notifications.ToastNotification $x))";
                    return new ShellLaunch
                    {
                        FileName = "powershell.exe",
                        Arguments = new List<string> { "-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(script)) }
                    };
                case HostPlatformEnum.Linux:
                    List<string> arguments = new List<string> { "--app-name=Armada Harbor" };
                    if (url != null) arguments.AddRange(new string[] { "--action=default=Open", "--wait" });
                    // The body may be shown as markup.
                    arguments.AddRange(new string[] { "--", first, WebUtility.HtmlEncode(text) });
                    return new ShellLaunch { FileName = "notify-send", Arguments = arguments };
                default:
                    throw new PlatformNotSupportedException("Desktop notifications are not supported on " + platform + ".");
            }
        }

        private static string Clean(string? text, int max)
        {
            StringBuilder clean = new StringBuilder();
            foreach (char c in (text ?? String.Empty).Trim())
            {
                if (Char.IsControl(c) && c != '\n') continue;
                clean.Append(c);
            }

            return clean.Length <= max ? clean.ToString() : clean.ToString(0, max - 3) + "...";
        }
    }
}
