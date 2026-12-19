namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Formats.Tar;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// Small valid packages of each registry kind.
    /// </summary>
    public static class ReleaseFiles
    {
        /// <summary>
        /// An npm tarball.
        /// </summary>
        /// <param name="name">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="content">Text of its one source file.</param>
        /// <param name="extra">Another file of the package, as path and text.</param>
        /// <returns>The file.</returns>
        public static byte[] Npm(string name, string version, string content = "module.exports = 1;", params string[] extra)
        {
            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>
            {
                ["package/package.json"] = Text("{\"name\":\"" + name + "\",\"version\":\"" + version + "\",\"main\":\"index.js\"}"), ["package/index.js"] = Text(content)
            };
            for (int i = 0; i + 1 < extra.Length; i += 2) files["package/" + extra[i]] = Text(extra[i + 1]);
            return Gzip(Tar(files));
        }

        /// <summary>
        /// A NuGet package.
        /// </summary>
        /// <param name="name">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="content">Text of its readme.</param>
        /// <returns>The file.</returns>
        public static byte[] NuGet(string name, string version, string content = "hello")
        {
            return Zip(new Dictionary<string, byte[]>
            {
                [name + ".nuspec"] = Text("<?xml version=\"1.0\"?><package xmlns=\"http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd\"><metadata><id>" + name + "</id><version>" + version + "</version><authors>a</authors><description>d</description></metadata></package>"),
                ["[Content_Types].xml"] = Text("<?xml version=\"1.0\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"nuspec\" ContentType=\"application/octet\"/><Default Extension=\"txt\" ContentType=\"application/octet\"/></Types>"),
                ["readme.txt"] = Text(content)
            });
        }

        /// <summary>
        /// A container image as an OCI archive.
        /// </summary>
        /// <param name="content">Text of its one file.</param>
        /// <param name="platforms">Architectures. None makes an image without an index.</param>
        /// <returns>The file.</returns>
        public static byte[] Image(string content, params string[] platforms)
        {
            const string manifestType = "application/vnd.oci.image.manifest.v1+json";
            Dictionary<string, byte[]> files = new Dictionary<string, byte[]> { ["oci-layout"] = Text("{\"imageLayoutVersion\":\"1.0.0\"}") };
            List<string> entries = new List<string>();
            string root = "";
            foreach (string platform in platforms.Length == 0 ? new[] { "amd64" } : platforms)
            {
                string layer = Blob(files, Gzip(Tar(new Dictionary<string, byte[]> { ["hello.txt"] = Text(content + " " + platform) })), out int layerSize);
                string config = Blob(files, Text("{\"architecture\":\"" + platform + "\",\"os\":\"linux\"}"), out int configSize);
                root = Blob(files, Text("{\"schemaVersion\":2,\"mediaType\":\"" + manifestType + "\",\"config\":{\"mediaType\":\"application/vnd.oci.image.config.v1+json\",\"digest\":\"" + config + "\",\"size\":" + configSize
                    + "},\"layers\":[{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"" + layer + "\",\"size\":" + layerSize + "}]}"), out int size);
                entries.Add("{\"mediaType\":\"" + manifestType + "\",\"digest\":\"" + root + "\",\"size\":" + size + ",\"platform\":{\"architecture\":\"" + platform + "\",\"os\":\"linux\"}}");
            }

            string index = entries[0];
            if (platforms.Length > 0)
            {
                root = Blob(files, Text("{\"schemaVersion\":2,\"mediaType\":\"application/vnd.oci.image.index.v1+json\",\"manifests\":[" + String.Join(",", entries) + "]}"), out int size);
                index = "{\"mediaType\":\"application/vnd.oci.image.index.v1+json\",\"digest\":\"" + root + "\",\"size\":" + size + "}";
            }

            files["index.json"] = Text("{\"schemaVersion\":2,\"manifests\":[" + index + "]}");
            return Tar(files);
        }

        private static string Blob(Dictionary<string, byte[]> files, byte[] data, out int size)
        {
            string hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
            files["blobs/sha256/" + hash] = data;
            size = data.Length;
            return "sha256:" + hash;
        }

        private static byte[] Text(string text)
        {
            return Encoding.UTF8.GetBytes(text);
        }

        private static byte[] Tar(Dictionary<string, byte[]> files)
        {
            using MemoryStream stream = new MemoryStream();
            using (TarWriter writer = new TarWriter(stream, TarEntryFormat.Ustar, true))
                foreach (KeyValuePair<string, byte[]> file in files.OrderBy(f => f.Key, StringComparer.Ordinal))
                    writer.WriteEntry(new UstarTarEntry(TarEntryType.RegularFile, file.Key) { DataStream = new MemoryStream(file.Value), ModificationTime = DateTimeOffset.UnixEpoch });
            return stream.ToArray();
        }

        private static byte[] Gzip(byte[] data)
        {
            using MemoryStream stream = new MemoryStream();
            using (GZipStream gzip = new GZipStream(stream, CompressionLevel.Fastest, true)) gzip.Write(data, 0, data.Length);
            return stream.ToArray();
        }

        private static byte[] Zip(Dictionary<string, byte[]> files)
        {
            using MemoryStream stream = new MemoryStream();
            using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach (KeyValuePair<string, byte[]> file in files)
                {
                    ZipArchiveEntry entry = zip.CreateEntry(file.Key);
                    entry.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
                    using Stream target = entry.Open();
                    target.Write(file.Value, 0, file.Value.Length);
                }
            }

            return stream.ToArray();
        }
    }
}
