namespace Armada.Server
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Responses;

    /// <summary>
    /// The doctor's check of the address Agent Cards name: whether it is the one the tunnel gives this Admiral, and whether
    /// this Admiral answers there (AG-4.26).
    /// </summary>
    internal sealed class A2AAddressDoctor
    {
        private static readonly TimeSpan _Timeout = TimeSpan.FromSeconds(5);
        private readonly A2APublishedReader _Reader;

        internal A2AAddressDoctor(A2APublishedReader reader)
        {
            _Reader = reader ?? throw new ArgumentNullException(nameof(reader));
        }

        internal async Task<DoctorCheckResult> InspectAsync(CancellationToken token)
        {
            A2APublicAddress address = _Reader.ReadAddress();
            DoctorCheckResult row = new DoctorCheckResult { Name = DoctorCheckNames.A2AAddress, Status = address.Mismatch ? DoctorCheckStatusEnum.Warn : DoctorCheckStatusEnum.Pass, Message = address.Message };
            if (address.Configured == null) return row;
            string? silence = await AskAsync(address.Configured + "/a2a/" + Constants.DefaultTenantId + "/.well-known/jwks.json", token).ConfigureAwait(false);
            if (silence == null)
            {
                row.Message += " This Admiral answers there.";
                return row;
            }

            row.Status = DoctorCheckStatusEnum.Warn;
            row.Message += " This Admiral does not answer there (" + silence + "), so callers cannot read the cards. Check the proxy, the tunnel and a2a.publicBaseUrl.";
            return row;
        }

        // Null when the published key set is there.
        private static async Task<string?> AskAsync(string url, CancellationToken token)
        {
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(_Timeout);
            try
            {
                using HttpClient http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
                using HttpResponseMessage answer = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
                if (!answer.IsSuccessStatusCode) return "status " + (int)answer.StatusCode;
                return answer.Content.Headers.ContentType?.MediaType == "application/jwk-set+json" ? null : "something else answers";
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return "no answer in " + (int)_Timeout.TotalSeconds + " seconds";
            }
            catch (HttpRequestException ex)
            {
                return ex.Message;
            }
        }
    }
}
