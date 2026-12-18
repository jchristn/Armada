namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// A move, retirement, restoration, retune or trial was refused. Code is a code of the error code registry (Locked,
    /// EvidenceRequired, TrialRequired, ShadowUnsupported, Cycle, TooManyReports and others). REST answers 409 with the code in
    /// Data.Code; MCP answers Conflict with the code.
    /// </summary>
    public class OrganizationRefusedException : InvalidOperationException
    {
        /// <summary>
        /// Code of the first refusal.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Every refusal.
        /// </summary>
        public IReadOnlyList<OrganizationRefusal> Refusals { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="refusals">Refusals, at least one.</param>
        /// <exception cref="ArgumentException">Thrown when refusals is null or empty.</exception>
        public OrganizationRefusedException(IReadOnlyList<OrganizationRefusal> refusals)
            : base(refusals == null || refusals.Count == 0 ? throw new ArgumentException("A refusal is required.", nameof(refusals)) : String.Join(" ", refusals.Select(r => r.Message)))
        {
            Refusals = refusals;
            Code = refusals[0].Code;
        }

        /// <summary>
        /// Instantiate with one refusal.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <param name="message">What is wrong and what to do.</param>
        public OrganizationRefusedException(string code, string message)
            : this(new List<OrganizationRefusal> { new OrganizationRefusal { Code = code, Message = message } })
        {
        }
    }
}
