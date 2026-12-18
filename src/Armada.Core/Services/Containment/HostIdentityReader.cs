namespace Armada.Core.Services.Containment
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Runtime.Versioning;
    using System.Security.Cryptography;
    using System.Text;
    using Armada.Core.Models;
    using Microsoft.Win32;

    /// <summary>
    /// Reads the computer and the account this process runs under.
    /// </summary>
    public static class HostIdentityReader
    {
        private static readonly Lazy<HostIdentity> _Current = new Lazy<HostIdentity>(Read);

        /// <summary>
        /// The identity of this process. It does not change while the process runs.
        /// </summary>
        public static HostIdentity Current => _Current.Value;

        private static HostIdentity Read()
        {
            string id = ReadMachineId() ?? "name:" + Environment.MachineName;
            return new HostIdentity
            {
                MachineId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("armada-host:" + id.Trim()))).Substring(0, 32).ToLowerInvariant(),
                Account = OperatingSystem.IsWindows() ? Environment.UserDomainName + "\\" + Environment.UserName : Environment.UserName,
                Privileged = Environment.IsPrivilegedProcess,
                InContainer = IsContainer()
            };
        }

        private static string? ReadMachineId()
        {
            try
            {
                if (OperatingSystem.IsWindows()) return ReadMachineGuid();
                if (OperatingSystem.IsMacOS()) return ReadKernelUuid();
                foreach (string path in new[] { "/etc/machine-id", "/var/lib/dbus/machine-id" })
                {
                    string id = File.Exists(path) ? File.ReadAllText(path).Trim() : "";
                    if (id.Length > 0) return id;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                // The computer's name stands in for an id that cannot be read.
            }

            return null;
        }

        private static bool IsContainer()
        {
            return String.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase)
                || !String.IsNullOrEmpty(Environment.GetEnvironmentVariable("KUBERNETES_SERVICE_HOST"))
                || (!OperatingSystem.IsWindows() && (File.Exists("/.dockerenv") || File.Exists("/run/.containerenv")));
        }

        [SupportedOSPlatform("windows")]
        private static string? ReadMachineGuid()
        {
            return Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Cryptography", "MachineGuid", null) as string;
        }

        private static string? ReadKernelUuid()
        {
            byte[] buffer = new byte[64];
            nint length = buffer.Length;
            if (SysctlByName("kern.uuid", buffer, ref length, IntPtr.Zero, 0) != 0 || length <= 1) return null;
            return Encoding.ASCII.GetString(buffer, 0, (int)length).TrimEnd('\0');
        }

        [DllImport("libc", EntryPoint = "sysctlbyname")]
        private static extern int SysctlByName([MarshalAs(UnmanagedType.LPStr)] string name, byte[] value, ref nint length, IntPtr newValue, nint newLength);
    }
}
