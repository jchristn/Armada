namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Net.Http;
    using System.Net.Http.Json;
    using System.Text.Json;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Client;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Base command settings: the shared output options plus paging for commands that list results.
    /// </summary>
    public class BaseSettings : OutputSettings
    {
        /// <summary>
        /// Records a list command returns.
        /// </summary>
        [Description("Records to return, 1 to 1000 (default: 100)")]
        [CommandOption("--max-results <COUNT>")]
        public int? MaxResults { get; set; }

        /// <summary>
        /// Records a list command skips.
        /// </summary>
        [Description("Records to skip. Not with --continuation-token")]
        [CommandOption("--skip <COUNT>")]
        public int? Skip { get; set; }

        /// <summary>
        /// Position of the next records of a list.
        /// </summary>
        [Description("Token printed by the last list command, to read the records that follow")]
        [CommandOption("--continuation-token <TOKEN>")]
        public string? ContinuationToken { get; set; }

        /// <summary>
        /// Copy the paging options to a query.
        /// </summary>
        /// <typeparam name="T">Query type.</typeparam>
        /// <param name="query">Query.</param>
        /// <param name="defaultMaxResults">Records to return when no option says.</param>
        /// <returns>The query.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        public T ApplyPaging<T>(T query, int defaultMaxResults) where T : PagedQuery
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.SetDefaultPageSize(defaultMaxResults);
            query.MaxResults = MaxResults ?? defaultMaxResults;
            query.Skip = Skip;
            query.ContinuationToken = ContinuationToken;
            return query;
        }

        /// <summary>
        /// Refuse a page size or skip out of range, and a skip with a token, which already says where the list continues.
        /// </summary>
        /// <returns>The validation result.</returns>
        public override ValidationResult Validate()
        {
            if (MaxResults < 1 || MaxResults > 1000) return ValidationResult.Error("--max-results must be 1 to 1000.");
            if (Skip < 0) return ValidationResult.Error("--skip must be 0 or more.");
            if (Skip.HasValue && ContinuationToken != null) return ValidationResult.Error("--skip cannot be combined with --continuation-token.");
            return base.Validate();
        }
    }
}
