namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Armada.Tui.Text;

    /// <summary>
    /// What an artifact is and how the terminal shows it. Its content may come from an agent or from outside Armada, so it is
    /// only ever shown as text and never run.
    /// </summary>
    public static class ArtifactWords
    {
        #region Public-Members

        /// <summary>
        /// The largest content read into a preview, in bytes.
        /// </summary>
        public const long MaxPreviewBytes = 1024L * 1024L;

        /// <summary>
        /// Most rows of a table shown in a preview.
        /// </summary>
        public const int MaxPreviewRows = 200;

        #endregion

        #region Private-Members

        private const int MaxColumnWidth = 32;

        private static readonly Dictionary<string, ArtifactViewEnum> _ByExtension = new Dictionary<string, ArtifactViewEnum>(StringComparer.OrdinalIgnoreCase)
        {
            [".md"] = ArtifactViewEnum.Markdown, [".markdown"] = ArtifactViewEnum.Markdown, [".json"] = ArtifactViewEnum.Json, [".csv"] = ArtifactViewEnum.Table, [".tsv"] = ArtifactViewEnum.Table,
            [".txt"] = ArtifactViewEnum.Text, [".log"] = ArtifactViewEnum.Text, [".xml"] = ArtifactViewEnum.Text, [".yaml"] = ArtifactViewEnum.Text, [".yml"] = ArtifactViewEnum.Text, [".toml"] = ArtifactViewEnum.Text,
            [".diff"] = ArtifactViewEnum.Text, [".patch"] = ArtifactViewEnum.Text, [".svg"] = ArtifactViewEnum.Text, [".html"] = ArtifactViewEnum.Text, [".htm"] = ArtifactViewEnum.Text, [".sql"] = ArtifactViewEnum.Text, [".sh"] = ArtifactViewEnum.Text
        };

        private static readonly HashSet<string> _TextTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "application/xml", "application/yaml", "application/x-yaml", "application/toml", "application/javascript", "application/x-sh", "application/sql", "image/svg+xml"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// How to show an artifact: by its media type, and by the ending of its name when the type says little.
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <returns>View.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="artifact"/> is null.</exception>
        public static ArtifactViewEnum View(Artifact artifact)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            string type = (artifact.MediaType ?? "").Split(';')[0].Trim().ToLowerInvariant();
            if (type == "text/markdown") return ArtifactViewEnum.Markdown;
            if (type == "application/json" || type.EndsWith("+json", StringComparison.Ordinal)) return ArtifactViewEnum.Json;
            if (type == "text/csv" || type == "text/tab-separated-values") return ArtifactViewEnum.Table;
            if (type.Length == 0 || type == "text/plain" || type == "application/octet-stream")
            {
                if (_ByExtension.TryGetValue(Path.GetExtension(artifact.Name ?? ""), out ArtifactViewEnum byName)) return byName;
                return type == "text/plain" ? ArtifactViewEnum.Text : ArtifactViewEnum.None;
            }

            return type.StartsWith("text/", StringComparison.Ordinal) || _TextTypes.Contains(type) ? ArtifactViewEnum.Text : ArtifactViewEnum.None;
        }

        /// <summary>
        /// Why the content is not shown, or null when it is.
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <returns>English sentence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="artifact"/> is null.</exception>
        public static string? NotShown(Artifact artifact)
        {
            if (View(artifact) == ArtifactViewEnum.None) return "A terminal cannot show this kind of file. Press s to save it, then open it in another program.";
            return artifact.SizeBytes > MaxPreviewBytes ? "This file is too large to show here. Press s to save it." : null;
        }

        /// <summary>
        /// Who stored an artifact.
        /// </summary>
        /// <param name="origin">Origin.</param>
        /// <returns>English text.</returns>
        public static string Origin(ArtifactOriginEnum origin)
        {
            switch (origin)
            {
                case ArtifactOriginEnum.Mission: return "A mission";
                case ArtifactOriginEnum.Turn: return "An answer in a conversation";
                case ArtifactOriginEnum.A2A: return "An outside agent";
                default: return "A person";
            }
        }

        /// <summary>
        /// A file name to save an artifact under: the last part of its name, without characters a file system refuses.
        /// </summary>
        /// <param name="name">Name of the artifact.</param>
        /// <returns>File name.</returns>
        public static string FileName(string? name)
        {
            string last = (name ?? "").Replace('\\', '/').Split('/').Last();
            string safe = new string(last.Select(c => Char.IsControl(c) || "<>:\"|?*".Contains(c) ? '_' : c).ToArray()).Trim().TrimStart('.');
            return safe.Length == 0 ? "artifact" : safe;
        }

        /// <summary>
        /// Text without the control characters a terminal would obey.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>Text that only prints.</returns>
        public static string Printable(string? text)
        {
            if (String.IsNullOrEmpty(text)) return "";
            StringBuilder clean = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c == '\n') clean.Append(c);
                else if (c == '\t') clean.Append("    ");
                else if (!Char.IsControl(c)) clean.Append(c);
            }

            return clean.ToString();
        }

        /// <summary>
        /// Add the content of an artifact to a document.
        /// </summary>
        /// <param name="doc">Document.</param>
        /// <param name="artifact">Artifact.</param>
        /// <param name="content">Content.</param>
        /// <returns>The document.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static OpsDocument Build(OpsDocument doc, Artifact artifact, byte[] content)
        {
            ArgumentNullException.ThrowIfNull(doc);
            ArgumentNullException.ThrowIfNull(artifact);
            ArgumentNullException.ThrowIfNull(content);
            string text = Encoding.UTF8.GetString(content);
            if (String.IsNullOrWhiteSpace(text)) return doc.Note("This file is empty.");
            switch (View(artifact))
            {
                case ArtifactViewEnum.Markdown:
                    return doc.Markdown(Printable(text));
                case ArtifactViewEnum.Table:
                    List<List<string>> rows = CsvRows.Read(text, MaxPreviewRows + 2);
                    if (rows.Count == 0) return doc.Note("This file is empty.");
                    int width = rows.Max(r => r.Count);
                    Table(doc, rows.Take(MaxPreviewRows + 1).Select(r => Cells(r, width)).ToList(), width);
                    if (rows.Count > MaxPreviewRows + 1) doc.Note(doc.Loc.T("Showing the first {{count}} rows. Press s to save the whole file.", LocalizationArgs.Of("count", MaxPreviewRows)));
                    return doc;
                case ArtifactViewEnum.Json:
                    return Lines(doc, Indented(text));
                default:
                    return Lines(doc, text);
            }
        }

        /// <summary>
        /// One line under the name of an artifact: what it is, how large, who made it and when.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="artifact">Artifact.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Line(TuiContext context, Artifact artifact)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(artifact);
            string who = context.Names.Employee(artifact.EmployeeId) ?? context.Loc.T(Origin(artifact.Origin));
            return EntityUi.Bytes(artifact.SizeBytes) + "  " + who + "  " + EntityUi.When(context, artifact.CreatedUtc);
        }

        #endregion

        #region Private-Methods

        private static OpsDocument Lines(OpsDocument doc, string text)
        {
            foreach (string line in Printable(text).Split('\n'))
            {
                if (line.Length == 0) doc.Blank();
                else doc.Text(line);
            }

            return doc;
        }

        // The first row is the heading, as the file names its own columns; it is never translated.
        private static void Table(OpsDocument doc, List<List<string>> rows, int columns)
        {
            List<int> widths = Enumerable.Range(0, columns).Select(i => Math.Min(MaxColumnWidth, rows.Max(r => TextCells.Width(r[i])))).ToList();
            for (int n = 0; n < rows.Count; n++)
            {
                string line = String.Join("  ", rows[n].Select((cell, i) => TextCells.PadRight(TextCells.Truncate(cell, widths[i]), widths[i]))).TrimEnd();
                doc.Text(line.Length == 0 ? " " : line, n == 0 ? doc.Theme.GridHeader : null);
            }
        }

        private static List<string> Cells(List<string> row, int width)
        {
            List<string> cells = row.Select(c => Printable(c).Replace('\n', ' ')).ToList();
            while (cells.Count < width) cells.Add("");
            return cells;
        }

        private static string Indented(string text)
        {
            try
            {
                using JsonDocument json = JsonDocument.Parse(text);
                return JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (JsonException)
            {
                // Shown as it came.
                return text;
            }
        }

        #endregion
    }
}
