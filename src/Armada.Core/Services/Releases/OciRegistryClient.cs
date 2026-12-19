namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The part of the OCI distribution protocol Armada speaks (AG-8.9, AG-8.13): read a manifest, push an image of several
    /// platforms with its index last, and delete a tag.
    /// </summary>
    public sealed class OciRegistryClient
    {
        #region Public-Members

        /// <summary>
        /// The manifests Armada reads.
        /// </summary>
        public const string ManifestTypes = "application/vnd.oci.image.index.v1+json, application/vnd.docker.distribution.manifest.list.v2+json, application/vnd.oci.image.manifest.v1+json, application/vnd.docker.distribution.manifest.v2+json";

        #endregion

        #region Private-Members

        private readonly RegistryHttp _Http;
        private readonly string _Base;
        private readonly string? _Key;
        private string? _Authorization;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="http">Connection.</param>
        /// <param name="registry">Registry.</param>
        /// <param name="package">Repository name.</param>
        /// <param name="key">Key as <c>user:token</c>, or null.</param>
        public OciRegistryClient(RegistryHttp http, PackageRegistry registry, string package, string? key)
        {
            _Http = http ?? throw new ArgumentNullException(nameof(http));
            ArgumentNullException.ThrowIfNull(registry);
            if (String.IsNullOrWhiteSpace(package)) throw new ArgumentNullException(nameof(package));
            Uri url = new Uri(registry.Url);
            bool dockerHub = url.Host == "docker.io" || url.Host == "hub.docker.com" || url.Host == "index.docker.io" || url.Host == "registry-1.docker.io";
            string name = dockerHub && !package.Contains('/', StringComparison.Ordinal) ? "library/" + package : package;
            string path = url.AbsolutePath.Trim('/');
            _Base = (dockerHub ? "https://registry-1.docker.io" : url.GetLeftPart(UriPartial.Authority)) + "/v2/" + (path.Length > 0 ? path + "/" : "") + name.ToLowerInvariant();
            _Key = key;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a manifest by tag or digest.
        /// </summary>
        /// <param name="reference">Tag or digest.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        public Task<RegistryResponse> ReadManifestAsync(string reference, CancellationToken token = default)
        {
            return SendAsync(HttpMethod.Get, _Base + "/manifests/" + reference, ManifestTypes, null, null, "pull", token);
        }

        /// <summary>
        /// The tags of the repository.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        public Task<RegistryResponse> ReadTagsAsync(CancellationToken token = default)
        {
            return SendAsync(HttpMethod.Get, _Base + "/tags/list", "application/json", null, null, "pull", token);
        }

        /// <summary>
        /// Push an image: the blobs, then the image of each platform by its digest, and the tag last, so nobody can pull a version
        /// that is not complete.
        /// </summary>
        /// <param name="layout">Image.</param>
        /// <param name="tag">Tag.</param>
        /// <param name="pushed">Called after each platform.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="HttpRequestException">Thrown when the registry refuses a part.</exception>
        public async Task PushAsync(OciLayout layout, string tag, Func<OciDescriptor, Task>? pushed = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(layout);
            foreach (OciDescriptor platform in layout.Platforms)
            {
                await PushImageAsync(layout, platform.Digest, platform.MediaType, platform.Digest, token).ConfigureAwait(false);
                if (pushed != null) await pushed(platform).ConfigureAwait(false);
            }

            if (layout.Platforms.Count == 0) await PushImageAsync(layout, layout.RootDigest, layout.RootMediaType, tag, token).ConfigureAwait(false);
            else await PutManifestAsync(layout.Blob(layout.RootDigest), layout.RootMediaType, tag, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete a tag.
        /// </summary>
        /// <param name="tag">Tag.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        public Task<RegistryResponse> DeleteTagAsync(string tag, CancellationToken token = default)
        {
            return SendAsync(HttpMethod.Delete, _Base + "/manifests/" + tag, null, null, null, "pull,push,delete", token);
        }

        #endregion

        #region Private-Methods

        private async Task PushImageAsync(OciLayout layout, string digest, string mediaType, string reference, CancellationToken token)
        {
            byte[] manifest = layout.Blob(digest);
            OciManifest image = ReleaseArtifactDigests.Parse(manifest);
            List<OciDescriptor> blobs = new List<OciDescriptor>(image.Layers ?? new List<OciDescriptor>());
            if (image.Config != null) blobs.Add(image.Config);
            foreach (string blob in blobs.Select(b => b.Digest).Distinct(StringComparer.Ordinal)) await PushBlobAsync(blob, layout.Blob(blob), token).ConfigureAwait(false);
            await PutManifestAsync(manifest, mediaType, reference, token).ConfigureAwait(false);
        }

        private async Task PushBlobAsync(string digest, byte[] data, CancellationToken token)
        {
            RegistryResponse there = await SendAsync(HttpMethod.Head, _Base + "/blobs/" + digest, null, null, null, "pull,push", token).ConfigureAwait(false);
            if (there.Success) return;
            RegistryResponse start = await SendAsync(HttpMethod.Post, _Base + "/blobs/uploads/", null, Array.Empty<byte>(), null, "pull,push", token).ConfigureAwait(false);
            if (start.Status != 202 || start.Location == null) throw Refusal("An upload could not be started", start);
            string put = start.Location + (start.Location.Query.Length > 0 ? "&" : "?") + "digest=" + Uri.EscapeDataString(digest);
            RegistryResponse done = await SendAsync(HttpMethod.Put, put, null, data, "application/octet-stream", "pull,push", token).ConfigureAwait(false);
            if (!done.Success) throw Refusal("The blob " + digest + " was not taken", done);
        }

        private async Task PutManifestAsync(byte[] manifest, string mediaType, string reference, CancellationToken token)
        {
            RegistryResponse done = await SendAsync(HttpMethod.Put, _Base + "/manifests/" + reference, null, manifest, mediaType, "pull,push", token).ConfigureAwait(false);
            if (!done.Success) throw Refusal("The manifest " + reference + " was not taken", done);
        }

        private static HttpRequestException Refusal(string what, RegistryResponse response)
        {
            return new HttpRequestException(what + ": the registry answered " + response.Status + ".", null, (System.Net.HttpStatusCode)response.Status);
        }

        private async Task<RegistryResponse> SendAsync(HttpMethod method, string url, string? accept, byte[]? body, string? contentType, string actions, CancellationToken token)
        {
            RegistryResponse response = await _Http.SendAsync(method, url, _Authorization, accept, body, contentType, token).ConfigureAwait(false);
            if (response.Status != 401) return response;
            string? authorization = response.BearerChallenge != null ? await TokenAsync(response.BearerChallenge, actions, token).ConfigureAwait(false) : RegistryHttp.AuthorizationOf(_Key);
            if (authorization == null || authorization == _Authorization) return response;
            _Authorization = authorization;
            return await _Http.SendAsync(method, url, _Authorization, accept, body, contentType, token).ConfigureAwait(false);
        }

        // The registry names where its tokens come from. The key goes there only over https, or to this computer.
        private async Task<string?> TokenAsync(string challenge, string actions, CancellationToken token)
        {
            string? realm = Part(challenge, "realm");
            if (realm == null || !Uri.TryCreate(realm, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback) return null;
            string repository = new Uri(_Base).AbsolutePath.Substring("/v2/".Length);
            string query = "?service=" + Uri.EscapeDataString(Part(challenge, "service") ?? "") + "&scope=" + Uri.EscapeDataString(Part(challenge, "scope") ?? "repository:" + repository + ":" + actions);
            RegistryResponse answer = await _Http.SendAsync(HttpMethod.Get, realm + query, RegistryHttp.AuthorizationOf(_Key), "application/json", null, null, token).ConfigureAwait(false);
            if (!answer.Success) return null;
            OciToken issued = answer.Read<OciToken>();
            string? value = issued.Token ?? issued.AccessToken;
            return value == null ? null : "Bearer " + value;
        }

        private static string? Part(string challenge, string name)
        {
            Match match = Regex.Match(challenge, "(?:^|[, ])" + name + "=\"([^\"]*)\"", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : null;
        }

        #endregion
    }
}
