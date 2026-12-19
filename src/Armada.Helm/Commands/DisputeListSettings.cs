namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada dispute list</c>.
    /// </summary>
    public class DisputeListSettings : BaseSettings
    {
        /// <summary>
        /// One dispute to show.
        /// </summary>
        [Description("ID of the disputed finding (fnd_ prefix): show both positions")]
        [CommandArgument(0, "[id]")]
        public string? Id { get; set; }

        /// <summary>
        /// State.
        /// </summary>
        [Description("Only Open, Decided or Cancelled ones")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }
    }
}
