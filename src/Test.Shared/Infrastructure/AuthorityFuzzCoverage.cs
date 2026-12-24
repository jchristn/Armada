namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// What one sweep of the authority fuzz judged and sent (AG-11.2). The sweep marks every entry it judged for every principal,
    /// and the check compares that with what the server registers, not with the list the sweep walked, so an entry a filter
    /// drops fails the run.
    /// </summary>
    public sealed class AuthorityFuzzCoverage
    {
        /// <summary>Name of the surface: routes, commands or tools.</summary>
        public string Surface { get; }

        /// <summary>Calls sent.</summary>
        public int Sent { get; private set; } = 0;

        /// <summary>Calls sent that had to be refused.</summary>
        public int Refusals { get; private set; } = 0;

        /// <summary>Calls sent that had to be let through to the handler.</summary>
        public int Allowances { get; private set; } = 0;

        private readonly Dictionary<string, HashSet<FuzzPrincipalEnum>> _Judged = new Dictionary<string, HashSet<FuzzPrincipalEnum>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="surface">Name of the surface.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="surface"/> is null or empty.</exception>
        public AuthorityFuzzCoverage(string surface)
        {
            if (String.IsNullOrEmpty(surface)) throw new ArgumentNullException(nameof(surface));
            Surface = surface;
        }

        /// <summary>
        /// Mark an entry as judged for a principal: the sweep decided whether the principal must be refused.
        /// </summary>
        /// <param name="entry">Route, command or tool.</param>
        /// <param name="principal">Principal.</param>
        public void Judged(string entry, FuzzPrincipalEnum principal)
        {
            if (!_Judged.TryGetValue(entry, out HashSet<FuzzPrincipalEnum>? principals)) _Judged[entry] = principals = new HashSet<FuzzPrincipalEnum>();
            principals.Add(principal);
        }

        /// <summary>
        /// Count a call that was sent.
        /// </summary>
        /// <param name="mustRefuse">Whether the call had to be refused.</param>
        public void Counted(bool mustRefuse)
        {
            Sent++;
            if (mustRefuse) Refusals++;
            else Allowances++;
        }

        /// <summary>
        /// The entries of <paramref name="expected"/> that some principal of <paramref name="principals"/> was not judged for.
        /// </summary>
        /// <param name="expected">Every entry the server registers.</param>
        /// <param name="principals">Every principal.</param>
        /// <returns>Entry and principal of each gap; empty when the sweep was complete.</returns>
        public List<string> Gaps(IEnumerable<string> expected, IEnumerable<FuzzPrincipalEnum> principals)
        {
            List<FuzzPrincipalEnum> every = principals.ToList();
            List<string> gaps = new List<string>();
            foreach (string entry in expected.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(e => e, StringComparer.Ordinal))
            {
                _Judged.TryGetValue(entry, out HashSet<FuzzPrincipalEnum>? judged);
                foreach (FuzzPrincipalEnum principal in every)
                    if (judged == null || !judged.Contains(principal)) gaps.Add(entry + " for " + principal);
            }

            return gaps;
        }

        /// <summary>
        /// Fail when an entry the server registers was not judged for every principal.
        /// </summary>
        /// <param name="expected">Every entry the server registers.</param>
        /// <exception cref="AssertionException">Thrown when an entry or a principal was skipped.</exception>
        public void AssertComplete(IEnumerable<string> expected)
        {
            List<string> gaps = Gaps(expected, Enum.GetValues<FuzzPrincipalEnum>());
            if (gaps.Count > 0) throw new AssertionException(Surface + " skipped by the fuzz (" + gaps.Count + "): " + String.Join(", ", gaps.Take(40)));
        }

        /// <summary>
        /// The line the run prints.
        /// </summary>
        /// <returns>Text.</returns>
        public override string ToString()
        {
            int principals = _Judged.Values.SelectMany(p => p).Distinct().Count();
            return Surface + ": " + _Judged.Count + " x " + principals + " principals judged, " + Sent + " sent (" + Refusals + " had to be refused, " + Allowances + " had to be let through)";
        }
    }
}
