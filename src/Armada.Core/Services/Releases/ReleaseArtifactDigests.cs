namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Formats.Tar;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Digests of built files in the form their registry reports, so what was built can be compared with what is served (AG-8.13).
    /// </summary>
    public static class ReleaseArtifactDigests
    {
        /// <summary>
        /// Most bytes of one file that is read for its digest.
        /// </summary>
        public const long MaxBytes = 2L * 1024 * 1024 * 1024 - 1;

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// The digest of a built file.
        /// </summary>
        /// <param name="kind">Kind of the registry.</param>
        /// <param name="data">The file.</param>
        /// <returns>The digest.</returns>
        /// <exception cref="InvalidDataException">Thrown when the file is not of the kind.</exception>
        public static string Of(RegistryKindEnum kind, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);
            switch (kind)
            {
                case RegistryKindEnum.NuGet: return OfNuGet(data);
                case RegistryKindEnum.Npm: return "sha512-" + Convert.ToBase64String(SHA512.HashData(data));
                case RegistryKindEnum.Oci: return ReadLayout(data).RootDigest;
                default: return "sha256:" + Sha256(data);
            }
        }

        /// <summary>
        /// SHA-256 of bytes, in lower case hexadecimal.
        /// </summary>
        /// <param name="data">Bytes.</param>
        /// <returns>The hash.</returns>
        public static string Sha256(byte[] data)
        {
            return Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        }

        /// <summary>
        /// Digest of the content of a NuGet package without its signature file. nuget.org signs every package it accepts, so the
        /// bytes it serves are never the bytes that were pushed, and everything else in the package is.
        /// </summary>
        /// <param name="data">The package.</param>
        /// <returns>The digest.</returns>
        /// <exception cref="InvalidDataException">Thrown when it is not a package.</exception>
        public static string OfNuGet(byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);
            StringBuilder list = new StringBuilder();
            using (MemoryStream stream = new MemoryStream(data, false))
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries.Where(e => e.FullName != ".signature.p7s").OrderBy(e => e.FullName, StringComparer.Ordinal))
                {
                    using Stream content = entry.Open();
                    list.Append(entry.FullName).Append('\0').Append(Convert.ToHexString(SHA256.HashData(content))).Append('\n');
                }
            }

            return "nupkg-sha256:" + Sha256(Encoding.UTF8.GetBytes(list.ToString()));
        }

        /// <summary>
        /// Read a container image that was saved as an OCI image layout in a tar file, with every digest checked.
        /// </summary>
        /// <param name="data">The tar file.</param>
        /// <returns>The image.</returns>
        /// <exception cref="InvalidDataException">Thrown when it is not an OCI image layout, or a blob does not have the digest it is named by.</exception>
        public static OciLayout ReadLayout(byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);
            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            using (MemoryStream raw = new MemoryStream(data, false))
            using (Stream stream = data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b ? new GZipStream(raw, CompressionMode.Decompress) : raw)
            using (TarReader reader = new TarReader(stream))
            {
                long total = 0;
                TarEntry? entry;
                while ((entry = reader.GetNextEntry()) != null)
                {
                    if (entry.DataStream == null || entry.EntryType != TarEntryType.RegularFile && entry.EntryType != TarEntryType.V7RegularFile) continue;
                    total += entry.Length;
                    if (total > MaxBytes) throw new InvalidDataException("The image is larger than " + MaxBytes + " bytes.");
                    using MemoryStream buffer = new MemoryStream();
                    entry.DataStream.CopyTo(buffer);
                    files[entry.Name.StartsWith("./", StringComparison.Ordinal) ? entry.Name.Substring(2) : entry.Name] = buffer.ToArray();
                }
            }

            if (!files.TryGetValue("index.json", out byte[]? indexBytes)) throw new InvalidDataException("The file is not an OCI image layout: it has no index.json. Build the image with the output type oci.");
            OciManifest index = Parse(indexBytes);
            if (index.Manifests == null || index.Manifests.Count != 1) throw new InvalidDataException("The image layout must name exactly one image or one index of platforms; it names " + (index.Manifests?.Count ?? 0) + ".");
            OciLayout layout = new OciLayout { RootDigest = index.Manifests[0].Digest, RootMediaType = index.Manifests[0].MediaType };
            foreach (KeyValuePair<string, byte[]> file in files.Where(f => f.Key.StartsWith("blobs/sha256/", StringComparison.Ordinal)))
            {
                string digest = "sha256:" + file.Key.Substring("blobs/sha256/".Length);
                if (digest != "sha256:" + Sha256(file.Value)) throw new InvalidDataException("The blob " + digest + " of the image does not have that digest.");
                layout.Blobs[digest] = file.Value;
            }

            OciManifest root = Parse(layout.Blob(layout.RootDigest));
            if (root.Manifests != null && root.Manifests.Count > 0) layout.Platforms.AddRange(root.Manifests);
            return layout;
        }

        /// <summary>
        /// Read an OCI manifest or index.
        /// </summary>
        /// <param name="data">JSON.</param>
        /// <returns>The manifest.</returns>
        /// <exception cref="InvalidDataException">Thrown when it is not one.</exception>
        public static OciManifest Parse(byte[] data)
        {
            try
            {
                return JsonSerializer.Deserialize<OciManifest>(data, _Json) ?? throw new InvalidDataException("The manifest is empty.");
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("The manifest could not be read: " + ex.Message, ex);
            }
        }
    }
}
