namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Ranks pipelines for a piece of work by their track record on similar work (AG-6.6): each finished voyage of a pipeline
    /// in the last <see cref="WindowDays"/> days counts by how many words of its title and description it shares with the work
    /// (at least <see cref="MinimumWeight"/>), completed voyages as successes and failed or cancelled ones as failures. A run of an
    /// employee is offered only the pipelines its ChoosePipeline authority names.
    /// </summary>
    public sealed class PipelineSuggester
    {
        /// <summary>
        /// Days of finished voyages read.
        /// </summary>
        public const int WindowDays = 180;

        /// <summary>
        /// Weight of a voyage that shares no words with the work.
        /// </summary>
        public const double MinimumWeight = 0.1;

        /// <summary>
        /// Word overlap from which a voyage counts as similar work.
        /// </summary>
        public const double SimilarFrom = 0.2;

        private const int _PageSize = 500;
        private const int _MaxVoyages = 5000;
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public PipelineSuggester(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Rank the pipelines the caller may choose for a piece of work.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The work.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Pipelines, best first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the work has no title and no description, or MaxResults is out of range.</exception>
        public async Task<PipelineSuggestions> SuggestAsync(AuthContext caller, PipelineSuggestRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.Title) && String.IsNullOrWhiteSpace(request.Description))
                throw new ArgumentException("Give the work a title or a description to compare with earlier voyages.", nameof(request));
            if (request.MaxResults < 1 || request.MaxResults > 50) throw new ArgumentException("MaxResults must be from 1 to 50.", nameof(request));
            if (String.IsNullOrEmpty(caller.TenantId)) throw new ArgumentException("A tenant is required.", nameof(caller));

            List<Pipeline> pipelines = await AllowedAsync(caller, token).ConfigureAwait(false);
            List<Voyage> voyages = await FinishedVoyagesAsync(caller, token).ConfigureAwait(false);
            HashSet<string> work = Words(request.Title + " " + request.Description);
            List<PipelineSuggestion> ranked = pipelines.Select(p => Rank(p, voyages.Where(v => String.Equals(v.PipelineId, p.Id, StringComparison.Ordinal)).ToList(), work)).ToList();
            return new PipelineSuggestions
            {
                WindowDays = WindowDays,
                Suggestions = ranked.OrderByDescending(s => s.Score).ThenByDescending(s => s.SimilarVoyages).ThenByDescending(s => s.Voyages)
                    .ThenBy(s => s.PipelineName, StringComparer.OrdinalIgnoreCase).Take(request.MaxResults).ToList()
            };
        }

        /// <summary>
        /// The share of words two texts have in common (Jaccard), from 0 to 1.
        /// </summary>
        /// <param name="a">Words of one.</param>
        /// <param name="b">Words of the other.</param>
        /// <returns>The overlap.</returns>
        public static double Similarity(HashSet<string> a, HashSet<string> b)
        {
            if (a == null || b == null || a.Count == 0 || b.Count == 0) return 0;
            int shared = a.Count(b.Contains);
            return (double)shared / (a.Count + b.Count - shared);
        }

        /// <summary>
        /// The words of a text that carry meaning: letters and digits, lower case, three characters or longer.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The words.</returns>
        public static HashSet<string> Words(string? text)
        {
            HashSet<string> words = new HashSet<string>(StringComparer.Ordinal);
            if (String.IsNullOrWhiteSpace(text)) return words;
            foreach (string word in text.ToLowerInvariant().Split(text.Where(c => !Char.IsLetterOrDigit(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries))
                if (word.Length >= 3) words.Add(word);
            return words;
        }

        internal static PipelineSuggestion Rank(Pipeline pipeline, List<Voyage> voyages, HashSet<string> work)
        {
            PipelineSuggestion suggestion = new PipelineSuggestion { PipelineId = pipeline.Id, PipelineName = pipeline.Name };
            double weight = 0;
            double successes = 0;
            foreach (Voyage voyage in voyages)
            {
                bool completed = voyage.Status == VoyageStatusEnum.Complete;
                double similarity = Similarity(work, Words(voyage.Title + " " + voyage.Description));
                double w = Math.Max(MinimumWeight, similarity);
                weight += w;
                if (completed) successes += w;
                suggestion.Voyages++;
                if (completed) suggestion.Completed++;
                if (similarity < SimilarFrom) continue;
                suggestion.SimilarVoyages++;
                if (completed) suggestion.SimilarCompleted++;
            }

            suggestion.Score = Math.Round((successes + 1) / (weight + 2), 4);
            suggestion.Reason = suggestion.Voyages == 0
                ? "No finished voyage ran this pipeline in the last " + WindowDays + " days, so it ranks as unknown."
                : suggestion.SimilarCompleted + " of " + suggestion.SimilarVoyages + " similar voyages completed, and " + suggestion.Completed + " of "
                    + suggestion.Voyages + " voyages in all, in the last " + WindowDays + " days.";
            return suggestion;
        }

        private async Task<List<Pipeline>> AllowedAsync(AuthContext caller, CancellationToken token)
        {
            List<Pipeline> pipelines = new List<Pipeline>();
            EnumerationQuery query = new EnumerationQuery { MaxResults = _PageSize };
            while (true)
            {
                EnumerationResult<Pipeline> page = caller.IsAdmin
                    ? await _Database.Pipelines.EnumerateAsync(query, token).ConfigureAwait(false)
                    : await _Database.Pipelines.EnumerateVisibleAsync(caller.TenantId!, caller.IsTenantAdmin ? null : caller.UserId, query, token).ConfigureAwait(false);
                pipelines.AddRange(page.Objects.Where(p => p.Active && !p.IsComposed));
                if (!query.MoveNext(page) || pipelines.Count >= _MaxVoyages) break;
            }

            if (String.IsNullOrEmpty(caller.EmployeeId)) return pipelines;
            DateTime now = DateTime.UtcNow;
            List<AuthorityItem> items = (await _Database.AuthorityItems.EnumerateHeldAsync(caller.TenantId!, caller.EmployeeId, token).ConfigureAwait(false))
                .Where(i => i.Kind == AuthorityKindEnum.ChoosePipeline && !i.RevokedUtc.HasValue && (!i.ExpiresUtc.HasValue || i.ExpiresUtc.Value > now)).ToList();
            return pipelines.Where(p => items.Any(i => AuthorityKindCatalog.Reaches(i.Scopes,
                new AuthorityDemand(AuthorityKindEnum.ChoosePipeline).With(AuthorityScopeKindEnum.Pipeline, p.Id).With(AuthorityScopeKindEnum.Pipeline, p.Name)))).ToList();
        }

        private async Task<List<Voyage>> FinishedVoyagesAsync(AuthContext caller, CancellationToken token)
        {
            List<Voyage> voyages = new List<Voyage>();
            EnumerationQuery query = new EnumerationQuery { MaxResults = _PageSize, CreatedAfter = DateTime.UtcNow.AddDays(-WindowDays) };
            while (voyages.Count < _MaxVoyages)
            {
                EnumerationResult<Voyage> page = caller.IsAdmin || caller.IsTenantAdmin || String.IsNullOrEmpty(caller.UserId)
                    ? await _Database.Voyages.EnumerateAsync(caller.TenantId!, query, token).ConfigureAwait(false)
                    : await _Database.Voyages.EnumerateAsync(caller.TenantId!, caller.UserId!, query, token).ConfigureAwait(false);
                voyages.AddRange(page.Objects.Where(v => !String.IsNullOrEmpty(v.PipelineId) && !v.IsEvaluation
                    && (v.Status == VoyageStatusEnum.Complete || v.Status == VoyageStatusEnum.Failed || v.Status == VoyageStatusEnum.Cancelled)));
                if (!query.MoveNext(page)) break;
            }

            return voyages;
        }
    }
}
