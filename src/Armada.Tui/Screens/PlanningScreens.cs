namespace Armada.Tui.Screens
{
    using System;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Plans;
    using Armada.Tui.Screens.Tools;
    using Armada.Tui.Screens.Workspaces;

    /// <summary>
    /// Registers the pipeline composer, plan review, artifacts, scratch workspaces and tool servers with the screen factory.
    /// </summary>
    public static class PlanningScreens
    {
        /// <summary>
        /// Register each screen.
        /// </summary>
        /// <param name="screens">Screen factory.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="screens"/> is null.</exception>
        public static void Register(ScreenFactory screens)
        {
            ArgumentNullException.ThrowIfNull(screens);
            screens.Register("PipelineComposeScreen", (m, c) => new PipelineComposeScreen(m, c));
            screens.Register("PlanReviewScreen", (m, c) => new PlanReviewScreen(m, c));
            screens.Register("ArtifactsScreen", (m, c) => new ArtifactsScreen(m, c));
            screens.Register("ArtifactScreen", (m, c) => new ArtifactScreen(m, c));
            screens.Register("ScratchWorkspaceScreen", (m, c) => new ScratchWorkspaceScreen(m, c));
            screens.Register("ToolServersScreen", (m, c) => new ToolServersScreen(m, c));
            screens.Register("ToolServerScreen", (m, c) => new ToolServerScreen(m, c));
        }
    }
}
