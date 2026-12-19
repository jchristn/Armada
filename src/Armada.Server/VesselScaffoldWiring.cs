namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Scaffolding;

    /// <summary>
    /// Composes new repositories (AG-6.16) into the Admiral: the scaffold service, the conversations its proposals appear in,
    /// and the end of a scaffolding mission, which pushes and registers what it wrote.
    /// </summary>
    internal static class VesselScaffoldWiring
    {
        private const string _Header = "[VesselScaffoldWiring] ";

        /// <summary>
        /// Create the scaffold service and connect it. Call before the routes and tools.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <exception cref="ArgumentNullException">Thrown when components is null.</exception>
        internal static void Apply(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            VesselScaffoldService scaffolds = new VesselScaffoldService(components.Database, components.Settings, components.Authority, components.VesselService, components.Logging)
            {
                Conversations = components.Conversations
            };
            components.VesselScaffolds = scaffolds;

            // A hosted Admiral runs missions on Harbors only, and what they write stays there, so it offers no scaffolding mission.
            if (!components.Settings.HostedMode) scaffolds.Missions = new ScaffoldMissions(components.Database, components.Admiral, components.ScratchWorkspaces);
            if (components.WebSocketHub != null)
            {
                components.WebSocketHub.EntityChanged += (entityType, entityId) =>
                {
                    if (entityType != "mission") return;
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await scaffolds.OnMissionEndedAsync(entityId, components.TokenSource.Token).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            components.Logging.Warn(_Header + "finishing the scaffold of mission " + entityId + " failed: " + ex.Message);
                        }
                    });
                };
            }

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        await scaffolds.SweepAsync(stop).ConfigureAwait(false);
                        await Task.Delay(AgentTaskWiring.SweepInterval, stop).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        components.Logging.Warn(_Header + "scaffold sweep failed: " + ex.Message);
                    }
                }
            });
        }
    }
}
