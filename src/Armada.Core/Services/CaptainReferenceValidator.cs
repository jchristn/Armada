namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Checks that the captains and runtime logins a routing setting names exist in a tenant: persona priority and
    /// escalation ladder matchers, pipeline stage targets, voyage captain assignments and mission captain targets. Every
    /// surface (REST, MCP, WebSocket) calls it on create and update so an unknown id is refused with a clear message
    /// instead of silently never matching. Each check returns an error message naming the field and the id, or null when
    /// every reference resolves. Thread safe.
    /// </summary>
    public sealed class CaptainReferenceValidator
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public CaptainReferenceValidator(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check that a captain exists in a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant to look in, or null to look in every tenant (a global administrator).</param>
        /// <param name="captainId">Captain id, or null (nothing to check).</param>
        /// <param name="field">Field name used in the message, for example CaptainTarget.CaptainId.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>An error message, or null when the captain exists or no id was given.</returns>
        /// <exception cref="ArgumentNullException">field is null or empty.</exception>
        public async Task<string?> CheckCaptainAsync(string? tenantId, string? captainId, string field, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(field)) throw new ArgumentNullException(nameof(field));
            if (String.IsNullOrWhiteSpace(captainId)) return null;
            string id = captainId.Trim();
            Captain? captain = String.IsNullOrEmpty(tenantId)
                ? await _Database.Captains.ReadAsync(id, token).ConfigureAwait(false)
                : await _Database.Captains.ReadAsync(tenantId, id, token).ConfigureAwait(false);
            if (captain != null) return null;
            return field + ": captain '" + id + "' was not found in this tenant.";
        }

        /// <summary>
        /// Check that a runtime login exists in a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant to look in, or null to look in every tenant (a global administrator).</param>
        /// <param name="loginId">Runtime login id, or null (nothing to check).</param>
        /// <param name="field">Field name used in the message, for example CaptainTarget.LoginId.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>An error message, or null when the login exists or no id was given.</returns>
        /// <exception cref="ArgumentNullException">field is null or empty.</exception>
        public async Task<string?> CheckLoginAsync(string? tenantId, string? loginId, string field, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(field)) throw new ArgumentNullException(nameof(field));
            if (String.IsNullOrWhiteSpace(loginId)) return null;
            string id = loginId.Trim();
            RuntimeLogin? login = String.IsNullOrEmpty(tenantId)
                ? await _Database.RuntimeLogins.ReadAsync(id, token).ConfigureAwait(false)
                : await _Database.RuntimeLogins.ReadAsync(tenantId, id, token).ConfigureAwait(false);
            if (login != null) return null;
            return field + ": runtime login '" + id + "' was not found in this tenant.";
        }

        /// <summary>
        /// Check a captain target: its shape (<see cref="CaptainTarget.Validate"/>) and, for a Captain or Login target,
        /// that the named captain or login exists in the tenant.
        /// </summary>
        /// <param name="tenantId">Tenant to look in, or null to look in every tenant.</param>
        /// <param name="target">Target, or null (nothing to check).</param>
        /// <param name="field">Field name used in the message, for example CaptainTarget or Stages[2].CaptainTarget.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>An error message, or null when the target is valid.</returns>
        /// <exception cref="ArgumentNullException">field is null or empty.</exception>
        public async Task<string?> CheckTargetAsync(string? tenantId, CaptainTarget? target, string field, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(field)) throw new ArgumentNullException(nameof(field));
            if (target == null) return null;
            try { target.Validate(); }
            catch (ArgumentException ex) { return field + " is invalid: " + ex.Message; }
            if (target.Kind == CaptainTargetKindEnum.Captain) return await CheckCaptainAsync(tenantId, target.CaptainId, field + ".CaptainId", token).ConfigureAwait(false);
            if (target.Kind == CaptainTargetKindEnum.Login) return await CheckLoginAsync(tenantId, target.LoginId, field + ".LoginId", token).ConfigureAwait(false);
            return null;
        }

        /// <summary>
        /// Check the CaptainId and LoginId of every priority or escalation ladder matcher.
        /// </summary>
        /// <param name="tenantId">Tenant to look in, or null to look in every tenant.</param>
        /// <param name="matchers">Matchers, or null (nothing to check).</param>
        /// <param name="name">List name used in the message, for example CaptainPriorities or EscalationLadder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The first error message, or null when every reference resolves.</returns>
        /// <exception cref="ArgumentNullException">name is null or empty.</exception>
        public async Task<string?> CheckMatchersAsync(string? tenantId, List<PersonaCaptainPriority>? matchers, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (matchers == null) return null;
            for (int index = 0; index < matchers.Count; index++)
            {
                PersonaCaptainPriority? matcher = matchers[index];
                if (matcher == null) continue;
                string field = name + "[" + index + "]";
                string? error = await CheckCaptainAsync(tenantId, matcher.CaptainId, field + ".CaptainId", token).ConfigureAwait(false)
                    ?? await CheckLoginAsync(tenantId, matcher.LoginId, field + ".LoginId", token).ConfigureAwait(false);
                if (error != null) return error;
            }

            return null;
        }

        /// <summary>
        /// Check a persona's CaptainPriorities and EscalationLadder references.
        /// </summary>
        /// <param name="tenantId">Tenant to look in, or null to look in every tenant.</param>
        /// <param name="persona">Persona.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The first error message, or null when every reference resolves.</returns>
        /// <exception cref="ArgumentNullException">persona is null.</exception>
        public async Task<string?> CheckPersonaAsync(string? tenantId, Persona persona, CancellationToken token = default)
        {
            if (persona == null) throw new ArgumentNullException(nameof(persona));
            return await CheckMatchersAsync(tenantId, persona.CaptainPriorities, "CaptainPriorities", token).ConfigureAwait(false)
                ?? await CheckMatchersAsync(tenantId, persona.EscalationLadder, "EscalationLadder", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Check every pipeline stage's CaptainTarget (shape and references). Stages are numbered from 1 in the message.
        /// </summary>
        /// <param name="tenantId">Tenant to look in, or null to look in every tenant.</param>
        /// <param name="stages">Stages, or null (nothing to check).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The first error message, or null when every stage target is valid.</returns>
        public async Task<string?> CheckStagesAsync(string? tenantId, List<PipelineStage>? stages, CancellationToken token = default)
        {
            if (stages == null) return null;
            for (int index = 0; index < stages.Count; index++)
            {
                PipelineStage? stage = stages[index];
                if (stage?.CaptainTarget == null) continue;
                string? error = await CheckTargetAsync(tenantId, stage.CaptainTarget, "CaptainTarget for stage " + (index + 1), token).ConfigureAwait(false);
                if (error != null) return error;
            }

            return null;
        }

        /// <summary>
        /// Check the CaptainId and LoginId of every voyage captain assignment.
        /// </summary>
        /// <param name="tenantId">Tenant to look in, or null to look in every tenant.</param>
        /// <param name="assignments">Assignments, or null (nothing to check).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The first error message, or null when every reference resolves.</returns>
        public async Task<string?> CheckAssignmentsAsync(string? tenantId, List<CaptainAssignmentOverride>? assignments, CancellationToken token = default)
        {
            if (assignments == null) return null;
            for (int index = 0; index < assignments.Count; index++)
            {
                CaptainAssignmentOverride? assignment = assignments[index];
                if (assignment == null) continue;
                string field = "CaptainAssignments[" + index + "] (" + assignment.Persona + ")";
                string? error = await CheckCaptainAsync(tenantId, assignment.CaptainId, field + ".CaptainId", token).ConfigureAwait(false)
                    ?? await CheckLoginAsync(tenantId, assignment.LoginId, field + ".LoginId", token).ConfigureAwait(false);
                if (error != null) return error;
            }

            return null;
        }

        #endregion
    }
}
