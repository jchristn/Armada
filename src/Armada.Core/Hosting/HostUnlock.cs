namespace Armada.Core.Hosting
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Asks the person at this computer for the operating system's own unlock: Touch ID or the account password on macOS, Windows
    /// Hello on Windows and polkit on Linux (AG-8.33). Anything but a clear yes is a no.
    /// </summary>
    public sealed class HostUnlock
    {
        #region Private-Members

        private const string _Yes = "unlocked";
        private const string _MacScript = "function run(argv){ObjC.import('LocalAuthentication');ObjC.import('Foundation');var c=$.LAContext.alloc.init;var d=false,o=false;"
            + "c.evaluatePolicyLocalizedReasonReply(2,$(argv[0]),function(s,e){o=s;d=true;});"
            + "while(!d)$.NSRunLoop.currentRunLoop.runUntilDate($.NSDate.dateWithTimeIntervalSinceNow(0.1));return o?'unlocked':'refused';}";
        private const string _WindowsScript = "$ErrorActionPreference='Stop';Add-Type -AssemblyName System.Runtime.WindowsRuntime;"
            + "$null=[Windows.Security.Credentials.UI.UserConsentVerifier,Windows.Security.Credentials.UI,ContentType=WindowsRuntime];"
            + "$op=[Windows.Security.Credentials.UI.UserConsentVerifier]::RequestVerificationAsync($env:ARMADA_UNLOCK_REASON);"
            + "$as=([System.WindowsRuntimeSystemExtensions].GetMethods()|?{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0];"
            + "$t=$as.MakeGenericMethod([Windows.Security.Credentials.UI.UserConsentVerificationResult]).Invoke($null,@($op));$t.Wait();if($t.Result -eq 'Verified'){'unlocked'}else{'refused'}";
        private readonly Func<ProcessStartInfo, CancellationToken, Task<string>> _Run;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="run">Runs the prompt and gives what it printed. Null runs it on this computer.</param>
        public HostUnlock(Func<ProcessStartInfo, CancellationToken, Task<string>>? run = null)
        {
            _Run = run ?? RunAsync;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask, and wait for the answer.
        /// </summary>
        /// <param name="reason">What the prompt says it is for. It completes "Armada wants to".</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True only when the operating system confirmed the person.</returns>
        /// <exception cref="ArgumentNullException">The reason is missing.</exception>
        public async Task<bool> AskAsync(string reason, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(reason)) throw new ArgumentNullException(nameof(reason));
            try
            {
                string answer = await _Run(Prompt(reason), token).ConfigureAwait(false);
                return String.Equals(answer.Trim(), _Yes, StringComparison.Ordinal);
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                return false;
            }
        }

        #endregion

        #region Private-Methods

        private static ProcessStartInfo Prompt(string reason)
        {
            List<string> arguments;
            string program;
            if (OperatingSystem.IsMacOS())
            {
                program = "/usr/bin/osascript";
                arguments = new List<string> { "-l", "JavaScript", "-e", _MacScript, reason };
            }
            else if (OperatingSystem.IsWindows())
            {
                program = System.IO.Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
                arguments = new List<string> { "-NoProfile", "-NonInteractive", "-Command", _WindowsScript };
            }
            else
            {
                program = "/usr/bin/pkexec";
                arguments = new List<string> { "--disable-internal-agent", "/bin/echo", _Yes };
            }

            ProcessStartInfo start = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            foreach (string argument in arguments) start.ArgumentList.Add(argument);
            start.Environment["ARMADA_UNLOCK_REASON"] = reason;
            return start;
        }

        private static async Task<string> RunAsync(ProcessStartInfo start, CancellationToken token)
        {
            using (Process process = Process.Start(start) ?? throw new InvalidOperationException("The prompt did not start."))
            {
                try
                {
                    string output = await process.StandardOutput.ReadToEndAsync(token).ConfigureAwait(false);
                    await process.WaitForExitAsync(token).ConfigureAwait(false);
                    return process.ExitCode == 0 ? output : String.Empty;
                }
                catch (OperationCanceledException)
                {
                    process.Kill(true);
                    throw;
                }
            }
        }

        #endregion
    }
}
