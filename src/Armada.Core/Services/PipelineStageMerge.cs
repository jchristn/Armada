namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Keeps stored stage values for members a pipeline update omitted. A pipeline update replaces the stage list, and a
    /// client that edits only, say, the employee order must not lose each stage's description, captain target, review
    /// settings or optional flag. Each incoming stage is matched to a stored stage by id (when sent and found), else by
    /// order (when sent), else by position; a match by order or position counts only when the employee is the same, so a
    /// different stage never inherits another stage's settings. For every member the caller omitted, the matched stored
    /// value is copied. A sent member, including an explicit null CaptainTarget, always wins.
    /// The duty and the employee id are kept only while the employee is the same. Pure and thread safe.
    /// </summary>
    public static class PipelineStageMerge
    {
        #region Public-Methods

        /// <summary>
        /// Copy stored values into the incoming stages for every member the caller omitted.
        /// </summary>
        /// <param name="stored">The pipeline's current stages (may be null or empty).</param>
        /// <param name="incoming">The stages the update will store; changed in place.</param>
        /// <param name="presence">Which members each incoming stage sent, in the same order as <paramref name="incoming"/>;
        /// null or shorter lists mean nothing is known for those stages, so they are left as sent.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="incoming"/> is null.</exception>
        public static void PreserveOmitted(List<PipelineStage>? stored, List<PipelineStage> incoming, List<PipelineStageFieldPresence>? presence)
        {
            if (incoming == null) throw new ArgumentNullException(nameof(incoming));
            if (stored == null || stored.Count == 0 || presence == null) return;
            List<PipelineStage> ordered = stored.OrderBy(s => s.Order).ToList();
            for (int i = 0; i < incoming.Count && i < presence.Count; i++)
            {
                PipelineStageFieldPresence sent = presence[i];
                PipelineStage? match = Match(ordered, incoming[i], sent, i);
                if (match == null) continue;
                PipelineStage target = incoming[i];
                if (String.Equals(match.EmployeeName, target.EmployeeName, StringComparison.OrdinalIgnoreCase))
                {
                    // Both belong to the employee: a stage given to another one must not keep them.
                    if (!sent.EmployeeIdSent) target.EmployeeId = match.EmployeeId;
                    if (!sent.DutySent) target.Duty = match.Duty;
                }
                if (!sent.DescriptionSent) target.Description = match.Description;
                if (!sent.CaptainTargetSent) target.CaptainTarget = match.CaptainTarget;
                if (!sent.IsOptionalSent) target.IsOptional = match.IsOptional;
                if (!sent.RequiresReviewSent) target.RequiresReview = match.RequiresReview;
                if (!sent.ReviewDenyActionSent) target.ReviewDenyAction = match.ReviewDenyAction;
                if (!sent.FirstResponseTimeoutMsSent) target.FirstResponseTimeoutMs = match.FirstResponseTimeoutMs;
                if (!sent.StageBudgetMinutesSent) target.StageBudgetMinutes = match.StageBudgetMinutes;
                if (!sent.OverrunActionSent) target.OverrunAction = match.OverrunAction;
            }
        }

        #endregion

        #region Private-Methods

        private static PipelineStage? Match(List<PipelineStage> ordered, PipelineStage incoming, PipelineStageFieldPresence sent, int index)
        {
            if (sent.IdSent && !String.IsNullOrWhiteSpace(sent.Id))
            {
                PipelineStage? byId = ordered.FirstOrDefault(s => String.Equals(s.Id, sent.Id, StringComparison.Ordinal));
                if (byId != null) return byId;
            }

            PipelineStage? candidate = null;
            if (sent.OrderSent && sent.Order.HasValue) candidate = ordered.FirstOrDefault(s => s.Order == sent.Order.Value);
            else if (index < ordered.Count) candidate = ordered[index];
            if (candidate == null) return null;
            return String.Equals(candidate.EmployeeName, incoming.EmployeeName, StringComparison.OrdinalIgnoreCase) ? candidate : null;
        }

        #endregion
    }
}
