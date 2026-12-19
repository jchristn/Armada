namespace Armada.Tui.Screens.Publishing
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What one read of a release's publishing returned.
    /// </summary>
    internal class ReleasePipelineLoad
    {
        internal ReleaseRun? Run { get; set; } = null;

        internal ReleaseWorkflow? Workflow { get; set; } = null;

        internal string? LostPushId { get; set; } = null;

        internal List<PublishIntent> Intents { get; set; } = new List<PublishIntent>();

        internal List<Propagation> Dependents { get; set; } = new List<Propagation>();

        internal PublishingNames Names { get; } = new PublishingNames();

        internal string? Error { get; set; } = null;
    }
}
