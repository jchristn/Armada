namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;

    /// <summary>One measurement of <see cref="MeasurementLog"/>.</summary>
    public sealed class MeasurementLogEntry
    {
        /// <summary>Instrument.</summary>
        public string Name { get; set; } = "";

        /// <summary>Value.</summary>
        public double Value { get; set; } = 0;

        /// <summary>Tags, written <c>key=value</c>.</summary>
        public List<string> Tags { get; } = new List<string>();
    }
}
