namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One generated command for one shell.
    /// </summary>
    public class RuntimeLoginShellCommand
    {
        /// <summary>
        /// Shell the command is written for.
        /// </summary>
        public HostShellEnum Shell { get; set; } = HostShellEnum.Posix;

        /// <summary>
        /// The command text, ready to paste.
        /// </summary>
        public string Command { get; set; } = "";
    }
}
