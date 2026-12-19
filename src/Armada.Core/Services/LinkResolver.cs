namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using VoltaicPolicy = Voltaic.Core.OutboundAddressPolicy;

    /// <summary>
    /// Asks whether links answer, for the LinksResolve output check (AG-6.13). The Admiral runs it through its outbound address
    /// policy; on a hosted Admiral the tenant's Harbor runs it, under the same refusal of internal addresses (AG-6.17).
    /// </summary>
    public static class LinkResolver
    {
        /// <summary>
        /// Most links asked at once.
        /// </summary>
        public const int MaxLinks = 50;

        private const int _MaxRedirects = 5;

        /// <summary>
        /// Ask every link, each within <see cref="StageOutputCheckRunner.LinkTimeout"/>.
        /// </summary>
        /// <param name="links">Links.</param>
        /// <param name="ask">Sends one request and returns the status the link answered with.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What is wrong with each link that did not answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<List<string>> CheckAsync(IReadOnlyCollection<string> links, Func<HttpMethod, string, CancellationToken, Task<int>> ask, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(links);
            ArgumentNullException.ThrowIfNull(ask);
            string?[] answers = await Task.WhenAll(links.Take(MaxLinks).Select(link => ResolveAsync(link, ask, token))).ConfigureAwait(false);
            return answers.Where(a => a != null).Select(a => a!).ToList();
        }

        /// <summary>
        /// Ask every link from this host, through a policy that refuses internal addresses on every connection, redirects included.
        /// </summary>
        /// <param name="links">Links.</param>
        /// <param name="policy">Address policy.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What is wrong with each link that did not answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<List<string>> CheckFromHereAsync(IReadOnlyCollection<string> links, VoltaicPolicy policy, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(policy);
            using (HttpMessageHandler handler = policy.CreateHandler())
            using (HttpClient client = new HttpClient(handler, false))
            {
                return await CheckAsync(links, (method, link, ct) => AskAsync(client, method, link, ct), token).ConfigureAwait(false);
            }
        }

        private static async Task<int> AskAsync(HttpClient client, HttpMethod method, string link, CancellationToken token)
        {
            Uri current = new Uri(link);
            for (int hop = 0; ; hop++)
            {
                using (HttpRequestMessage request = new HttpRequestMessage(method, current))
                using (HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false))
                {
                    int status = (int)response.StatusCode;
                    if (status < 300 || status > 399 || response.Headers.Location == null) return status;
                    if (hop >= _MaxRedirects) throw new HttpRequestException("it redirects more than " + _MaxRedirects + " times");
                    current = response.Headers.Location.IsAbsoluteUri ? response.Headers.Location : new Uri(current, response.Headers.Location);
                    if (!StageSubmissionNoCodeChecks.IsLink(current.ToString())) throw new HttpRequestException("it redirects to something that is not an http or https link");
                }
            }
        }

        private static async Task<string?> ResolveAsync(string link, Func<HttpMethod, string, CancellationToken, Task<int>> ask, CancellationToken token)
        {
            if (!StageSubmissionNoCodeChecks.IsLink(link)) return "\"" + link + "\" is not an http or https link";
            try
            {
                using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    timeout.CancelAfter(StageOutputCheckRunner.LinkTimeout);
                    int status = await ask(HttpMethod.Head, link, timeout.Token).ConfigureAwait(false);
                    // Servers that do not answer HEAD are asked again with GET. A login wall says the page exists.
                    if (status == 405 || status == 501 || status == 404 || status == 403) status = await ask(HttpMethod.Get, link, timeout.Token).ConfigureAwait(false);
                    return status < 400 || status == 401 || status == 403 || status == 429 ? null : "the link " + link + " answered " + status;
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return "the link " + link + " did not answer within " + (int)StageOutputCheckRunner.LinkTimeout.TotalSeconds + " seconds";
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is OutboundUrlRefusedException || ex is InvalidOperationException || ex is ArgumentException || ex is System.IO.IOException)
            {
                return "the link " + link + " did not answer: " + ex.Message;
            }
        }
    }
}
