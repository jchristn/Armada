namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada blackbox storage migrate</c>.
    /// </summary>
    public class BlackBoxStorageMigrateSettings : OutputSettings
    {
        /// <summary>
        /// Target.
        /// </summary>
        [Description("Target storage: Database, Disk, S3, AzureBlob, GoogleCloud, Cifs, Nfs")]
        [CommandOption("--to <TARGET>")]
        public string? To { get; set; }

        /// <summary>
        /// Source.
        /// </summary>
        [Description("Source storage (default every other target)")]
        [CommandOption("--from <TARGET>")]
        public string? From { get; set; }

        /// <summary>
        /// Delete the source.
        /// </summary>
        [Description("Delete each source copy once its copy is verified (default: keep the source)")]
        [CommandOption("--delete-source")]
        public bool DeleteSource { get; set; } = false;

        /// <summary>
        /// Batch size.
        /// </summary>
        [Description("Entries per batch")]
        [CommandOption("--batch-size <COUNT>")]
        public int? BatchSize { get; set; }
    }
}
