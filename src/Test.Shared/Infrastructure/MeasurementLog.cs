namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using Armada.Core;

    /// <summary>
    /// Records what the instruments of the Armada meter report while it is open.
    /// </summary>
    public sealed class MeasurementLog : IDisposable
    {
        /// <summary>The measurements, oldest first.</summary>
        public List<MeasurementLogEntry> Entries => _Entries.ToList();

        private readonly ConcurrentQueue<MeasurementLogEntry> _Entries = new ConcurrentQueue<MeasurementLogEntry>();
        private readonly MeterListener _Listener = new MeterListener();

        /// <summary>Start listening to the instruments whose name starts with a prefix.</summary>
        /// <param name="prefixes">Prefixes.</param>
        public MeasurementLog(params string[] prefixes)
        {
            _Listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == ArmadaMetrics.MeterName && prefixes.Any(p => instrument.Name.StartsWith(p, StringComparison.Ordinal))) listener.EnableMeasurementEvents(instrument);
            };
            _Listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) => Add(instrument, value, tags));
            _Listener.SetMeasurementEventCallback<int>((instrument, value, tags, state) => Add(instrument, value, tags));
            _Listener.SetMeasurementEventCallback<double>((instrument, value, tags, state) => Add(instrument, value, tags));
            _Listener.Start();
        }

        /// <summary>Read the gauges now.</summary>
        public void ReadGauges()
        {
            _Listener.RecordObservableInstruments();
        }

        /// <summary>Sum of an instrument over the measurements that carry every given tag, written <c>key=value</c>.</summary>
        /// <param name="name">Instrument.</param>
        /// <param name="tags">Tags.</param>
        /// <returns>The sum.</returns>
        public double Sum(string name, params string[] tags)
        {
            return Entries.Where(e => e.Name == name && tags.All(e.Tags.Contains)).Sum(e => e.Value);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Listener.Dispose();
        }

        private void Add(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            MeasurementLogEntry entry = new MeasurementLogEntry { Name = instrument.Name, Value = value };
            foreach (KeyValuePair<string, object?> tag in tags) entry.Tags.Add(tag.Key + "=" + tag.Value);
            _Entries.Enqueue(entry);
        }
    }
}
