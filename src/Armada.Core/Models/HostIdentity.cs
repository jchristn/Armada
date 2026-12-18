namespace Armada.Core.Models
{
    /// <summary>
    /// The computer and the operating system account a process runs under (AG-2.10). A Harbor sends it in its handshake.
    /// </summary>
    public class HostIdentity
    {
        /// <summary>
        /// Hash of the computer's own id. Two processes on one computer have the same value, and the id itself is not sent.
        /// </summary>
        public string MachineId { get; set; } = "";

        /// <summary>
        /// Name of the account.
        /// </summary>
        public string Account { get; set; } = "";

        /// <summary>
        /// Whether the process runs as root or an administrator, which reads every file of the computer.
        /// </summary>
        public bool Privileged { get; set; } = false;

        /// <summary>
        /// Whether the process runs in a container, where neither the id nor the files are those of the computer.
        /// </summary>
        public bool InContainer { get; set; } = false;
    }
}
