namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Sends the HTTP requests that tell whether a deployed environment works, records each as a check run, and keeps the
    /// bounded list of check runs a deployment links.
    /// </summary>
    internal sealed class DeploymentProbeRunner
    {
        /// <summary>
        /// The outbound URL guard, or null.
        /// </summary>
        internal OutboundUrlGuard? OutboundGuard { get; set; } = null;

        private readonly CheckRunService _CheckRuns;

        internal DeploymentProbeRunner(CheckRunService checkRuns)
        {
            _CheckRuns = checkRuns ?? throw new ArgumentNullException(nameof(checkRuns));
        }

        internal async Task<CheckRun> CheckHealthAsync(Deployment deployment, string baseUrl, string healthEndpoint, CancellationToken token)
        {
            string url = BuildAbsoluteUrl(baseUrl, healthEndpoint);
            CheckRun run = Begin(deployment, "Health " + deployment.EnvironmentName, CheckRunTypeEnum.HealthCheck, "GET " + url);
            try
            {
                using HttpClient client = OutboundGuard != null ? OutboundGuard.CreateHttpClient() : new HttpClient();
                if (OutboundGuard != null) await OutboundGuard.EnsureAllowedAsync(url, "healthEndpoint", token).ConfigureAwait(false);
                using HttpResponseMessage response = await client.GetAsync(url, token).ConfigureAwait(false);
                string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                string status = StatusOf(response);
                run.Output = "GET " + url + Environment.NewLine + Environment.NewLine + "HTTP " + status + Environment.NewLine + body;
                return await EndAsync(run, response.IsSuccessStatusCode ? 0 : 1, "Health probe returned HTTP " + status + ".", token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                run.Output = ex.ToString();
                return await EndAsync(run, -1, "Health probe failed: " + ex.Message, token).ConfigureAwait(false);
            }
        }

        // Runs every definition in order and links its check run.
        internal async Task<List<CheckRun>> VerifyAsync(
            Deployment deployment,
            DeploymentEnvironment environment,
            List<DeploymentVerificationDefinition> definitions,
            string labelPrefix,
            CancellationToken token)
        {
            // Refuse before running anything when the runs could not all be linked.
            RequireCapacity(deployment, definitions.Count);
            List<CheckRun> runs = new List<CheckRun>();
            foreach (DeploymentVerificationDefinition definition in definitions)
            {
                CheckRun run = await VerifyOneAsync(deployment, environment, definition, labelPrefix, token).ConfigureAwait(false);
                runs.Add(run);
                Link(deployment, run.Id);
            }

            return runs;
        }

        internal static void Link(Deployment deployment, string? checkRunId)
        {
            if (String.IsNullOrWhiteSpace(checkRunId)) return;
            if (deployment.CheckRunIds.Contains(checkRunId, StringComparer.OrdinalIgnoreCase)) return;

            // The link list is bounded (docs/ENUMERATION.md): a link past the limit is rejected, never dropped. Every
            // check run also carries its DeploymentId, so the full set stays readable through the check-run enumeration.
            RequireCapacity(deployment, 1);
            deployment.CheckRunIds.Add(checkRunId);
        }

        private static void RequireCapacity(Deployment deployment, int additional)
        {
            long wanted = (long)deployment.CheckRunIds.Count + additional;
            if (wanted > CollectionLimits.MaxLinkedIds)
                throw new CollectionLimitExceededException("CheckRunIds", CollectionLimits.MaxLinkedIds, wanted,
                    "Deployment " + deployment.Id + " already links " + deployment.CheckRunIds.Count + " check runs; linking "
                    + additional + " more would exceed the limit of " + CollectionLimits.MaxLinkedIds
                    + ". Read its check runs with the check-run enumeration (deploymentId filter) and start a new deployment.");
        }

        private async Task<CheckRun> VerifyOneAsync(
            Deployment deployment,
            DeploymentEnvironment environment,
            DeploymentVerificationDefinition definition,
            string labelPrefix,
            CancellationToken token)
        {
            string method = String.IsNullOrWhiteSpace(definition.Method) ? "GET" : definition.Method.Trim().ToUpperInvariant();
            CheckRun run = Begin(deployment, labelPrefix + definition.Name, CheckRunTypeEnum.DeploymentVerification, method + " " + definition.Path);

            string url;
            if (TryParseHttpUrl(definition.Path, out Uri? absolute))
            {
                url = absolute!.ToString();
            }
            else if (!String.IsNullOrWhiteSpace(environment.BaseUrl))
            {
                url = BuildAbsoluteUrl(environment.BaseUrl.Trim(), definition.Path);
            }
            else
            {
                run.Output = "Verification definition uses a relative path but the environment base URL is empty.";
                return await EndAsync(run, -1, definition.Name + " could not be executed because the environment base URL is not configured.", token).ConfigureAwait(false);
            }

            run.Command = method + " " + url;
            Dictionary<string, string> headers = definition.Headers ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(method), url);
            foreach (KeyValuePair<string, string> header in headers)
            {
                if (request.Headers.TryAddWithoutValidation(header.Key, header.Value)) continue;
                request.Content ??= new StringContent(String.Empty, Encoding.UTF8, "application/json");
                request.Content.Headers.Remove(header.Key);
                request.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            if (!String.IsNullOrWhiteSpace(definition.RequestBody))
            {
                string contentType = headers.TryGetValue("Content-Type", out string? value) && !String.IsNullOrWhiteSpace(value) ? value : "application/json";
                request.Content = new StringContent(definition.RequestBody, Encoding.UTF8, contentType);
            }

            try
            {
                using HttpClient client = OutboundGuard != null ? OutboundGuard.CreateHttpClient() : new HttpClient();
                if (OutboundGuard != null) await OutboundGuard.EnsureAllowedAsync(url, "path", token).ConfigureAwait(false);
                using HttpResponseMessage response = await client.SendAsync(request, token).ConfigureAwait(false);
                string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                string status = StatusOf(response);
                bool statusMatched = !definition.ExpectedStatusCode.HasValue || (int)response.StatusCode == definition.ExpectedStatusCode.Value;
                bool bodyMatched = String.IsNullOrWhiteSpace(definition.MustContainText) || body.Contains(definition.MustContainText, StringComparison.OrdinalIgnoreCase);

                run.Output = Describe(run.Command, headers, definition.RequestBody, status, response, body);
                string summary = definition.Name + " returned HTTP " + status + ".";
                if (!statusMatched) summary = definition.Name + " expected HTTP " + definition.ExpectedStatusCode + " but received HTTP " + status + ".";
                else if (!bodyMatched) summary = definition.Name + " response did not contain required text.";
                return await EndAsync(run, statusMatched && bodyMatched ? 0 : 1, summary, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                run.Output = ex.ToString();
                return await EndAsync(run, -1, definition.Name + " failed: " + ex.Message, token).ConfigureAwait(false);
            }
        }

        private static string Describe(string? command, Dictionary<string, string> headers, string? requestBody, string status, HttpResponseMessage response, string body)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(command);
            foreach (KeyValuePair<string, string> header in headers) text.AppendLine(header.Key + ": " + header.Value);
            if (!String.IsNullOrWhiteSpace(requestBody))
            {
                text.AppendLine();
                text.AppendLine(requestBody);
            }

            text.AppendLine();
            text.AppendLine("HTTP " + status);
            foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers.Concat(response.Content.Headers))
                text.AppendLine(header.Key + ": " + String.Join(", ", header.Value));
            text.AppendLine();
            text.Append(body);
            return text.ToString();
        }

        private static CheckRun Begin(Deployment deployment, string label, CheckRunTypeEnum type, string command)
        {
            DateTime now = DateTime.UtcNow;
            return new CheckRun
            {
                TenantId = deployment.TenantId,
                UserId = deployment.UserId,
                WorkflowProfileId = deployment.WorkflowProfileId,
                VesselId = deployment.VesselId,
                MissionId = deployment.MissionId,
                VoyageId = deployment.VoyageId,
                DeploymentId = deployment.Id,
                Label = label,
                Type = type,
                Source = CheckRunSourceEnum.Armada,
                EnvironmentName = deployment.EnvironmentName,
                Command = command,
                StartedUtc = now,
                CreatedUtc = now
            };
        }

        private async Task<CheckRun> EndAsync(CheckRun run, int exitCode, string summary, CancellationToken token)
        {
            DateTime now = DateTime.UtcNow;
            run.Status = exitCode == 0 ? CheckRunStatusEnum.Passed : CheckRunStatusEnum.Failed;
            run.ExitCode = exitCode;
            run.Summary = summary;
            run.CompletedUtc = now;
            run.LastUpdateUtc = now;
            run.DurationMs = (long)Math.Round((now - run.CreatedUtc).TotalMilliseconds);
            return await _CheckRuns.RecordCompletedAsync(run, token).ConfigureAwait(false);
        }

        private static string StatusOf(HttpResponseMessage response)
        {
            return ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture);
        }

        private static string BuildAbsoluteUrl(string baseUrl, string path)
        {
            if (TryParseHttpUrl(path, out Uri? absolute)) return absolute!.ToString();
            if (!baseUrl.EndsWith('/')) baseUrl += "/";
            return new Uri(new Uri(baseUrl), path.TrimStart('/')).ToString();
        }

        // A rooted path such as /api/health is not absolute: on Linux and macOS Uri.TryCreate accepts it as a file:///
        // URI, which would bypass the environment's base URL.
        private static bool TryParseHttpUrl(string? value, out Uri? uri)
        {
            uri = null;
            if (String.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value, UriKind.Absolute, out Uri? parsed)) return false;
            if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps) return false;
            uri = parsed;
            return true;
        }
    }
}
