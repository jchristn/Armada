namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using Armada.Core;

    /// <summary>
    /// Every instrument the Admiral has, read three ways: from the source, from the running meters, and from the table of
    /// docs/TELEMETRY.md. A new instrument is found without being registered here.
    /// </summary>
    public static class InstrumentCatalog
    {
        /// <summary>Heading of the table in docs/TELEMETRY.md.</summary>
        public const string Heading = "### Every instrument";

        private static readonly string[] _Projects = { "Armada.Core", "Armada.Server" };

        /// <summary>Folder of the compose stack's observability files.</summary>
        /// <returns>Full path.</returns>
        public static string Observability() => Path.Combine(DashboardSource.RepoRoot(), "docker", "armada", "observability");

        /// <summary>Names of the instruments the source creates.</summary>
        /// <returns>Names in order.</returns>
        public static List<string> InSource()
        {
            return Files().SelectMany(f => Regex.Matches(File.ReadAllText(f), "Create(?:Counter|Histogram|UpDownCounter|ObservableGauge|ObservableCounter)<\\w+>\\(\\s*\"([^\"]+)\"").Select(m => m.Groups[1].Value)).OrderBy(n => n, StringComparer.Ordinal).ToList();
        }

        /// <summary>The instruments the types of the Admiral publish on the Armada meter.</summary>
        /// <returns>One row per name, without labels.</returns>
        public static List<InstrumentRow> Published()
        {
            HashSet<string> owners = Files().Select(f => Path.GetFileNameWithoutExtension(f)!).ToHashSet(StringComparer.Ordinal);
            foreach (Assembly assembly in new[] { typeof(ArmadaMetrics).Assembly, typeof(Armada.Server.A2A.A2AHost).Assembly })
                foreach (Type type in assembly.GetTypes().Where(t => owners.Contains(t.Name) && !t.ContainsGenericParameters)) RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            SortedDictionary<string, InstrumentRow> rows = new SortedDictionary<string, InstrumentRow>(StringComparer.Ordinal);
            using MeterListener listener = new MeterListener();
            listener.InstrumentPublished = (instrument, current) =>
            {
                if (instrument.Meter.Name == ArmadaMetrics.MeterName && !instrument.Name.StartsWith("armada.tui.", StringComparison.Ordinal)) rows[instrument.Name] = Row(instrument);
            };
            listener.Start();
            return rows.Values.ToList();
        }

        /// <summary>The rows of the table in docs/TELEMETRY.md.</summary>
        /// <returns>Rows in the order of the table.</returns>
        public static List<InstrumentRow> Documented()
        {
            string text = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs", "TELEMETRY.md"));
            int start = text.IndexOf(Heading, StringComparison.Ordinal);
            if (start < 0) return new List<InstrumentRow>();
            int end = text.IndexOf("\n#", start + Heading.Length, StringComparison.Ordinal);
            List<InstrumentRow> rows = new List<InstrumentRow>();
            foreach (string line in text.Substring(start, (end < 0 ? text.Length : end) - start).Split('\n').Where(l => l.StartsWith("| `armada.", StringComparison.Ordinal)))
            {
                string[] cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                rows.Add(new InstrumentRow { Name = cells[0].Trim('`'), Series = cells[1].Trim('`'), Kind = cells[2], Labels = Regex.Matches(cells[3], "`([^`]+)`").Select(m => m.Groups[1].Value).ToList(), ShownOn = cells[4] });
            }

            return rows;
        }

        /// <summary>The shipped Grafana dashboards by file name.</summary>
        /// <returns>Dashboards.</returns>
        public static SortedDictionary<string, GrafanaDashboardFile> Dashboards()
        {
            SortedDictionary<string, GrafanaDashboardFile> dashboards = new SortedDictionary<string, GrafanaDashboardFile>(StringComparer.Ordinal);
            foreach (string file in Directory.GetFiles(Path.Combine(Observability(), "grafana", "dashboards"), "*.json"))
                dashboards[Path.GetFileNameWithoutExtension(file)] = JsonSerializer.Deserialize<GrafanaDashboardFile>(File.ReadAllText(file))!;
            return dashboards;
        }

        /// <summary>The series an expression reads, without the suffixes of a histogram.</summary>
        /// <param name="expression">PromQL.</param>
        /// <param name="rows">The instruments there are.</param>
        /// <param name="unknown">Names in the expression that no instrument has.</param>
        /// <returns>The instruments it reads.</returns>
        public static List<InstrumentRow> Read(string expression, IReadOnlyCollection<InstrumentRow> rows, out List<string> unknown)
        {
            List<InstrumentRow> read = new List<InstrumentRow>();
            unknown = new List<string>();
            foreach (string name in Regex.Matches(expression, "armada_[a-z0-9_]+").Select(m => m.Value).Distinct())
            {
                InstrumentRow? row = rows.FirstOrDefault(r => r.Kind == "Histogram" ? name == r.Series + "_bucket" || name == r.Series + "_sum" || name == r.Series + "_count" : name == r.Series);
                if (row == null) unknown.Add(name);
                else read.Add(row);
            }

            return read;
        }

        /// <summary>The dashboards that show an instrument, or "API only".</summary>
        /// <param name="row">Instrument.</param>
        /// <param name="dashboards">Dashboards.</param>
        /// <returns>Titles without the leading "Armada", with commas.</returns>
        public static string ShownOn(InstrumentRow row, SortedDictionary<string, GrafanaDashboardFile> dashboards)
        {
            List<string> titles = dashboards.Values.Where(d => d.Panels.SelectMany(p => p.Targets).Any(t => Read(t.Expr, new[] { row }, out _).Count > 0)).Select(d => d.Title.Replace("Armada ", "", StringComparison.Ordinal)).ToList();
            return titles.Count == 0 ? "API only" : String.Join(", ", titles);
        }

        private static List<string> Files()
        {
            string src = Path.Combine(DashboardSource.RepoRoot(), "src");
            return _Projects.SelectMany(p => Directory.GetFiles(Path.Combine(src, p), "*.cs", SearchOption.AllDirectories)).Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && Regex.IsMatch(File.ReadAllText(f), "new Meter\\(")).ToList();
        }

        // The names the collector gives: dots become underscores, the unit and "total" become suffixes when they are not there.
        private static InstrumentRow Row(Instrument instrument)
        {
            Type type = instrument.GetType().GetGenericTypeDefinition();
            string kind = type == typeof(Counter<>) || type == typeof(ObservableCounter<>) ? "Counter" : type == typeof(Histogram<>) ? "Histogram" : "Gauge";
            string series = instrument.Name.Replace('.', '_');
            string suffix = instrument.Unit == "s" ? "_seconds" : instrument.Unit == "By" ? "_bytes" : "";
            if (!series.EndsWith(suffix, StringComparison.Ordinal)) series += suffix;
            if (kind == "Counter" && !series.EndsWith("_total", StringComparison.Ordinal)) series += "_total";
            return new InstrumentRow { Name = instrument.Name, Series = series, Kind = kind };
        }
    }
}
