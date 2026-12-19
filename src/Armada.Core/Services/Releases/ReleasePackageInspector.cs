namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Formats.Tar;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Xml.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// Looks inside a package before it is verified (AG-8.10): the name and version it carries itself, and anything secret that was
    /// packed by mistake. A published package cannot be taken back, so a secret in one is public for good.
    /// </summary>
    public sealed class ReleasePackageInspector
    {
        #region Public-Members

        /// <summary>
        /// Largest file inside a package that is read. A larger one is only judged by its name.
        /// </summary>
        public const int MaxFileBytes = 8 * 1024 * 1024;

        /// <summary>
        /// Most files inside one package that are looked at.
        /// </summary>
        public const int MaxFiles = 20000;

        #endregion

        #region Private-Members

        private static readonly string[] _SecretNames = { ".npmrc", ".pypirc", ".netrc", "id_rsa", "id_ed25519", "id_ecdsa", "credentials.json", "secrets.json", ".git-credentials" };
        private static readonly string[] _SecretExtensions = { ".pfx", ".p12", ".pem", ".key", ".jks", ".keystore", ".kdbx" };
        private readonly Func<string, string?> _FindSecret;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="findSecret">Names the redaction rule that finds a secret in a text, or null.</param>
        public ReleasePackageInspector(Func<string, string?> findSecret)
        {
            _FindSecret = findSecret ?? throw new ArgumentNullException(nameof(findSecret));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What is wrong with a package, or an empty list.
        /// </summary>
        /// <param name="kind">Kind of registry it goes to.</param>
        /// <param name="package">The package it should be.</param>
        /// <param name="version">The version it should be.</param>
        /// <param name="data">The file.</param>
        /// <returns>One sentence for each problem, at most 20. A secret is named by its place and rule, never by its value.</returns>
        public List<string> Problems(RegistryKindEnum kind, string package, string version, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);
            List<string> problems = new List<string>();
            string? carriedName = null;
            string? carriedVersion = null;
            int files = 0;
            foreach (KeyValuePair<string, byte[]?> file in Files(data))
            {
                if (++files > MaxFiles) { problems.Add("The package holds more than " + MaxFiles + " files, so it was not read to the end."); break; }
                string name = file.Key.Split('/').Last();
                if (IsSecretName(name)) problems.Add("The package holds " + file.Key + ", a file that usually holds a key.");
                if (file.Value == null) continue;
                if (kind == RegistryKindEnum.NuGet && name.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase) && !file.Key.Contains('/')) ReadNuspec(file.Value, ref carriedName, ref carriedVersion);
                if (kind == RegistryKindEnum.Npm && file.Key == "package/package.json") ReadPackageJson(file.Value, ref carriedName, ref carriedVersion);
                string? rule = Array.IndexOf(file.Value, (byte)0) >= 0 ? null : _FindSecret(Encoding.UTF8.GetString(file.Value));
                if (rule != null) problems.Add(file.Key + " holds what looks like a secret (" + rule + ").");
                if (problems.Count >= 20) break;
            }

            if (kind == RegistryKindEnum.NuGet || kind == RegistryKindEnum.Npm)
            {
                if (carriedName == null || carriedVersion == null) problems.Add("The file is not a " + RegistryKindRules.For(kind).Name + " package.");
                else
                {
                    if (RegistryKindRules.NormalizePackage(kind, carriedName) != RegistryKindRules.NormalizePackage(kind, package)) problems.Add("The package says it is " + carriedName + " and not " + package + ".");
                    if (RegistryKindRules.VersionKey(kind, carriedVersion) != RegistryKindRules.VersionKey(kind, version)) problems.Add("The package says it is version " + carriedVersion + " and not " + version + ".");
                }
            }

            return problems;
        }

        /// <summary>
        /// What a package holds, one line for each file with its size and SHA-256, so that whoever verifies can compare it with
        /// the commit without unpacking it. The SHA-256 of a file that was too large to read is left out.
        /// </summary>
        /// <param name="data">The file.</param>
        /// <param name="max">Most files to name, 1 or more.</param>
        /// <returns>The lines, and a last one that counts the rest. Empty when the file is no archive.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="max"/> is below 1.</exception>
        public static List<string> Contents(byte[] data, int max)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentOutOfRangeException.ThrowIfLessThan(max, 1);
            List<string> lines = new List<string>();
            int files = 0;
            foreach (KeyValuePair<string, byte[]?> file in Files(data))
            {
                if (++files > MaxFiles) break;
                if (files > max) continue;
                string name = new string(file.Key.Select(c => Char.IsControl(c) || c == '`' ? '?' : c).ToArray());
                lines.Add("`" + name + "`, " + (file.Value == null ? "too large to read" : file.Value.Length + " bytes, SHA-256 " + ReleaseArtifactDigests.Sha256(file.Value)));
            }

            if (files > max) lines.Add("and " + (files > MaxFiles ? "more than " + (MaxFiles - max) : (files - max).ToString(System.Globalization.CultureInfo.InvariantCulture)) + " more");
            return lines;
        }

        #endregion

        #region Private-Methods

        private static bool IsSecretName(string name)
        {
            string lower = name.ToLowerInvariant();
            return _SecretNames.Contains(lower) || _SecretExtensions.Any(e => lower.EndsWith(e, StringComparison.Ordinal)) || lower == ".env" || lower.StartsWith(".env.", StringComparison.Ordinal) && lower != ".env.example";
        }

        private static IEnumerable<KeyValuePair<string, byte[]?>> Files(byte[] data)
        {
            if (data.Length > 4 && data[0] == 'P' && data[1] == 'K')
            {
                using ZipArchive zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
                foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.Name.Length > 0))
                    yield return new KeyValuePair<string, byte[]?>(entry.FullName, entry.Length > MaxFileBytes ? null : ReadAll(entry.Open()));
                yield break;
            }

            bool gzip = data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b;
            if (!gzip && (data.Length < 262 || Encoding.ASCII.GetString(data, 257, 5) != "ustar")) yield break;
            using Stream source = gzip ? new GZipStream(new MemoryStream(data), CompressionMode.Decompress) : new MemoryStream(data);
            using TarReader tar = new TarReader(source);
            while (NextEntry(tar) is TarEntry entry)
            {
                if (entry.EntryType != TarEntryType.RegularFile && entry.EntryType != TarEntryType.V7RegularFile) continue;
                byte[]? content = entry.Length > MaxFileBytes ? null : entry.DataStream == null ? Array.Empty<byte>() : ReadAll(entry.DataStream);
                // A layer of an image is an archive of its own.
                bool archive = content != null && content.Length > 2 && content[0] == 0x1f && content[1] == 0x8b;
                if (!archive)
                {
                    yield return new KeyValuePair<string, byte[]?>(entry.Name, content);
                    continue;
                }

                foreach (KeyValuePair<string, byte[]?> inner in Files(content!)) yield return inner;
            }
        }

        private static TarEntry? NextEntry(TarReader tar)
        {
            try { return tar.GetNextEntry(); }
            catch (Exception ex) when (ex is InvalidDataException || ex is EndOfStreamException || ex is FormatException) { return null; }
        }

        private static byte[] ReadAll(Stream stream)
        {
            using Stream source = stream;
            using MemoryStream memory = new MemoryStream();
            byte[] buffer = new byte[81920];
            int read;
            while (memory.Length <= MaxFileBytes && (read = source.Read(buffer, 0, buffer.Length)) > 0) memory.Write(buffer, 0, read);
            return memory.ToArray();
        }

        private static void ReadNuspec(byte[] data, ref string? name, ref string? version)
        {
            try
            {
                XElement? metadata = XDocument.Load(new MemoryStream(data)).Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata");
                name = metadata?.Elements().FirstOrDefault(e => e.Name.LocalName == "id")?.Value.Trim();
                version = metadata?.Elements().FirstOrDefault(e => e.Name.LocalName == "version")?.Value.Trim();
            }
            catch (System.Xml.XmlException)
            {
                name = null;
            }
        }

        private static void ReadPackageJson(byte[] data, ref string? name, ref string? version)
        {
            try
            {
                NpmPackageFile? file = JsonSerializer.Deserialize<NpmPackageFile>(data);
                name = file?.Name;
                version = file?.Version;
            }
            catch (JsonException)
            {
                name = null;
            }
        }

        #endregion
    }
}
