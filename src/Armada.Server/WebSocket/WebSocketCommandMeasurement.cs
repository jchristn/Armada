namespace Armada.Server.WebSocket
{
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Measures one WebSocket command (AG-1.33): <c>armada.websocket.commands.total</c> and
    /// <c>armada.websocket.commands.duration</c>, by command and outcome. The command label is a name from the catalog. What
    /// a client sent for a name that is not in it is never a label.
    /// </summary>
    internal sealed class WebSocketCommandMeasurement
    {
        /// <summary>
        /// Command label of an action that is not in the catalog, of a removed one and of a message that could not be read.
        /// </summary>
        internal const string OtherCommand = "Other";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Commands = _Meter.CreateCounter<long>("armada.websocket.commands.total", null, "WebSocket commands by command and outcome");
        private static readonly Histogram<double> _Duration = _Meter.CreateHistogram<double>("armada.websocket.commands.duration", "s", "WebSocket command duration", null,
            new InstrumentAdvice<double> { HistogramBucketBoundaries = new double[] { 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60 } });

        private readonly long _Started = Stopwatch.GetTimestamp();

        /// <summary>
        /// The command, or null while none was recognized.
        /// </summary>
        internal WebSocketCommandDescriptor? Command { get; set; } = null;

        /// <summary>
        /// Record the command once, when it ends.
        /// </summary>
        /// <param name="outcome">How it ended.</param>
        internal void Record(WebSocketCommandOutcomeEnum outcome)
        {
            KeyValuePair<string, object?> command = new KeyValuePair<string, object?>("command", Command?.Name ?? OtherCommand);
            KeyValuePair<string, object?> result = new KeyValuePair<string, object?>("outcome", TelemetryLabel.Name(outcome));
            _Commands.Add(1, command, result);
            _Duration.Record(Stopwatch.GetElapsedTime(_Started).TotalSeconds, command, result);
        }

        /// <summary>
        /// The outcome of a reply.
        /// </summary>
        /// <param name="code">Error code of the reply, or null when it carries a result.</param>
        /// <returns>The outcome.</returns>
        internal static WebSocketCommandOutcomeEnum OutcomeOf(WebSocketCommandErrorCodeEnum? code)
        {
            switch (code)
            {
                case null:
                    return WebSocketCommandOutcomeEnum.Succeeded;
                case WebSocketCommandErrorCodeEnum.InternalError:
                case WebSocketCommandErrorCodeEnum.Unavailable:
                case WebSocketCommandErrorCodeEnum.ServiceUnavailable:
                case WebSocketCommandErrorCodeEnum.RequestTimeout:
                case WebSocketCommandErrorCodeEnum.GatewayTimeout:
                    return WebSocketCommandOutcomeEnum.Failed;
                default:
                    return WebSocketCommandOutcomeEnum.Refused;
            }
        }
    }
}
