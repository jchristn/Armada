namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Finds persona captain priorities that no existing captain can match. Such a priority is skipped silently at
    /// dispatch, so a typo in a Mux endpoint name or a deleted captain quietly turns a fallback off (found on a live
    /// Admiral: Worker, Linter, Test Engineer and Recorder named a Mux endpoint no captain used).
    /// </summary>
    public static class PersonaRoutingAudit
    {
        /// <summary>
        /// Describe every active persona priority that matches none of the active captains in the persona's tenant.
        /// </summary>
        /// <param name="personas">Personas to check.</param>
        /// <param name="captains">Captains to match against.</param>
        /// <returns>One line per unmatched priority, for example "Worker priority 3 (Runtime Mux, Endpoint x)".</returns>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public static List<string> FindUnmatchedPriorities(IEnumerable<Persona> personas, IReadOnlyList<Captain> captains)
        {
            if (personas == null) throw new ArgumentNullException(nameof(personas));
            if (captains == null) throw new ArgumentNullException(nameof(captains));
            List<string> unmatched = new List<string>();
            foreach (Persona persona in personas.Where(p => p != null && p.Active).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                List<Captain> candidates = captains.Where(c => c.Active && SameTenant(persona.TenantId, c.TenantId)).ToList();
                for (int i = 0; i < persona.CaptainPriorities.Count; i++)
                {
                    PersonaCaptainPriority priority = persona.CaptainPriorities[i];
                    if (candidates.Any(c => PersonaCaptainPrioritySelector.Matches(priority, c))) continue;
                    unmatched.Add(persona.Name + " priority " + (i + 1) + " (" + Describe(priority) + ")");
                }
            }

            return unmatched;
        }

        private static bool SameTenant(string? personaTenant, string? captainTenant)
        {
            // A built-in persona with no tenant can route to any tenant's captains.
            return String.IsNullOrEmpty(personaTenant) || String.Equals(personaTenant, captainTenant, StringComparison.Ordinal);
        }

        private static string Describe(PersonaCaptainPriority priority)
        {
            List<string> parts = new List<string>();
            if (priority.CaptainId != null) parts.Add("Captain " + priority.CaptainId);
            if (priority.LoginId != null) parts.Add("Login " + priority.LoginId);
            if (priority.Runtime.HasValue) parts.Add("Runtime " + priority.Runtime.Value);
            if (priority.Model != null) parts.Add("Model " + priority.Model);
            if (priority.Endpoint != null) parts.Add("Endpoint " + priority.Endpoint);
            if (priority.MinimumTier.HasValue) parts.Add("Tier " + priority.MinimumTier.Value + " or higher");
            return parts.Count == 0 ? "any captain" : String.Join(", ", parts);
        }
    }
}
