namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Runs the output checks an employee declares (AG-6.13, docs/DUTIES.md) on a finished stage: the result schema, the
    /// artifacts it names, the links of its sources and its length. None of them needs a repository.
    /// </summary>
    public sealed class StageOutputCheckRunner
    {
        #region Public-Members

        /// <summary>
        /// Most links one result is checked for.
        /// </summary>
        public const int MaxLinks = LinkResolver.MaxLinks;

        /// <summary>
        /// How long one link may take to answer.
        /// </summary>
        public static readonly TimeSpan LinkTimeout = TimeSpan.FromSeconds(15);

        /// <summary>
        /// Asks the links on one of the tenant's Harbors and returns what is wrong, on a hosted Admiral, which follows no link
        /// of a tenant's work itself (AG-6.17). Null elsewhere.
        /// </summary>
        internal Func<string?, IReadOnlyCollection<string>, CancellationToken, Task<List<string>>>? HostedHarbors { get; init; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[StageOutputCheckRunner] ";
        private static readonly Regex _Link = new Regex("https?://[^\\s\"'<>()\\[\\]{}]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _Artifact = new Regex("\\batf_[A-Za-z0-9_]+", RegexOptions.Compiled);
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly IOutboundAddressPolicy? _Outbound;
        private readonly IStageArtifactLookup? _Artifacts;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="outbound">Outbound address policy for link checks, or null: LinksResolve is then left out.</param>
        /// <param name="artifacts">Artifact lookup, or null: ArtifactPresent is then left out.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public StageOutputCheckRunner(DatabaseDriver database, LoggingModule logging, IOutboundAddressPolicy? outbound, IStageArtifactLookup? artifacts)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Outbound = outbound;
            _Artifacts = artifacts;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run the checks of a mission's employee on its result.
        /// </summary>
        /// <param name="mission">Finished stage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What failed, empty when everything passed or the employee declares nothing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<List<string>> CheckAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            List<string> problems = new List<string>();
            if (String.IsNullOrEmpty(mission.EmployeeId)) return problems;
            Employee? employee = await _Database.Employees.ReadAsync(mission.EmployeeId, token).ConfigureAwait(false);
            List<StageOutputCheck> checks = EmployeeResultContract.ChecksOf(employee);
            if (checks.Count == 0) return problems;

            StageSubmission? submission = mission.StartedUtc.HasValue
                ? await _Database.StageSubmissions.ReadLatestForAttemptAsync(mission.Id, HandoffArtifact.AttemptIdFor(mission.Id, mission.StartedUtc), token).ConfigureAwait(false)
                : null;
            string? resultJson = submission == null ? null : StageSubmissionText.ArgumentsJson(submission.Submission);
            string output = StageSubmissionText.EffectiveOutput(mission) ?? String.Empty;
            foreach (StageOutputCheck check in checks)
            {
                switch (check.Kind)
                {
                    case StageOutputCheckKindEnum.SchemaValid:
                        CheckSchema(employee, submission, resultJson, problems);
                        break;
                    case StageOutputCheckKindEnum.ArtifactPresent:
                        await CheckArtifactsAsync(mission, (resultJson ?? String.Empty) + "\n" + output, problems, token).ConfigureAwait(false);
                        break;
                    case StageOutputCheckKindEnum.LinksResolve:
                        await CheckLinksAsync(mission, LinksOf(submission, output), problems, token).ConfigureAwait(false);
                        break;
                    case StageOutputCheckKindEnum.LengthWithin:
                        string measured = submission?.Submission.Report?.Body ?? output;
                        if (check.Limit.HasValue && measured.Length > check.Limit.Value)
                            problems.Add("the result is " + measured.Length + " characters long; at most " + check.Limit.Value + " are allowed");
                        break;
                }
            }

            return problems;
        }

        /// <summary>
        /// The links a result is checked for: its sources when it has a report, else every link in its text.
        /// </summary>
        /// <param name="submission">Submission, or null.</param>
        /// <param name="output">Output text.</param>
        /// <returns>Distinct links, at most <see cref="MaxLinks"/>.</returns>
        public static List<string> LinksOf(StageSubmission? submission, string? output)
        {
            IEnumerable<string> links = submission?.Submission.Report != null
                ? submission.Submission.Report.Sources.Select(s => s.Url.Trim())
                : _Link.Matches(output ?? String.Empty).Select(m => m.Value.TrimEnd('.', ',', ';', ':'));
            return links.Where(l => l.Length > 0).Distinct(StringComparer.Ordinal).Take(MaxLinks).ToList();
        }

        #endregion

        #region Private-Methods

        private static void CheckSchema(Employee? employee, StageSubmission? submission, string? resultJson, List<string> problems)
        {
            if (submission == null || resultJson == null)
            {
                problems.Add("no structured result was submitted, so it cannot match the employee's result schema; submit it through the submit tool");
                return;
            }

            List<string> errors = EmployeeResultContract.CheckResult(employee, resultJson);
            if (errors.Count > 0) problems.Add("the result does not match the employee's result schema: " + String.Join(" ", errors.Take(5)));
        }

        private async Task CheckArtifactsAsync(Mission mission, string text, List<string> problems, CancellationToken token)
        {
            if (_Artifacts == null)
            {
                _Logging.Debug(_Header + "mission " + mission.Id + ": ArtifactPresent is left out; this Admiral has no artifact lookup");
                return;
            }

            List<string> ids = _Artifact.Matches(text).Select(m => m.Value).Distinct(StringComparer.Ordinal).Take(MaxLinks).ToList();
            if (ids.Count == 0)
            {
                problems.Add("the result names no artifact (atf_)");
                return;
            }

            foreach (string id in ids)
            {
                if (!await _Artifacts.ExistsAsync(mission.TenantId, id, token).ConfigureAwait(false)) problems.Add("no artifact " + id + " exists");
            }
        }

        private async Task CheckLinksAsync(Mission mission, List<string> links, List<string> problems, CancellationToken token)
        {
            if (_Outbound == null && HostedHarbors == null)
            {
                _Logging.Debug(_Header + "mission " + mission.Id + ": LinksResolve is left out; this Admiral has no outbound policy");
                return;
            }

            if (links.Count == 0)
            {
                problems.Add("the result has no source link to check");
                return;
            }

            if (HostedHarbors != null)
            {
                problems.AddRange(await HostedHarbors(mission.TenantId, links, token).ConfigureAwait(false));
                return;
            }

            problems.AddRange(await LinkResolver.CheckAsync(links, (method, link, ct) => AskAsync(mission.TenantId, method, link, ct), token).ConfigureAwait(false));
        }

        private async Task<int> AskAsync(string? tenantId, HttpMethod method, string link, CancellationToken token)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(method, link))
            using (HttpResponseMessage response = await _Outbound!.SendAsync(tenantId, request, token).ConfigureAwait(false))
            {
                return (int)response.StatusCode;
            }
        }

        #endregion
    }
}
