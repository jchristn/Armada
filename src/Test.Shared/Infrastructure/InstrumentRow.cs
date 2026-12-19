namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;

    /// <summary>
    /// An instrument, as the code creates it or as docs/TELEMETRY.md lists it.
    /// </summary>
    public sealed class InstrumentRow
    {
        /// <summary>Name, such as <c>armada.turns.total</c>.</summary>
        public string Name { get; set; } = "";

        /// <summary>Name of the Prometheus series, without the suffixes of a histogram.</summary>
        public string Series { get; set; } = "";

        /// <summary>Counter, Gauge or Histogram.</summary>
        public string Kind { get; set; } = "";

        /// <summary>Label keys, in order.</summary>
        public List<string> Labels { get; set; } = new List<string>();

        /// <summary>The dashboards that show it, or "API only".</summary>
        public string ShownOn { get; set; } = "";
    }
}
