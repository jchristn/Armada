namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;

    /// <summary>
    /// Looks for made-up secret values in what an Admiral keeps and sends (AG-11.4, R8). It knows its own list of the forms a value
    /// takes, and does not ask the product for it. Archives are opened, and a SQLite file is also read row by row, because a long
    /// value lies in pieces in the file. Finds are told by name and place, never with the value. Thread safe.
    /// </summary>
    public sealed class CanarySearch
    {
        /// <summary>
        /// How many texts and files were searched in each place.
        /// </summary>
        public ConcurrentDictionary<string, int> Searched { get; } = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// Where a value was found, and in which form.
        /// </summary>
        public ConcurrentQueue<string> Found { get; } = new ConcurrentQueue<string>();

        private readonly Dictionary<string, string> _Forms = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Number of forms that are looked for.
        /// </summary>
        public int Forms => _Forms.Count;

        /// <summary>
        /// Look for a value from now on, whole, line by line, and encoded. Call before the first search.
        /// </summary>
        /// <param name="name">What to call it in a find.</param>
        /// <param name="value">The made-up value.</param>
        public void Watch(string name, string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            List<string> parts = value.Split('\n').Select(l => l.Trim()).Where(l => l.Length >= 16 && !l.StartsWith("-----", StringComparison.Ordinal)).ToList();
            if (parts.Count > 1 || value.Contains('\n', StringComparison.Ordinal)) parts.Add(value);
            foreach (string part in parts)
            {
                Add(name + " as it is", part);
                Add(name + " URL-encoded", Uri.EscapeDataString(part));
                Add(name + " in JSON", JsonSerializer.Serialize(part).Trim('"'));
                Add(name + " in JSON with escaped slashes", part.Replace("/", "\\/", StringComparison.Ordinal));
                Add(name + " in hex", Convert.ToHexString(Encoding.UTF8.GetBytes(part)));
                Add(name + " in hex", Convert.ToHexString(Encoding.UTF8.GetBytes(part)).ToLower(CultureInfo.InvariantCulture));
                // Base64 differs with the place of the value in the encoded text, as in "user:password". The ends depend on the neighbors.
                for (int before = 0; before < 3; before++)
                {
                    string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(new string(' ', before) + part)).TrimEnd('=');
                    string middle = encoded.Substring(before == 0 ? 0 : 4, encoded.Length - (before == 0 ? 2 : 6));
                    Add(name + " in base64", middle);
                    Add(name + " in base64 for URLs", middle.Replace('+', '-').Replace('/', '_'));
                }
            }
        }

        /// <summary>
        /// Search a text.
        /// </summary>
        /// <param name="place">The kind of place, which is counted.</param>
        /// <param name="what">Which one.</param>
        /// <param name="text">The text.</param>
        public void Text(string place, string what, string? text)
        {
            Searched.AddOrUpdate(place, 1, (key, count) => count + 1);
            Look(place, what, text ?? "");
        }

        /// <summary>
        /// Search the content of a file, and what is packed in it.
        /// </summary>
        /// <param name="place">The kind of place, which is counted.</param>
        /// <param name="what">Which one.</param>
        /// <param name="data">The content.</param>
        public void Bytes(string place, string what, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);
            Searched.AddOrUpdate(place, 1, (key, count) => count + 1);
            Look(place, what, Encoding.Latin1.GetString(data));
            if (data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b)
            {
                using GZipStream packed = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
                using MemoryStream plain = new MemoryStream();
                packed.CopyTo(plain);
                Bytes(place, what + " (unpacked)", plain.ToArray());
            }

            if (data.Length > 4 && data[0] == (byte)'P' && data[1] == (byte)'K' && data[2] == 3)
            {
                using ZipArchive zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    using Stream packed = entry.Open();
                    using MemoryStream plain = new MemoryStream();
                    packed.CopyTo(plain);
                    Bytes(place, what + "/" + entry.FullName, plain.ToArray());
                }
            }

            if (data.Length > 100 && Encoding.ASCII.GetString(data, 0, 15) == "SQLite format 3")
            {
                string copy = Path.Combine(TestTemp.NewDirectory("canary-db"), "copy.db");
                File.WriteAllBytes(copy, data);
                Rows(place, what, copy);
            }
        }

        /// <summary>
        /// Search every file below a folder.
        /// </summary>
        /// <param name="place">The kind of place, which is counted.</param>
        /// <param name="folder">The folder.</param>
        public void Folder(string place, string folder)
        {
            TestTemp.RequireInside(folder);
            EnumerationOptions below = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };
            foreach (string file in Directory.EnumerateFiles(folder, "*", below))
            {
                byte[] data;
                try
                {
                    using FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    using MemoryStream copy = new MemoryStream();
                    stream.CopyTo(copy);
                    data = copy.ToArray();
                }
                catch (IOException ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
                {
                    // It was deleted since the folder was listed.
                    continue;
                }

                Bytes(place, Path.GetRelativePath(folder, file), data);
            }
        }

        /// <summary>
        /// Search every column of every row of a SQLite database, its write-ahead log included.
        /// </summary>
        /// <param name="place">The kind of place. Its rows are counted.</param>
        /// <param name="what">Which database.</param>
        /// <param name="path">The file.</param>
        public void Rows(string place, string what, string path)
        {
            TestTemp.RequireInside(path);
            using SqliteConnection connection = new SqliteConnection("Data Source=" + path + ";Pooling=False");
            connection.Open();
            List<string> tables = new List<string>();
            using (SqliteCommand list = connection.CreateCommand())
            {
                list.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";
                using SqliteDataReader names = list.ExecuteReader();
                while (names.Read()) tables.Add(names.GetString(0));
            }

            foreach (string table in tables)
            {
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM \"" + table + "\"";
                using SqliteDataReader row = command.ExecuteReader();
                while (row.Read())
                {
                    Searched.AddOrUpdate(place + ": rows", 1, (key, count) => count + 1);
                    for (int i = 0; i < row.FieldCount; i++)
                    {
                        object cell = row.GetValue(i);
                        string column = what + " " + table + "." + row.GetName(i);
                        if (cell is string text) Look(place, column, text);
                        if (cell is byte[] blob) Bytes(place, column, blob);
                    }
                }
            }
        }

        /// <summary>
        /// What was searched and found, for the report.
        /// </summary>
        /// <returns>The text.</returns>
        public string Report()
        {
            return String.Join("\n", Searched.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => "  " + p.Key + ": " + p.Value)) + "\n  forms looked for: " + Forms + "\n  found: " + Found.Distinct().Count() + String.Concat(Found.Distinct().Select(f => "\n    " + f));
        }

        private void Add(string name, string form)
        {
            _Forms.TryAdd(form, name);
        }

        private void Look(string place, string what, string text)
        {
            foreach (KeyValuePair<string, string> form in _Forms)
                if (text.Contains(form.Key, StringComparison.Ordinal)) Found.Enqueue(place + ": " + what + " holds " + form.Value);
        }
    }
}
