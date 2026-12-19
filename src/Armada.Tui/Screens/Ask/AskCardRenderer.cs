namespace Armada.Tui.Screens.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Ask;
    using Armada.Tui.Approvals;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Theming;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Content;

    /// <summary>
    /// Renders the Ask transcript's boxed cards as styled lines: the confirm card (the dashboard's
    /// <c>AskConfirmCard</c>: label, tool, source, status, summary, exact arguments, expiry, decision keys, and outcome)
    /// and the live work card (<c>AskWorkCard</c>: type, title, status, progress bar, counts by status, per-mission and
    /// per-target rows, error, updated time). ASCII borders throughout. Thread-safe (stateless).
    /// </summary>
    public static class AskCardRenderer
    {
        #region Public-Methods

        /// <summary>
        /// Lines of a confirm card.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <param name="compact">Compact (on an ActionResult): "Action" label only.</param>
        /// <param name="expanded">Arguments and result expanded.</param>
        /// <param name="busy">An approve or reject call is in flight.</param>
        /// <param name="theme">Theme.</param>
        /// <param name="loc">Localization.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="width">Width in cells.</param>
        /// <returns>Lines.</returns>
        public static List<StyledText> ConfirmCard(Proposal proposal, bool compact, bool expanded, bool busy, ArmadaTheme theme, LocalizationService loc, DateTime nowUtc, int width)
        {
            return ConfirmCard(proposal, compact, expanded, busy, theme, loc, nowUtc, width, null);
        }

        /// <summary>
        /// Lines of a confirm card, also reporting where its clickable buttons were drawn.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <param name="compact">Compact (on an ActionResult): "Action" label only.</param>
        /// <param name="expanded">Arguments and result expanded.</param>
        /// <param name="busy">An approve or reject call is in flight.</param>
        /// <param name="theme">Theme.</param>
        /// <param name="loc">Localization.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="width">Width in cells.</param>
        /// <param name="buttons">Receives the buttons (line within the returned lines, cell range, action), or null.</param>
        /// <returns>Lines.</returns>
        public static List<StyledText> ConfirmCard(Proposal proposal, bool compact, bool expanded, bool busy, ArmadaTheme theme, LocalizationService loc, DateTime nowUtc, int width, List<AskCardButton>? buttons)
        {
            return ConfirmCard(proposal, compact, expanded, busy, false, theme, loc, nowUtc, width, buttons);
        }

        /// <summary>
        /// Lines of a confirm card; a pending card the focused transcript has selected also spells out its keys under the
        /// buttons ("&gt; a Approve   r Reject   x Arguments").
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <param name="compact">Compact (on an ActionResult): "Action" label only.</param>
        /// <param name="expanded">Arguments and result expanded.</param>
        /// <param name="busy">An approve or reject call is in flight.</param>
        /// <param name="focused">The card is selected in the focused transcript.</param>
        /// <param name="theme">Theme.</param>
        /// <param name="loc">Localization.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="width">Width in cells.</param>
        /// <param name="buttons">Receives the buttons, or null.</param>
        /// <returns>Lines.</returns>
        public static List<StyledText> ConfirmCard(Proposal proposal, bool compact, bool expanded, bool busy, bool focused, ArmadaTheme theme, LocalizationService loc, DateTime nowUtc, int width, List<AskCardButton>? buttons)
        {
            bool pending = proposal.Status == ProposalStatusEnum.Pending;
            int inner = Math.Max(10, width - 4);
            CellStyle statusStyle = ProposalStyle(proposal.Status, theme);
            StyledText title = StyledText.From(compact ? loc.T("Action") : pending ? loc.T("Approval needed") : loc.T("Action"), pending ? theme.Warning.WithAttribute(CellAttributes.Bold, true) : theme.Accent)
                .Append(StyledText.From("  " + proposal.ToolName + "  ", theme.Code))
                .Append(StyledText.From(proposal.Source == ProposalSourceEnum.QuickAction ? loc.T("Quick action") : loc.T("Proposed by the captain"), theme.Muted));
            StyledText right = StyledText.From(ProposalMarker(proposal.Status) + " " + loc.T(proposal.Status.ToString()), statusStyle);
            List<StyledText> body = new List<StyledText>();
            int decisionIndex = -1;
            int[] decisionStarts = new int[0];
            int[] decisionWidths = new int[0];
            if (!String.IsNullOrWhiteSpace(proposal.SummaryText)) body.AddRange(Para(proposal.SummaryText, theme.Text, inner));
            string args = ApprovalActions.Pretty(proposal.ArgumentsText);
            if (args.Length > 0)
            {
                body.Add(StyledText.From((expanded ? "v " : "> ") + loc.T("Exact arguments") + "  (x " + (expanded ? loc.T("hide") : loc.T("show")) + ", y " + loc.T("copy") + ")", theme.Muted));
                if (expanded) body.AddRange(Para(args, theme.Code, inner, "  "));
            }

            if (pending)
            {
                string note = proposal.ExpiresUtc != null
                    ? loc.T("Nothing runs until you approve. Expires {{time}}.", LocalizationArgs.Of("time", ExpiryText(proposal.ExpiresUtc.Value, loc, nowUtc)))
                    : loc.T("Nothing runs until you approve.");
                body.AddRange(Para(note, theme.Muted, inner));
                if (!compact && proposal.Approvers != null && proposal.Approvers.Count > 0)
                    body.AddRange(Para(loc.T("Who can answer") + ": " + String.Join(", ", proposal.Approvers.Select(a => a.Name).Distinct(StringComparer.Ordinal)), theme.Muted, inner));
                if (busy)
                {
                    body.Add(StyledText.From(loc.T("Working..."), theme.Info));
                }
                else
                {
                    // Buttons work with the mouse whatever has keyboard focus; the key in parentheses works once the
                    // card has focus.
                    string approve = "[" + loc.T("Approve") + "]";
                    string reject = "[" + loc.T("Reject") + "]";
                    string arguments = "[" + loc.T("Arguments") + "]";
                    StyledText line = StyledText.From(approve, theme.Success.WithAttribute(CellAttributes.Bold, true))
                        .Append(StyledText.From(" (a)   ", theme.Muted))
                        .Append(StyledText.From(reject, theme.Error.WithAttribute(CellAttributes.Bold, true)))
                        .Append(StyledText.From(" (r)   ", theme.Muted))
                        .Append(StyledText.From(arguments, theme.Muted))
                        .Append(StyledText.From(" (x)", theme.Muted));
                    decisionIndex = body.Count;
                    decisionStarts = new int[] { 0, TextCells.Width(approve) + 7, TextCells.Width(approve) + 7 + TextCells.Width(reject) + 7 };
                    decisionWidths = new int[] { TextCells.Width(approve), TextCells.Width(reject), TextCells.Width(arguments) };
                    body.Add(line);
                    if (focused) body.Add(StyledText.From("> a " + loc.T("Approve") + "   r " + loc.T("Reject") + "   x " + loc.T("Arguments"), theme.Accent.WithAttribute(CellAttributes.Bold, true)));
                }
            }
            else if (proposal.Status == ProposalStatusEnum.Approved)
            {
                body.Add(StyledText.From(loc.T("Approved. Running now..."), theme.Info));
            }
            else if (proposal.Status == ProposalStatusEnum.Rejected)
            {
                body.Add(StyledText.From(loc.T("Rejected. Nothing was run."), theme.Muted));
            }
            else if (proposal.Status == ProposalStatusEnum.Expired)
            {
                body.Add(StyledText.From(loc.T("Expired without running."), theme.Muted));
            }
            else if (proposal.Status == ProposalStatusEnum.Executed)
            {
                string ran = proposal.ExecutedUtc != null
                    ? loc.T("Ran {{time}}.", LocalizationArgs.Of("time", loc.FormatRelative(proposal.ExecutedUtc.Value, nowUtc)))
                    : loc.T("Ran successfully.");
                body.Add(StyledText.From(ran, theme.Success));
                string result = ApprovalActions.Pretty(proposal.ResultText);
                if (result.Length > 0)
                {
                    body.Add(StyledText.From((expanded ? "v " : "> ") + loc.T("Result") + "  (x " + (expanded ? loc.T("hide") : loc.T("show")) + ")", theme.Muted));
                    if (expanded) body.AddRange(Para(result, theme.Code, inner, "  "));
                }
            }
            else if (proposal.Status == ProposalStatusEnum.Failed)
            {
                body.AddRange(Para(!String.IsNullOrEmpty(proposal.ErrorText) ? proposal.ErrorText! : loc.T("The action failed."), theme.Error, inner));
            }

            if (buttons != null && decisionIndex >= 0 && body[decisionIndex].Width <= inner)
            {
                // The box draws a top edge, then each body line (wrapped when wider than the box), each prefixed "| ".
                int line = 1;
                for (int i = 0; i < decisionIndex; i++) line += body[i].Width <= inner ? 1 : TextWrapper.Wrap(body[i], inner).Count;
                AskCardActionEnum[] actions = new AskCardActionEnum[] { AskCardActionEnum.Approve, AskCardActionEnum.Reject, AskCardActionEnum.Arguments };
                for (int b = 0; b < actions.Length; b++)
                {
                    buttons.Add(new AskCardButton { Line = line, X = 2 + decisionStarts[b], Width = decisionWidths[b], Action = actions[b], ProposalId = proposal.Id });
                }
            }

            return Box(title, right, body, pending ? theme.Warning : theme.Border, width);
        }

        /// <summary>
        /// Lines of a live work card; fills the block's row bookkeeping (row starts, heights, mission ids, PR URLs,
        /// routes) so the view can select rows.
        /// </summary>
        /// <param name="block">Block receiving row bookkeeping.</param>
        /// <param name="work">Tracked work, or null.</param>
        /// <param name="snapshot">Snapshot, or null.</param>
        /// <param name="workRows">Rows read from the paged row enumeration, or null before they are read.</param>
        /// <param name="highlighted">Emphasize the card.</param>
        /// <param name="lineOffset">Lines that precede the card inside the block.</param>
        /// <param name="theme">Theme.</param>
        /// <param name="loc">Localization.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="width">Width.</param>
        /// <returns>Lines.</returns>
        public static List<StyledText> WorkCard(AskBlock block, TrackedWork? work, TrackedWorkSnapshot? snapshot, AskWorkRows? workRows, bool highlighted, int lineOffset, ArmadaTheme theme, LocalizationService loc, DateTime nowUtc, int width)
        {
            int inner = Math.Max(10, width - 4);
            TrackedEntityTypeEnum type = snapshot?.EntityType ?? work?.EntityType ?? TrackedEntityTypeEnum.Voyage;
            string entityId = snapshot?.EntityId ?? work?.EntityId ?? "";
            string titleText = !String.IsNullOrEmpty(work?.Title) ? work!.Title : !String.IsNullOrEmpty(snapshot?.Title) ? snapshot!.Title : entityId;
            string? status = snapshot?.Status ?? work?.Status;
            bool active = snapshot != null ? AskWorkLogic.IsActive(snapshot) : AskWorkLogic.IsActive(work);
            StyledText title = StyledText.From(loc.T(AskWorkLogic.EntityLabel(type)) + "  ", theme.Muted)
                .Append(StyledText.From(titleText, theme.Accent.WithAttribute(CellAttributes.Bold, true)));
            StyledText right = String.IsNullOrEmpty(status)
                ? StyledText.From(loc.T("Waiting for status..."), theme.Muted)
                : StyledText.From((active ? "* " : "") + StatusBadge.Label(status, loc.T(status!)), StatusBadge.Style(status, theme));
            List<StyledText> body = new List<StyledText>();
            AskWorkProgress? progress = AskWorkLogic.Progress(snapshot);
            if (progress != null)
            {
                int barWidth = Math.Min(24, Math.Max(8, inner / 3));
                int done = progress.Total > 0 ? (int)Math.Round((progress.Done - progress.Failed) * (double)barWidth / progress.Total) : 0;
                int failed = progress.Total > 0 ? (int)Math.Round(progress.Failed * (double)barWidth / progress.Total) : 0;
                done = Math.Clamp(done, 0, barWidth);
                failed = Math.Clamp(failed, 0, barWidth - done);
                StyledText bar = StyledText.From("[", theme.Muted)
                    .Append(StyledText.From(new string('=', done), theme.Success))
                    .Append(StyledText.From(new string('x', failed), theme.Error))
                    .Append(StyledText.From(new string('-', barWidth - done - failed), theme.Muted))
                    .Append(StyledText.From("] ", theme.Muted))
                    .Append(StyledText.From(loc.T("{{done}} of {{total}} finished", LocalizationArgs.Of("done", progress.Done, "total", progress.Total)), theme.Text));
                if (progress.Failed > 0) bar = bar.Append(StyledText.From(", " + loc.T("{{count}} failed", LocalizationArgs.Of("count", progress.Failed)), theme.Error));
                body.AddRange(bar.Width <= inner ? new List<StyledText> { bar } : TextWrapper.Wrap(bar, inner));
            }

            List<AskStatusCount> counts = AskWorkLogic.StatusCounts(snapshot);
            if (counts.Count > 1)
            {
                StyledText line = StyledText.Empty;
                foreach (AskStatusCount c in counts) line = line.Append(StyledText.From(loc.T(c.Status) + " ", theme.Muted)).Append(StyledText.From(c.Count.ToString(CultureInfo.InvariantCulture) + "   ", theme.Text));
                body.AddRange(TextWrapper.Wrap(line, inner));
            }

            int headerLines = 1;
            if (snapshot?.BlackBox != null) BlackBoxBody(block, snapshot.BlackBox, lineOffset + headerLines, body, theme, loc, inner);

            List<TrackedWorkMissionSnapshot> missions = workRows?.Missions ?? new List<TrackedWorkMissionSnapshot>();
            List<TrackedWorkTargetSnapshot> targets = workRows?.Targets ?? new List<TrackedWorkTargetSnapshot>();
            if (missions.Count > 0)
            {
                foreach (TrackedWorkMissionSnapshot m in missions)
                {
                    List<StyledText> rows = MissionRow(m, theme, loc, inner);
                    block.RowLines.Add(lineOffset + headerLines + body.Count);
                    block.RowHeights.Add(rows.Count);
                    block.RowMissionIds.Add(m.Id);
                    block.RowPrUrls.Add(String.IsNullOrEmpty(m.PrUrl) ? null : m.PrUrl);
                    block.RowRoutes.Add("/missions/" + Uri.EscapeDataString(m.Id));
                    body.AddRange(rows);
                }
            }
            else if (targets.Count > 0)
            {
                foreach (TrackedWorkTargetSnapshot t in targets)
                {
                    List<StyledText> rows = TargetRow(t, theme, loc, inner);
                    block.RowLines.Add(lineOffset + headerLines + body.Count);
                    block.RowHeights.Add(rows.Count);
                    block.RowMissionIds.Add(String.IsNullOrEmpty(t.MissionId) ? null : t.MissionId);
                    block.RowPrUrls.Add(null);
                    block.RowRoutes.Add(!String.IsNullOrEmpty(t.MissionId) ? "/missions/" + Uri.EscapeDataString(t.MissionId!)
                        : !String.IsNullOrEmpty(t.VoyageId) ? "/voyages/" + Uri.EscapeDataString(t.VoyageId!)
                        : !String.IsNullOrEmpty(t.VesselId) ? "/vessels/" + Uri.EscapeDataString(t.VesselId) : null);
                    body.AddRange(rows);
                }
            }

            int shownRows = missions.Count > 0 ? missions.Count : targets.Count;
            if (workRows != null && workRows.TotalRecords > shownRows)
                body.Add(StyledText.From(loc.T("Showing {{shown}} of {{total}} rows; Enter opens the full list", LocalizationArgs.Of("shown", shownRows, "total", workRows.TotalRecords)), theme.Muted));
            if (!String.IsNullOrEmpty(snapshot?.ErrorText) && snapshot!.BlackBox == null) body.AddRange(Para(snapshot.ErrorText!, theme.Error, inner));
            if (snapshot == null) body.Add(StyledText.From(loc.T("Loading live status..."), theme.Muted));
            DateTime? updated = snapshot?.CapturedUtc ?? work?.LastChangeUtc;
            StyledText footer = StyledText.Empty;
            if (updated != null) footer = footer.Append(StyledText.From(loc.T("Updated {{time}}", LocalizationArgs.Of("time", loc.FormatRelative(updated.Value, nowUtc))) + "   ", theme.Muted));
            footer = footer.Append(StyledText.From("Enter " + loc.T("Open details"), theme.Muted));
            if (missions.Count > 0) footer = footer.Append(StyledText.From("  o " + loc.T("PR") + "  l " + loc.T("Log") + "  d " + loc.T("Diff"), theme.Muted));
            body.Add(footer);
            CellStyle border = highlighted ? theme.Accent.WithAttribute(CellAttributes.Bold, true) : active ? theme.Info : theme.Border;
            return Box(title, right, body, border, width);
        }

        /// <summary>
        /// Draw a titled ASCII box around body lines.
        /// </summary>
        /// <param name="title">Title (left of the top edge).</param>
        /// <param name="right">Label at the right of the top edge.</param>
        /// <param name="body">Body lines (already wrapped to width - 4).</param>
        /// <param name="border">Border style.</param>
        /// <param name="width">Width.</param>
        /// <returns>Lines.</returns>
        public static List<StyledText> Box(StyledText title, StyledText right, List<StyledText> body, CellStyle border, int width)
        {
            int w = Math.Max(14, width);
            int inner = w - 4;
            List<StyledText> lines = new List<StyledText>();
            int rightWidth = right.Width;
            int titleBudget = Math.Max(1, w - 6 - rightWidth - 2);
            StyledText fittedTitle = Fit(title, titleBudget);
            int dashes = Math.Max(1, w - 4 - fittedTitle.Width - rightWidth - 3);
            StyledText top = StyledText.From("+- ", border).Append(fittedTitle).Append(StyledText.From(" " + new string('-', dashes) + " ", border));
            if (top.Width + rightWidth + 2 <= w) top = top.Append(right);
            top = top.Append(StyledText.From(new string('-', Math.Max(0, w - top.Width - 1)) + "+", border));
            lines.Add(top);
            foreach (StyledText raw in body)
            {
                foreach (StyledText row in raw.Width <= inner ? new List<StyledText> { raw } : TextWrapper.Wrap(raw, inner))
                {
                    int pad = Math.Max(0, inner - row.Width);
                    lines.Add(StyledText.From("| ", border).Append(row).Append(StyledText.From(new string(' ', pad) + " |", border)));
                }
            }

            lines.Add(StyledText.From("+" + new string('-', w - 2) + "+", border));
            return lines;
        }

        /// <summary>
        /// Wrap plain text (newlines kept) into styled lines.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="style">Style.</param>
        /// <param name="width">Width.</param>
        /// <param name="indent">Prefix for every line.</param>
        /// <returns>Lines.</returns>
        public static List<StyledText> Para(string text, CellStyle style, int width, string indent = "")
        {
            List<StyledText> lines = new List<StyledText>();
            foreach (string source in (text ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = source.TrimStart(' ');
                string lead = indent + new string(' ', Math.Min(source.Length - trimmed.Length, Math.Max(0, width / 2)));
                int w = Math.Max(1, width - TextCells.Width(lead));
                foreach (string line in TextCells.Wrap(trimmed, w)) lines.Add(StyledText.From(lead + line, style));
            }

            return lines;
        }

        /// <summary>
        /// Expiry time text: local time today, or the local date and time.
        /// </summary>
        /// <param name="expiresUtc">Expiry.</param>
        /// <param name="loc">Localization.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>Text.</returns>
        public static string ExpiryText(DateTime expiresUtc, LocalizationService loc, DateTime nowUtc)
        {
            DateTime local = DateTime.SpecifyKind(expiresUtc, DateTimeKind.Utc).ToLocalTime();
            DateTime today = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc).ToLocalTime().Date;
            string clock = local.ToString("t", loc.Culture);
            TimeSpan left = expiresUtc - nowUtc;
            string prefix = left.TotalSeconds > 0 && left.TotalMinutes < 120 ? loc.T("in {{minutes}} min", LocalizationArgs.Of("minutes", Math.Max(1, (int)Math.Ceiling(left.TotalMinutes)))) + ", " : "";
            return prefix + (local.Date == today ? clock : local.ToString("g", loc.Culture));
        }

        #endregion

        #region Private-Methods

        private static CellStyle ProposalStyle(ProposalStatusEnum status, ArmadaTheme theme)
        {
            switch (status)
            {
                case ProposalStatusEnum.Executed: return theme.Success;
                case ProposalStatusEnum.Failed: return theme.Error;
                case ProposalStatusEnum.Approved: return theme.Info;
                case ProposalStatusEnum.Pending: return theme.Warning;
                default: return theme.Muted;
            }
        }

        private static string ProposalMarker(ProposalStatusEnum status)
        {
            switch (status)
            {
                case ProposalStatusEnum.Executed: return "+";
                case ProposalStatusEnum.Failed: return "x";
                case ProposalStatusEnum.Approved: return "~";
                case ProposalStatusEnum.Pending: return "!";
                default: return "-";
            }
        }

        /// <summary>
        /// The black box card body (plan 10.3): status chips, where and how, the findings, conflicting missions (rows
        /// that open the mission), and the ranked recovery paths, which the captain proposes when asked to fix it.
        /// </summary>
        private static void BlackBoxBody(AskBlock block, ConversationBlackBoxCard card, int firstLine, List<StyledText> body, ArmadaTheme theme, LocalizationService loc, int width)
        {
            BlackBoxDigest d = card.Digest;
            StyledText chips = StyledText.Empty;
            void Chip(string label, string? value, CellStyle style)
            {
                if (String.IsNullOrEmpty(value) || value == "Unknown") return;
                chips = chips.Append(StyledText.From(loc.T(label) + " ", theme.Muted)).Append(StyledText.From(value + "   ", style));
            }

            Chip("Triage", d.TriageConfidence.HasValue ? loc.T(d.Triage.ToString()) + " (" + loc.T(d.TriageConfidence.Value.ToString()) + ")" : loc.T(d.Triage.ToString()), theme.Warning);
            Chip("Kind", d.Kind == null || d.Kind.Value.ToString() == "Unknown" ? null : loc.T(d.Kind.Value.ToString()), theme.Error);
            Chip("Step", Operations.BlackBoxText.Where(d.Phase, d.Step, loc), theme.Text);
            if (d.CaptureMode != BlackBoxCaptureModeEnum.Inline) Chip("Captured by", loc.T(d.CaptureMode.ToString()), theme.Warning);
            Chip("Resolution", loc.T(d.Resolution.ToString()), theme.Text);
            if (chips.Width > 0) body.AddRange(TextWrapper.Wrap(chips, width));

            string where = String.Join(" ", new[] { String.IsNullOrEmpty(d.SourceFile) ? null : d.SourceFile + (d.SourceLine.HasValue ? ":" + d.SourceLine.Value.ToString(CultureInfo.InvariantCulture) : ""), d.Method, d.Host }.Where(v => !String.IsNullOrEmpty(v)));
            if (where.Length > 0) body.AddRange(Para(loc.T("Where") + ": " + where, theme.Text, width));
            if (!String.IsNullOrEmpty(d.StatusBefore) || !String.IsNullOrEmpty(d.StatusAfter)) body.AddRange(Para(loc.T("Status") + ": " + (d.StatusBefore ?? "?") + " -> " + (d.StatusAfter ?? "?"), theme.Text, width));
            if (!String.IsNullOrEmpty(d.Mechanism)) body.AddRange(Para(loc.T("How") + ": " + d.Mechanism, theme.Text, width));
            if (!String.IsNullOrEmpty(d.Reason)) body.AddRange(Para(d.Reason!, theme.Error, width));
            foreach (BlackBoxFinding finding in d.Why) body.AddRange(Para(loc.T("Why") + ": " + finding.RuleId + " (" + loc.T(finding.Confidence.ToString()) + ") " + finding.Statement, theme.Text, width));

            if (card.ConflictingMissions.Count > 0) body.Add(StyledText.From(loc.T("Conflicting missions"), theme.Muted));
            foreach (BlackBoxConflictingMission m in card.ConflictingMissions)
            {
                string text = "  " + (m.Title ?? m.MissionId ?? loc.T("Unknown change")) + (String.IsNullOrEmpty(m.CommitHash) ? "" : " " + m.CommitHash!.Substring(0, Math.Min(10, m.CommitHash.Length)));
                List<StyledText> rows = Para(text, theme.Accent, width);
                if (!String.IsNullOrEmpty(m.MissionId))
                {
                    block.RowLines.Add(firstLine + body.Count);
                    block.RowHeights.Add(rows.Count);
                    block.RowMissionIds.Add(m.MissionId);
                    block.RowPrUrls.Add(null);
                    block.RowRoutes.Add("/missions/" + Uri.EscapeDataString(m.MissionId!));
                }

                body.AddRange(rows);
            }

            if (d.RecoveryPaths.Count > 0) body.Add(StyledText.From(loc.T("Recovery paths"), theme.Muted));
            foreach (BlackBoxRecoveryPath path in d.RecoveryPaths.OrderBy(p => p.Rank))
                body.AddRange(Para("  " + path.Rank.ToString(CultureInfo.InvariantCulture) + ". " + path.Title + " (" + path.Id + ")" + (path.DataLossRisk ? " - " + loc.T("Risks data loss") : ""), path.DataLossRisk ? theme.Error : theme.Text, width));
            if (card.FollowUps.Count > 0)
                body.AddRange(Para(loc.T("Follow-ups") + ": " + String.Join(", ", card.FollowUps.Select(f => loc.T(f.Label))), theme.Muted, width));
        }

        private static List<StyledText> MissionRow(TrackedWorkMissionSnapshot m, ArmadaTheme theme, LocalizationService loc, int width)
        {
            List<StyledText> rows = new List<StyledText>();
            bool failed = AskWorkLogic.IsFailedChild(m.Status);
            string status = TextCells.PadRight(StatusBadge.Label(m.Status, loc.T(m.Status)), 16);
            StyledText first = StyledText.From(status + " ", StatusBadge.Style(m.Status, theme))
                .Append(StyledText.From(String.IsNullOrEmpty(m.Title) ? m.Id : m.Title, failed ? theme.Error : theme.Text));
            if (!String.IsNullOrEmpty(m.CaptainName) || !String.IsNullOrEmpty(m.CaptainId))
                first = first.Append(StyledText.From("   " + (m.CaptainName ?? m.CaptainId), theme.Muted));
            rows.Add(Fit(first, width));
            List<string> facts = new List<string>();
            string? stage = !String.IsNullOrEmpty(m.PipelineStage) ? m.PipelineStage : m.EmployeeName;
            if (!String.IsNullOrEmpty(stage)) facts.Add(loc.T("Stage") + ": " + stage);
            if (!String.IsNullOrEmpty(m.CheckRunStatus)) facts.Add(loc.T("Checks") + ": " + loc.T(m.CheckRunStatus!));
            string? merge = m.MergeQueueStatus ?? m.MergeStatus;
            if (!String.IsNullOrEmpty(merge)) facts.Add(loc.T("Merge") + ": " + loc.T(merge!));
            if (!String.IsNullOrEmpty(m.LandingOutcome)) facts.Add(loc.T("Landing") + ": " + loc.T(m.LandingOutcome!));
            if (!String.IsNullOrEmpty(m.BranchName)) facts.Add(loc.T("Branch") + ": " + m.BranchName);
            if (!String.IsNullOrEmpty(m.PrUrl)) facts.Add(loc.T("PR") + ": " + m.PrUrl);
            if (facts.Count > 0) rows.AddRange(Para(String.Join("   ", facts), theme.Muted, width, "    "));
            if (!String.IsNullOrEmpty(m.FailureReason)) rows.AddRange(Para(m.FailureReason!, theme.Error, width, "    "));
            return rows;
        }

        private static List<StyledText> TargetRow(TrackedWorkTargetSnapshot t, ArmadaTheme theme, LocalizationService loc, int width)
        {
            List<StyledText> rows = new List<StyledText>();
            bool failed = AskWorkLogic.IsFailedChild(t.Status);
            string status = TextCells.PadRight(StatusBadge.Label(t.Status, loc.T(t.Status)), 16);
            rows.Add(Fit(StyledText.From(status + " ", StatusBadge.Style(t.Status, theme))
                .Append(StyledText.From(!String.IsNullOrEmpty(t.VesselName) ? t.VesselName : !String.IsNullOrEmpty(t.VesselId) ? t.VesselId : t.Id, failed ? theme.Error : theme.Text)), width));
            List<string> facts = new List<string>();
            if (!String.IsNullOrEmpty(t.VoyageId)) facts.Add(loc.T("Voyage") + ": " + t.VoyageId);
            if (!String.IsNullOrEmpty(t.MissionId)) facts.Add(loc.T("Mission") + ": " + t.MissionId);
            if (facts.Count > 0) rows.AddRange(Para(String.Join("   ", facts), theme.Muted, width, "    "));
            if (!String.IsNullOrEmpty(t.Reason)) rows.AddRange(Para(t.Reason!, theme.Error, width, "    "));
            return rows;
        }

        internal static StyledText Fit(StyledText text, int width)
        {
            if (text.Width <= width) return text;
            List<StyledSpan> spans = new List<StyledSpan>();
            int used = 0;
            int budget = Math.Max(1, width - 3);
            foreach (StyledSpan span in text.Spans)
            {
                int w = TextCells.Width(span.Text);
                if (used + w <= budget)
                {
                    spans.Add(span);
                    used += w;
                    continue;
                }

                string clipped = TextCells.Clip(span.Text, budget - used);
                if (clipped.Length > 0) spans.Add(new StyledSpan(clipped, span.Style));
                spans.Add(new StyledSpan("...", span.Style));
                break;
            }

            return new StyledText(spans);
        }

        #endregion
    }
}
