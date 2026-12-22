namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;

    /// <summary>
    /// An npm registry, a Python index and a container registry on one loopback port. It counts what it takes, follows
    /// each registry's rule about a second push, and can refuse, break off or answer late. Nothing leaves the computer.
    /// </summary>
    public sealed class LocalRegistryHost : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Address of the npm registry.
        /// </summary>
        public string NpmUrl => _Base + "/npm/";

        /// <summary>
        /// Address of the Python index.
        /// </summary>
        public string PythonUrl => _Base + "/simple/";

        /// <summary>
        /// Address that takes Python files.
        /// </summary>
        public string PythonUploadUrl => _Base + "/upload";

        /// <summary>
        /// Address of the container registry.
        /// </summary>
        public string ImageUrl => _Base;

        /// <summary>
        /// The key every push needs, or null to take pushes from anyone.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// Whether it also wants the key from whoever reads.
        /// </summary>
        public bool Private { get; set; } = false;

        /// <summary>
        /// Whether a reader without the key is told that nothing is there (404), as a private package of a public registry is.
        /// </summary>
        public bool HiddenFromAnonymous { get; set; } = false;

        /// <summary>
        /// What a push may do: called with "npm name version", "pypi file", "blob name" or "manifest name reference"
        /// before it is stored.
        /// </summary>
        public Func<string, RegistryPushReactionEnum>? OnPush { get; set; } = null;

        /// <summary>
        /// Whether reads answer as if nothing had been pushed, as a slow index does.
        /// </summary>
        public bool Behind { get; set; } = false;

        /// <summary>
        /// Whether every read fails.
        /// </summary>
        public bool Down { get; set; } = false;

        /// <summary>
        /// What was taken, in order: "npm name version", "pypi file", "manifest name reference".
        /// </summary>
        public List<string> Taken
        {
            get { lock (_Lock) return new List<string>(_Taken); }
        }

        /// <summary>
        /// The pushes that were refused because the version was there.
        /// </summary>
        public List<string> Doubled
        {
            get { lock (_Lock) return new List<string>(_Doubled); }
        }

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly HttpListener _Listener;
        private readonly string _Base;
        private readonly List<string> _Taken = new List<string>();
        private readonly List<string> _Doubled = new List<string>();
        private readonly Dictionary<string, LocalNpmPackage> _Npm = new Dictionary<string, LocalNpmPackage>(StringComparer.Ordinal);
        private readonly Dictionary<string, byte[]> _Python = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, byte[]> _Blobs = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _Tags = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _MediaTypes = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Start on a free loopback port.
        /// </summary>
        public LocalRegistryHost()
        {
            _Listener = TestPorts.StartHttpListener(port => new[] { "http://127.0.0.1:" + port + "/" }, out int bound);
            _Base = "http://127.0.0.1:" + bound;
            _ = Task.Run(LoopAsync);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// How often a push was taken.
        /// </summary>
        /// <param name="what">Start of its name, such as "npm widgets 1.2.0".</param>
        /// <returns>The count.</returns>
        public int Count(string what)
        {
            return Taken.Count(t => t.StartsWith(what, StringComparison.Ordinal));
        }

        /// <summary>
        /// Delete a version of an npm package. The registry remembers that it existed.
        /// </summary>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        public void RemoveNpm(string package, string version)
        {
            lock (_Lock) _Npm[package].Versions.Remove(version);
        }

        /// <summary>
        /// Put an npm version there as somebody else would.
        /// </summary>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="tarball">Content.</param>
        public void SeedNpm(string package, string version, byte[] tarball)
        {
            lock (_Lock) StoreNpm(package, version, "{\"name\":\"" + package + "\",\"version\":\"" + version + "\"}", tarball);
        }

        /// <summary>
        /// Put a Python file there as somebody else would.
        /// </summary>
        /// <param name="file">File name.</param>
        /// <param name="data">Content.</param>
        public void SeedPython(string file, byte[] data)
        {
            lock (_Lock) _Python[file] = data;
        }

        /// <summary>
        /// Digest a container tag points at, or null.
        /// </summary>
        /// <param name="image">Image.</param>
        /// <param name="tag">Tag.</param>
        /// <returns>The digest.</returns>
        public string? TagOf(string image, string tag)
        {
            lock (_Lock) return _Tags.GetValueOrDefault(image + ":" + tag);
        }

        /// <summary>
        /// Stop.
        /// </summary>
        public void Dispose()
        {
            try { _Listener.Stop(); } catch (ObjectDisposedException) { }
            // After Stop, the managed listener's Close binds the port again to remove its prefix; when another process has
            // taken the port by then, it throws AddressAlreadyInUse (48) although nothing is left to release.
            try { _Listener.Close(); } catch (HttpListenerException) { } catch (ObjectDisposedException) { }
        }

        #endregion

        #region Private-Methods

        private async Task LoopAsync()
        {
            while (_Listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await _Listener.GetContextAsync().ConfigureAwait(false); }
                catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException || ex is InvalidOperationException) { return; }
                _ = Task.Run(() => AnswerAsync(context));
            }
        }

        private async Task AnswerAsync(HttpListenerContext context)
        {
            try
            {
                using MemoryStream buffer = new MemoryStream();
                await context.Request.InputStream.CopyToAsync(buffer).ConfigureAwait(false);
                byte[] body = buffer.ToArray();
                string path = Uri.UnescapeDataString(context.Request.Url!.AbsolutePath);
                string method = context.Request.HttpMethod;
                bool writes = method != "GET" && method != "HEAD";
                if (!writes && HiddenFromAnonymous && Key != null && !Holds(context.Request.Headers["Authorization"], Key)) { Send(context, 404, "{\"error\":\"Not found\"}"); return; }
                if ((writes || Private) && Key != null && !Holds(context.Request.Headers["Authorization"], Key)) { Send(context, 401, "{\"error\":\"unauthorized\"}"); return; }
                if (!writes && Down) { Send(context, 503, "down"); return; }
                if (path.StartsWith("/npm/", StringComparison.Ordinal)) Npm(context, method, path.Substring(5), body);
                else if (path.StartsWith("/simple/", StringComparison.Ordinal)) PythonIndex(context, path.Substring(8).Trim('/'));
                else if (path.StartsWith("/files/", StringComparison.Ordinal)) PythonFile(context, path.Substring(7));
                else if (path.StartsWith("/upload/", StringComparison.Ordinal)) PythonUpload(context, path.Substring(8), body);
                else if (path.StartsWith("/v2/", StringComparison.Ordinal)) Image(context, method, path.Substring(4), body);
                else Send(context, 404, "{}");
            }
            catch (Exception ex) when (ex is HttpListenerException || ex is IOException || ex is ObjectDisposedException)
            {
                // The caller hung up.
            }
            catch (Exception ex)
            {
                try { Send(context, 500, ex.ToString()); }
                catch (Exception sent) when (sent is InvalidOperationException || sent is HttpListenerException) { context.Response.Abort(); }
            }
        }

        private static bool Holds(string? header, string key)
        {
            if (header == null) return false;
            if (header.EndsWith(" " + key, StringComparison.Ordinal)) return true;
            if (!header.StartsWith("Basic ", StringComparison.Ordinal)) return false;
            string pair = Encoding.UTF8.GetString(Convert.FromBase64String(header.Substring(6)));
            return pair == key || pair.EndsWith(":" + key, StringComparison.Ordinal);
        }

        private void Push(HttpListenerContext context, string what, Func<bool> store)
        {
            RegistryPushReactionEnum reaction = OnPush?.Invoke(what) ?? RegistryPushReactionEnum.Take;
            if (reaction == RegistryPushReactionEnum.Refuse) { Send(context, 403, "{\"error\":\"forbidden\"}"); return; }
            if (reaction == RegistryPushReactionEnum.Fail) { Send(context, 503, "try later"); return; }
            bool taken;
            lock (_Lock)
            {
                taken = store();
                if (taken) _Taken.Add(what);
                else _Doubled.Add(what);
            }

            if (reaction == RegistryPushReactionEnum.TakeAndHangUp)
            {
                // A managed listener answers 200 when it is aborted, so the answer is broken off in its middle.
                context.Response.ContentLength64 = 1000;
                context.Response.OutputStream.Write(new byte[] { 1 }, 0, 1);
                context.Response.Abort();
                return;
            }

            if (taken) Send(context, 201, "{\"ok\":true}");
            else Send(context, 403, "{\"error\":\"You cannot publish over the previously published versions\"}");
        }

        private void Npm(HttpListenerContext context, string method, string path, byte[] body)
        {
            int tarball = path.IndexOf("/-/", StringComparison.Ordinal);
            if (tarball > 0)
            {
                byte[]? data;
                lock (_Lock) data = _Npm.GetValueOrDefault(path.Substring(0, tarball))?.Versions.Values.FirstOrDefault(v => v.File == path.Substring(tarball + 3))?.Data;
                if (data == null) Send(context, 404, "{}");
                else Send(context, 200, data, "application/octet-stream");
                return;
            }

            if (method == "PUT")
            {
                JsonObject document = JsonNode.Parse(body)!.AsObject();
                JsonObject versions = document["versions"]!.AsObject();
                if (document["_attachments"] is not JsonObject attachments || attachments.Count == 0)
                {
                    // npm deprecate sends the packument back with a word on each version.
                    lock (_Lock)
                        foreach (KeyValuePair<string, JsonNode?> each in versions)
                            if (_Npm.TryGetValue(path, out LocalNpmPackage? known) && known.Versions.TryGetValue(each.Key, out LocalNpmVersion? there) && each.Value?["deprecated"] is JsonNode word) there.Deprecated = word.ToString();
                    Send(context, 200, "{\"ok\":true}");
                    return;
                }

                KeyValuePair<string, JsonNode?> version = versions.First();
                string manifest = version.Value!.ToJsonString();
                byte[] data = Convert.FromBase64String(attachments.First().Value!["data"]!.ToString());
                Push(context, "npm " + path + " " + version.Key, () => !(_Npm.TryGetValue(path, out LocalNpmPackage? known) && known.Times.Contains(version.Key)) && StoreNpm(path, version.Key, manifest, data));
                return;
            }

            string answer;
            lock (_Lock)
            {
                if (Behind || !_Npm.TryGetValue(path, out LocalNpmPackage? package)) { Send(context, 404, "{\"error\":\"Not found\"}"); return; }
                answer = "{\"_id\":\"" + path + "\",\"name\":\"" + path + "\",\"dist-tags\":{\"latest\":\"" + (package.Versions.Keys.LastOrDefault() ?? "0.0.0") + "\"},\"time\":{"
                    + String.Join(",", package.Times.Select(t => "\"" + t + "\":\"2026-01-01T00:00:00.000Z\"")) + "},\"versions\":{"
                    + String.Join(",", package.Versions.Select(v => "\"" + v.Key + "\":" + v.Value.Render(NpmUrl + path + "/-/" + v.Value.File))) + "}}";
            }

            Send(context, 200, answer);
        }

        private bool StoreNpm(string package, string version, string manifest, byte[] data)
        {
            if (!_Npm.TryGetValue(package, out LocalNpmPackage? known)) _Npm[package] = known = new LocalNpmPackage();
            known.Times.Add(version);
            known.Versions[version] = new LocalNpmVersion { Manifest = manifest, Data = data, File = package.Split('/').Last() + "-" + version + ".tgz" };
            return true;
        }

        private void PythonIndex(HttpListenerContext context, string project)
        {
            List<KeyValuePair<string, byte[]>> files;
            lock (_Lock) files = Behind ? new List<KeyValuePair<string, byte[]>>() : _Python.Where(f => f.Key.Split('-')[0].Replace('_', '-').Equals(project, StringComparison.OrdinalIgnoreCase)).ToList();
            if (files.Count == 0) { Send(context, 404, "none"); return; }
            string links = String.Join("\n", files.Select(f => "<a href=\"/files/" + f.Key + "#sha256=" + Hash(f.Value) + "\">" + f.Key + "</a>"));
            Send(context, 200, Encoding.UTF8.GetBytes("<!DOCTYPE html><html><body>\n" + links + "\n</body></html>"), "text/html");
        }

        private void PythonFile(HttpListenerContext context, string file)
        {
            byte[]? data;
            lock (_Lock) data = _Python.GetValueOrDefault(file);
            if (data == null) Send(context, 404, "none");
            else Send(context, 200, data, "application/octet-stream");
        }

        private void PythonUpload(HttpListenerContext context, string file, byte[] body)
        {
            Push(context, "pypi " + file, () => _Python.TryAdd(file, body));
        }

        private void Image(HttpListenerContext context, string method, string path, byte[] body)
        {
            int blobs = path.IndexOf("/blobs/", StringComparison.Ordinal);
            if (blobs > 0)
            {
                string name = path.Substring(0, blobs);
                string rest = path.Substring(blobs + 7);
                if (method == "POST") { context.Response.Headers["Location"] = "/v2/" + name + "/blobs/uploads/" + Guid.NewGuid().ToString("N"); Send(context, 202, ""); return; }
                if (method == "PUT")
                {
                    string digest = context.Request.QueryString["digest"] ?? "";
                    if (digest != "sha256:" + Hash(body)) { Send(context, 400, "digest"); return; }
                    Push(context, "blob " + name + " " + digest, () => { _Blobs[digest] = body; return true; });
                    return;
                }

                byte[]? blob;
                lock (_Lock) blob = _Blobs.GetValueOrDefault(rest);
                if (blob == null) Send(context, 404, "");
                else Send(context, 200, method == "HEAD" ? Array.Empty<byte>() : blob, "application/octet-stream");
                return;
            }

            int manifests = path.IndexOf("/manifests/", StringComparison.Ordinal);
            if (manifests > 0)
            {
                string name = path.Substring(0, manifests);
                string reference = path.Substring(manifests + 11);
                if (method == "PUT")
                {
                    string digest = "sha256:" + Hash(body);
                    string type = context.Request.ContentType ?? "application/vnd.oci.image.manifest.v1+json";
                    Push(context, "manifest " + name + " " + reference, () =>
                    {
                        _Blobs[digest] = body;
                        _MediaTypes[digest] = type;
                        _Tags[name + ":" + reference] = digest;
                        return true;
                    });
                    return;
                }

                if (method == "DELETE")
                {
                    bool was;
                    lock (_Lock) was = _Tags.Remove(name + ":" + reference);
                    Send(context, was ? 202 : 404, "");
                    return;
                }

                byte[]? manifest = null;
                string media = "";
                lock (_Lock)
                {
                    if (!Behind && _Tags.TryGetValue(name + ":" + reference, out string? at))
                    {
                        manifest = _Blobs[at];
                        media = _MediaTypes[at];
                    }
                }

                if (manifest == null) Send(context, 404, "{}");
                else Send(context, 200, manifest, media);
                return;
            }

            if (path.EndsWith("/tags/list", StringComparison.Ordinal))
            {
                string name = path.Substring(0, path.Length - 10);
                List<string> tags;
                lock (_Lock) tags = _Tags.Keys.Where(t => t.StartsWith(name + ":", StringComparison.Ordinal) && !t.Contains("sha256", StringComparison.Ordinal)).Select(t => t.Substring(name.Length + 1)).ToList();
                Send(context, tags.Count == 0 ? 404 : 200, "{\"name\":\"" + name + "\",\"tags\":[" + String.Join(",", tags.Select(t => "\"" + t + "\"")) + "]}");
                return;
            }

            Send(context, 200, "{}");
        }

        private static string Hash(byte[] data)
        {
            return Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        }

        private static void Send(HttpListenerContext context, int status, string text)
        {
            Send(context, status, Encoding.UTF8.GetBytes(text), "application/json");
        }

        private static void Send(HttpListenerContext context, int status, byte[] data, string type)
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = type;
            if (context.Request.HttpMethod != "HEAD")
            {
                context.Response.ContentLength64 = data.Length;
                context.Response.OutputStream.Write(data, 0, data.Length);
            }

            context.Response.Close();
        }

        #endregion
    }
}
