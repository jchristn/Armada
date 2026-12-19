namespace Armada.Core.Services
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
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Employee envelopes (AG-6.1): the largest task an employee does reliably, per duty and tier or per captain target.
    /// A person who may edit the employee sets one, and so does a manager above it (the Envelope class of a retune, which
    /// the authority gate checks for an agent). Beside the configured envelopes the Admiral shows the measured ones,
    /// which are advice until someone accepts them.
    /// </summary>
    public class EmployeeEnvelopeService
    {
        #region Public-Members

        /// <summary>
        /// Attempts read for the measured envelope.
        /// </summary>
        public const int AttemptsRead = 200;

        /// <summary>
        /// Longest reason kept.
        /// </summary>
        public const int MaxReasonLength = 1000;

        /// <summary>
        /// Where the measured envelope reads attempts from. Replace it with the track record of AG-6.5 when it lands.
        /// </summary>
        public IEnvelopeEvidence Evidence
        {
            get => _Evidence;
            set => _Evidence = value ?? throw new ArgumentNullException(nameof(Evidence));
        }

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly EmployeeReferenceReader _Employees;
        private readonly Func<DateTime> _UtcNow;
        private IEnvelopeEvidence _Evidence;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public EmployeeEnvelopeService(DatabaseDriver database, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = new EmployeeReferenceReader(database);
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
            _Evidence = new StageOutcomeEnvelopeEvidence(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// An employee's envelopes, configured and measured.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">Employee ID, name or handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The envelopes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not one the caller may see.</exception>
        public async Task<EmployeeEnvelopeView> ReadAsync(AuthContext caller, string employee, CancellationToken token = default)
        {
            Employee found = await _Employees.RequireVisibleAsync(caller, employee, token).ConfigureAwait(false);
            return await ViewAsync(found, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The view of an employee already read.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The envelopes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<EmployeeEnvelopeView> ViewAsync(Employee employee, CancellationToken token = default)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            string tenantId = employee.TenantId ?? Constants.DefaultTenantId;
            List<EmployeeEnvelope> configured = await _Database.EmployeeEnvelopes.EnumerateByEmployeeAsync(tenantId, employee.Id, token).ConfigureAwait(false);
            List<EnvelopeMeasurement> measured = EnvelopeMeasurer.Measure(await _Evidence.ReadAttemptsAsync(tenantId, employee.Id, AttemptsRead, token).ConfigureAwait(false));
            foreach (EnvelopeMeasurement measurement in measured)
            {
                EmployeeEnvelope? same = configured.FirstOrDefault(c => c.CaptainTarget == null && c.Duty == measurement.Duty && c.Tier == measurement.Tier);
                measurement.Accepted = measurement.SizeBand.HasValue && same != null && same.MaxFiles == measurement.MaxFiles
                    && same.MaxSteps == measurement.MaxSteps && same.MaxContextTokens == measurement.MaxContextTokens;
            }

            return new EmployeeEnvelopeView
            {
                EmployeeId = employee.Id,
                EmployeeName = employee.Name,
                Configured = configured.OrderByDescending(Specificity).ThenBy(c => c.CreatedUtc).ToList(),
                Measured = measured
            };
        }

        /// <summary>
        /// Set, replace or clear one envelope.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">Employee ID, name or handle.</param>
        /// <param name="request">The envelope.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee's envelopes afterward.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is out of range, or there is nothing measured to accept.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not one the caller may see.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not change the employee.</exception>
        public async Task<EmployeeEnvelopeView> SetAsync(AuthContext caller, string employee, EmployeeEnvelopeRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);
            Employee found = await _Employees.RequireVisibleAsync(caller, employee, token).ConfigureAwait(false);
            // The authority gate already asked a run for Retune with the Envelope class over this employee.
            if (!CallerKinds.IsRun(caller) && !ScopedVisibility.CanEdit(caller, found.Scope, found.TenantId, found.UserId))
                throw new UnauthorizedAccessException("You may not change " + found.Name + ".");
            if (request.CaptainTarget != null) request.CaptainTarget.Validate();
            if (request.Reason != null && request.Reason.Length > MaxReasonLength) throw new ArgumentException("Reason must be at most " + MaxReasonLength + " characters.");

            DateTime now = _UtcNow();
            EmployeeEnvelope envelope = new EmployeeEnvelope
            {
                TenantId = found.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = found.Id,
                Duty = request.Duty,
                Tier = request.Tier,
                CaptainTarget = request.CaptainTarget,
                Reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
                SetByUserId = String.IsNullOrEmpty(caller.EmployeeId) ? caller.UserId : null,
                SetByEmployeeId = caller.EmployeeId,
                CreatedUtc = now,
                LastUpdateUtc = now
            };

            if (request.AcceptMeasured)
            {
                EmployeeEnvelopeView current = await ViewAsync(found, token).ConfigureAwait(false);
                EnvelopeMeasurement? measured = current.Measured.FirstOrDefault(m => m.Duty == request.Duty && m.Tier == request.Tier && m.SizeBand.HasValue);
                if (measured == null)
                    throw new ArgumentException("There is no measured envelope to accept for " + (request.Duty?.ToString() ?? "every duty") + " on "
                        + (request.Tier?.ToString() ?? "any") + " captains yet. Set the limits yourself, or wait for more attempts.");
                envelope.MaxFiles = measured.MaxFiles;
                envelope.MaxSteps = measured.MaxSteps;
                envelope.MaxContextTokens = measured.MaxContextTokens;
                envelope.Capabilities = current.Configured.FirstOrDefault(c => String.Equals(EnvelopeScopes.KeyOf(c), EnvelopeScopes.KeyOf(envelope), StringComparison.Ordinal))?.Capabilities ?? new List<string>();
                envelope.Source = EnvelopeSourceEnum.AcceptedMeasured;
                envelope.Reason ??= measured.Summary;
            }
            else
            {
                envelope.MaxFiles = Count(request.MaxFiles, "MaxFiles", WorkerEnvelopeRules.MaxCount);
                envelope.MaxSteps = Count(request.MaxSteps, "MaxSteps", WorkerEnvelopeRules.MaxCount);
                envelope.MaxContextTokens = Count(request.MaxContextTokens, "MaxContextTokens", WorkerEnvelopeRules.MaxContextTokens);
                envelope.Capabilities = Capabilities(request.Capabilities);
            }

            string key = EnvelopeScopes.KeyOf(envelope);
            bool clears = !request.AcceptMeasured && !envelope.MaxFiles.HasValue && !envelope.MaxSteps.HasValue && !envelope.MaxContextTokens.HasValue && envelope.Capabilities.Count == 0;
            if (clears)
            {
                await _Database.EmployeeEnvelopes.DeleteAsync(found.Id, key, token).ConfigureAwait(false);
                PlanFitTelemetry.EnvelopeSet("cleared");
            }
            else
            {
                List<EmployeeEnvelope> existing = await _Database.EmployeeEnvelopes.EnumerateByEmployeeAsync(envelope.TenantId!, found.Id, token).ConfigureAwait(false);
                EmployeeEnvelope? before = existing.FirstOrDefault(e => String.Equals(EnvelopeScopes.KeyOf(e), key, StringComparison.Ordinal));
                if (before != null) envelope.CreatedUtc = before.CreatedUtc;
                else if (existing.Count >= EmployeeEnvelope.MaxPerEmployee) throw new ArgumentException(found.Name + " has " + existing.Count + " envelopes, the most one employee may have. Clear one first.");
                await _Database.EmployeeEnvelopes.UpsertAsync(envelope, key, token).ConfigureAwait(false);
                PlanFitTelemetry.EnvelopeSet(request.AcceptMeasured ? "accepted" : "configured");
            }

            return await ViewAsync(found, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static int Specificity(EmployeeEnvelope envelope)
        {
            return (envelope.CaptainTarget != null ? 8 : 0) + (envelope.Tier.HasValue ? 4 : 0) + (envelope.Duty.HasValue ? 1 : 0);
        }

        private static int? Count(int? value, string field, int max)
        {
            if (value.HasValue && (value.Value < 1 || value.Value > max)) throw new ArgumentException(field + " must be between 1 and " + max + ", or null for no limit.");
            return value;
        }

        private static List<string> Capabilities(List<string>? requested)
        {
            SortedSet<string> capabilities = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string raw in requested ?? new List<string>())
            {
                if (String.IsNullOrWhiteSpace(raw)) continue;
                string capability = raw.Trim().ToLowerInvariant();
                if (!WorkerEnvelopeRules.KnownTools.Contains(capability))
                    throw new ArgumentException("Capabilities has unknown capability '" + raw.Trim() + "'; known: " + String.Join(", ", WorkerEnvelopeRules.KnownTools) + ".");
                capabilities.Add(capability);
            }

            return capabilities.ToList();
        }

        #endregion
    }
}
