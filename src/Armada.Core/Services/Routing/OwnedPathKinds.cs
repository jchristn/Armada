namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Which kind of files a mission may change, read from its owned paths. All of them must be of a kind for the kind to count.
    /// </summary>
    internal sealed class OwnedPathKinds
    {
        private static readonly Regex _Operations = WorkRule.Pattern(@"(^|/)(dockerfile[^/]*|[^/]+\.dockerfile|(docker-)?compose[^/]*\.ya?ml|\.dockerignore|\.gitlab-ci\.yml|jenkinsfile|azure-pipelines\.yml|chart\.yaml)$|(^|/)(\.github/workflows|\.circleci|k8s|k3s|kubernetes|minikube|helm|charts)(/|$)");
        private static readonly Regex _Documents = WorkRule.Pattern(@"\.(md|mdx|rst|adoc)$|(^|/)docs/$");
        private static readonly Regex _Tests = WorkRule.Pattern(@"(^|/)(tests?|__tests__|spec|e2e)/|(^|/)[^/]*tests?(\.[^/]+)?/|(test|tests|spec|suite)\.[a-z]+$|(^|/)test_[^/]+$");
        private static readonly Regex _Source = WorkRule.Pattern(@"\.(cs|ts|tsx|js|jsx|mjs|py|go|java|kt|rb|rs|swift|c|cc|cpp|h|php|sql|css|scss|xaml|razor|vue|svelte)$|(^|/)src/");

        /// <summary>Whether the mission names no path.</summary>
        internal bool None { get; }

        /// <summary>Only Dockerfiles, compose, CI and Kubernetes files.</summary>
        internal bool Operations { get; }

        /// <summary>Only documents.</summary>
        internal bool Documents { get; }

        /// <summary>Only tests.</summary>
        internal bool Tests { get; }

        /// <summary>At least one path of application code.</summary>
        internal bool Source { get; }

        internal OwnedPathKinds(IReadOnlyCollection<string>? paths)
        {
            List<string> all = (paths ?? Array.Empty<string>()).Select(p => (p ?? String.Empty).Trim().Replace('\\', '/')).Where(p => p.Length > 0).ToList();
            None = all.Count == 0;
            Operations = !None && all.All(p => _Operations.IsMatch(p));
            Documents = !None && all.All(p => _Documents.IsMatch(p));
            Tests = !None && all.All(p => _Tests.IsMatch(p));
            Source = all.Any(p => _Source.IsMatch(p) && !_Operations.IsMatch(p) && !_Documents.IsMatch(p) && !_Tests.IsMatch(p));
        }
    }
}
