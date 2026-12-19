namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// Composes Insights (AG-9.2 to AG-9.6) into the Admiral: the rollup job with its loop, the service every surface reads,
    /// the weekly digest,
    /// and their retention.
    /// </summary>
    internal static class InsightsWiring
    {
        /// <summary>
        /// Time from the start of the Admiral to the first pass, so that a backfill does not compete with the start.
        /// </summary>
        internal static readonly TimeSpan FirstPassDelay = TimeSpan.FromSeconds(60);

        private const string _Header = "[InsightsWiring] ";

        /// <summary>
        /// Create the services and start the loop. Call after the retrospectives, the authority service and the desks.
        /// </summary>
        /// <param name="components">The Admiral's components.</param>
        /// <exception cref="ArgumentNullException">Thrown when components is null.</exception>
        internal static void Apply(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            InsightsRollupService rollup = new InsightsRollupService(components.Database, components.Settings, components.Logging, components.Retrospectives) { Pricing = () => components.UsagePricing };
            components.InsightsRollup = rollup;
            InboxService inbox = new InboxService(components.Database, components.Logging, components.Settings);
            components.Insights = new InsightsService(components.Database, components.Settings, rollup, components.Authority)
            {
                Backlog = (caller, token) => inbox.ReadBacklogAsync(caller, token)
            };
            components.Reports.Insights = components.Insights;
            components.Reports.Authority = components.Authority;
            components.Retunes.Insights = components.Insights;
            InsightsDigestService digest = new InsightsDigestService(components.Database, components.Settings, components.Logging, components.Insights, components.Notifications);
            RollupRetention retention = new RollupRetention(components.Database, components.Settings);
            components.Retention.Rules.Add(retention);
            components.TenantRetained.Add(retention);

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                TimeSpan wait = FirstPassDelay;
                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(wait, stop).ConfigureAwait(false);
                        wait = TimeSpan.FromMinutes(components.Settings.Insights.RollupIntervalMinutes);
                        await rollup.RunAsync(stop).ConfigureAwait(false);
                        await digest.RunAsync(stop).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        components.Logging.Warn(_Header + "rollup pass failed: " + ex.Message);
                    }
                }
            });
        }
    }
}
