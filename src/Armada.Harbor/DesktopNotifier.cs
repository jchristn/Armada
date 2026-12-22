namespace Armada.Harbor
{
    using System;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Threading.Tasks;
    using Armada.Core.Hosting;

    /// <summary>
    /// Shows operating system notifications. A click opens the notification's address.
    /// </summary>
    public static class DesktopNotifier
    {
        private static Action<string>? _Open;

        /// <summary>
        /// Prepare notifications.
        /// </summary>
        /// <param name="open">Opens the address of a notification that was clicked; may be called on any thread.</param>
        /// <exception cref="ArgumentNullException">open is null.</exception>
        public static void Initialize(Action<string> open)
        {
            _Open = open ?? throw new ArgumentNullException(nameof(open));
            if (MacActivationPolicy.IsRunningFromBundle()) MacUserNotifications.Initialize(open);
        }

        /// <summary>
        /// Show a notification.
        /// </summary>
        /// <param name="title">First line.</param>
        /// <param name="body">Text under it.</param>
        /// <param name="url">Address a click opens, or null.</param>
        /// <param name="error">Why it could not be shown.</param>
        /// <returns>True when it was handed to the system.</returns>
        public static bool Show(string title, string body, string? url, out string? error)
        {
            error = null;
            // A notice with no title of its own (a Needs You item named by nobody) still reaches the person.
            if (String.IsNullOrWhiteSpace(title)) title = "Armada Harbor";
            if (MacUserNotifications.Show(title, body, url)) return true;
            try
            {
                HostPlatformEnum platform = RegistrationContext.DetectPlatform();
                ShellLaunch launch = DesktopNotificationBuilder.Build(platform, title, body, url);
                ProcessStartInfo start = new ProcessStartInfo(launch.FileName) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                foreach (string argument in launch.Arguments) start.ArgumentList.Add(argument);
                Process? process = Process.Start(start);
                if (process != null) _ = FollowAsync(process, platform == HostPlatformEnum.Linux ? title : null, body, url);
                return true;
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException || ex is PlatformNotSupportedException)
            {
                error = ex.Message;
                return false;
            }
        }

        // Linux only: notify-send says which action was chosen. One too old for actions fails, and is asked again without.
        private static async Task FollowAsync(Process process, string? linuxTitle, string body, string? url)
        {
            using (process)
            {
                string answer = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
                await process.WaitForExitAsync().ConfigureAwait(false);
                if (linuxTitle == null || url == null) return;
                if (process.ExitCode != 0) Show(linuxTitle, body, null, out string? _);
                else if (answer.Trim() == "default") _Open?.Invoke(url);
            }
        }
    }
}
