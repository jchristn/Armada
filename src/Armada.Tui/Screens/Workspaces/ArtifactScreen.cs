namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One artifact (<c>/artifacts/{id}</c>): its content as text, where it came from and what it is attached to, saving it to a
    /// file and deleting it. Not thread-safe.
    /// </summary>
    public class ArtifactScreen : EntityDetailScreen<Artifact>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Artifact"; }
        }

        /// <summary>
        /// The content.
        /// </summary>
        public OpsDocumentView Content { get; } = new OpsDocumentView();

        /// <summary>
        /// Where it came from.
        /// </summary>
        public LinkDetailView Details { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private readonly ArtifactDialogs _Dialogs;
        private byte[]? _Content = null;
        private string? _Error = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public ArtifactScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new ArtifactDialogs(context);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<Artifact?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Artifacts.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(Artifact entity, CancellationToken token)
        {
            // The bytes of an artifact never change, so they are read once.
            if (_Content != null || ArtifactWords.NotShown(entity) != null) return;
            try
            {
                _Content = await Context.Client.Artifacts.DownloadAsync(entity.Id, token).ConfigureAwait(false);
                _Error = null;
            }
            catch (ArmadaApiException ex)
            {
                _Error = ex.Message;
            }
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("save", "Save to a File", () => _Dialogs.Save(Entity!), () => Entity != null, "s");
            AddAction("copy", "Copy Content", () => Context.Clipboard.Copy(System.Text.Encoding.UTF8.GetString(_Content!), "Content"), () => _Content != null, "y");
            AddAction("mission", "Open Mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(Entity!.MissionId!)), () => !String.IsNullOrEmpty(Entity?.MissionId), "m");
            AddAction("delete", "Delete", () => _Dialogs.Delete(Entity!, () => Context.Navigate(TabLinks.ArtifactsPath)), () => Entity != null && _Dialogs.CanDelete(Entity), "delete");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Content.Builder = BuildContent;
            Details.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("content", "Content", Content);
            AddPanel("details", "Details", Details);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(Artifact entity)
        {
            return ArtifactWords.Printable(entity.Name);
        }

        /// <inheritdoc />
        protected override void Populate(Artifact artifact)
        {
            Content.Invalidate();
            Details.Reset();
            string? employee = artifact.EmployeeId;
            Details.Row("Name", ArtifactWords.Printable(artifact.Name));
            Details.Link("Made by", Context.Names.Employee(employee) ?? T(ArtifactWords.Origin(artifact.Origin)), String.IsNullOrEmpty(employee) ? null : () => Context.Navigate("/employees/" + Uri.EscapeDataString(employee)));
            if (!String.IsNullOrEmpty(artifact.MissionId)) Details.Link("Mission", artifact.MissionId, () => Context.Navigate("/missions/" + Uri.EscapeDataString(artifact.MissionId)));
            if (!String.IsNullOrEmpty(artifact.LineageId)) Details.Link("Lineage", artifact.LineageId, () => Context.Navigate("/lineages/" + Uri.EscapeDataString(artifact.LineageId)));
            Details.Row("Type", artifact.MediaType);
            Details.Row("Size", EntityUi.Bytes(artifact.SizeBytes));
            Details.Row("Created", EntityUi.Date(Context, artifact.CreatedUtc));
            Details.Row("Kept until", artifact.ExpiresUtc.HasValue ? EntityUi.Date(Context, artifact.ExpiresUtc) : T("Somebody deletes it"));
            Details.Row("Checksum (SHA-256)", artifact.Sha256, t => t.Code);
            Details.Row("ID", artifact.Id, t => t.Code);
            if (artifact.Attachments == null || artifact.Attachments.Count == 0) return;
            Details.Section("Attached to");
            foreach (ArtifactAttachment attachment in artifact.Attachments)
            {
                string target = attachment.TargetId;
                Details.Link(T(Kind(attachment.Kind)), target, attachment.Kind == ArtifactAttachmentKindEnum.Mission ? () => Context.Navigate("/missions/" + Uri.EscapeDataString(target)) : null);
            }
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// What an artifact is attached to, in English words.
        /// </summary>
        internal static string Kind(ArtifactAttachmentKindEnum kind)
        {
            return kind == ArtifactAttachmentKindEnum.A2AFilePart ? "A file of an outside task" : kind.ToString();
        }

        private OpsDocument BuildContent(OpsDocument doc)
        {
            Artifact? artifact = Entity;
            if (artifact == null) return doc;
            doc.Text(ArtifactWords.Line(Context, artifact), doc.Theme.Muted);
            if (artifact.WrittenByAgent) doc.Note("An agent wrote this. Check it before you act on it.");
            doc.Blank();
            string? why = ArtifactWords.NotShown(artifact);
            if (why != null) return doc.Note(why, doc.Theme.Warning);
            if (_Content != null) return ArtifactWords.Build(doc, artifact, _Content);
            doc.Note("The content could not be read.", doc.Theme.Error);
            return doc.Text(_Error, doc.Theme.Error);
        }

        #endregion
    }
}
