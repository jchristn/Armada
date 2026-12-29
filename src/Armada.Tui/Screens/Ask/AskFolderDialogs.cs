namespace Armada.Tui.Screens.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Ask;
    using Armada.Tui.Ask.Folders;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The dialogs of conversation folders: make one, choose where something goes, and delete one. Use on the UI loop.
    /// </summary>
    public sealed class AskFolderDialogs
    {
        #region Private-Members

        private const string _NoFolder = "";
        private const string _NewFolder = "+";
        private readonly TuiContext _Context;
        private readonly AskController _Ask;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="ask">Ask session.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AskFolderDialogs(TuiContext context, AskController ask)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Ask = ask ?? throw new ArgumentNullException(nameof(ask));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why a drop is refused, in words.
        /// </summary>
        /// <param name="refused">Reason.</param>
        /// <returns>English text, or empty when the drop would only change nothing.</returns>
        public static string RefusalText(FolderDropRefusalEnum refused)
        {
            switch (refused)
            {
                case FolderDropRefusalEnum.OwnBranch: return "A folder cannot go into itself or into a folder inside it.";
                case FolderDropRefusalEnum.TooDeep: return "Folders go at most five levels deep.";
                case FolderDropRefusalEnum.OtherExecutive: return "These conversations are with another executive.";
                default: return "";
            }
        }

        /// <summary>
        /// Ask for a name and make a folder.
        /// </summary>
        /// <param name="parentId">Folder it goes into, or null for the top level.</param>
        /// <param name="employeeId">Executive of a folder at the top level, or null for the built-in one.</param>
        /// <param name="made">Runs with the new folder, or null.</param>
        /// <returns>The dialog.</returns>
        public FormDialog Create(string? parentId, string? employeeId, Action<ConversationFolder>? made = null)
        {
            string path = ConversationFolderLogic.FolderPath(_Ask.Folders.List.Folders, parentId);
            string? hint = path.Length > 0 ? path : _Ask.Executives.All.Count > 1 ? _Context.Loc.T("Executive") + ": " + _Ask.Executives.Label(employeeId) : null;
            EntityForm form = new EntityForm(_Context);
            InputField name = form.Text("Folder name", "", "", true, hint);
            name.MaxLength = ConversationFolder.MaxNameLength;
            ConversationFolder? folder = null;
            return EntityUi.ShowForm(_Context, parentId == null ? "New folder" : "New folder here", form, "Create", async ct =>
            {
                ConversationFolderCreateRequest request = new ConversationFolderCreateRequest { Name = name.Value.Trim(), ParentFolderId = parentId, EmployeeId = parentId == null ? employeeId : null };
                folder = await _Context.Client.ConversationFolders.CreateAsync(request, ct).ConfigureAwait(false);
                return folder == null ? "The folder could not be saved." : null;
            }, () =>
            {
                if (folder == null) return;
                _Ask.Folders.Added(folder);
                made?.Invoke(folder);
            });
        }

        /// <summary>
        /// Choose the folder a conversation or a folder goes into, from a list that filters while typing.
        /// </summary>
        /// <param name="item">What moves.</param>
        /// <param name="employeeId">Its executive, or null for the built-in one.</param>
        /// <returns>The picker.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public PickerModal<string> Move(FolderDragItem item, string? employeeId)
        {
            ArgumentNullException.ThrowIfNull(item);
            FolderList list = _Ask.Folders.List;
            List<SelectOption<string>> options = new List<SelectOption<string>>();
            FolderDropPlan outside = ConversationFolderLogic.PlanDrop(list, item, new FolderDropTarget(FolderDropTargetKindEnum.Unfiled));
            options.Add(new SelectOption<string>(_NoFolder, _Context.Loc.T("No folder")) { Enabled = outside.Move != null });
            foreach (FolderChoice choice in ConversationFolderLogic.FolderChoices(list, item).Where(c => c.Refused != FolderDropRefusalEnum.OtherExecutive && (employeeId == null || c.Folder.EmployeeId == employeeId)))
                options.Add(new SelectOption<string>(choice.Folder.Id, choice.Path, _Context.Loc.T(choice.Refused.HasValue ? RefusalText(choice.Refused.Value) : "")) { Enabled = !choice.Refused.HasValue });
            options.Add(new SelectOption<string>(_NewFolder, _Context.Loc.T("New folder")));
            PickerModal<string> picker = new PickerModal<string>("Move to folder...", options, _Context.Loc, _Context.Theme.Current);
            SelectOption<string>? first = options.FirstOrDefault(o => o.Enabled);
            if (first != null) picker.List.SelectValue(first.Value);
            _Context.Modals.Show(picker, result =>
            {
                if (!(result is SelectOption<string> chosen)) return;
                if (chosen.Value == _NewFolder) Create(null, employeeId, folder => Drop(item, new FolderDropTarget(FolderDropTargetKindEnum.Into, folder.Id)));
                else Drop(item, chosen.Value == _NoFolder ? new FolderDropTarget(FolderDropTargetKindEnum.Unfiled) : new FolderDropTarget(FolderDropTargetKindEnum.Into, chosen.Value));
            });
            return picker;
        }

        /// <summary>
        /// Move something and say where it went, or why it cannot go there.
        /// </summary>
        /// <param name="item">What moves.</param>
        /// <param name="target">Where.</param>
        /// <returns>True when it moves.</returns>
        public bool Drop(FolderDragItem item, FolderDropTarget target)
        {
            FolderDropPlan plan = ConversationFolderLogic.PlanDrop(_Ask.Folders.List, item, target);
            if (plan.Move == null)
            {
                string reason = RefusalText(plan.Refused ?? FolderDropRefusalEnum.Nothing);
                if (reason.Length > 0) _Context.Notifications.Toast(NotificationSeverityEnum.Warning, _Context.Loc.T(reason));
                return false;
            }

            string? into = plan.Move.Conversations != null ? plan.Move.Conversations.FolderId : plan.Move.Folder!.ParentFolderId;
            string path = ConversationFolderLogic.FolderPath(_Ask.Folders.List.Folders, into);
            string? from = item.FolderId != null
                ? ConversationFolderLogic.FindFolder(_Ask.Folders.List.Folders, item.FolderId)?.ParentFolderId
                : ConversationFolderLogic.FindConversation(_Ask.Folders.List, item.ConversationIds[0])?.FolderId;
            // Another place in the same folder is seen where it lands.
            bool stays = (from ?? "") == (into ?? "");
            _Ask.Folders.Move(plan.Move, stays ? null : () => _Context.Notifications.Toast(NotificationSeverityEnum.Success,
                path.Length > 0 ? _Context.Loc.T("Moved to {{path}}.", LocalizationArgs.Of("path", path)) : _Context.Loc.T("Taken out of the folder.")));
            return true;
        }

        /// <summary>
        /// Ask how to delete a folder, and do it.
        /// </summary>
        /// <param name="folder">Folder, with the totals of its branch.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="folder"/> is null.</exception>
        public FolderDeleteDialog Delete(ConversationFolder folder)
        {
            ArgumentNullException.ThrowIfNull(folder);
            ArmadaClient client = _Context.Client;
            FolderDeleteDialog dialog = new FolderDeleteDialog(folder,
                (keep, progress) => ConversationFolderLogic.DeleteWholeFolderAsync(() => client.ConversationFolders.DeleteAsync(folder.Id, keep), progress),
                (keep, result, error) => Deleted(folder, keep, result, error), _Context.Dispatcher, _Context.Loc, _Context.Theme.Current);
            _Context.Modals.Show(dialog);
            return dialog;
        }

        #endregion

        #region Private-Methods

        private void Deleted(ConversationFolder folder, bool keep, ConversationFolderDeleteResult? result, ArmadaApiException? error)
        {
            Conversation? open = _Ask.Conversation.Thread;
            bool openGone = !keep && open != null && ConversationFolderLogic.IsWithinFolder(_Ask.Folders.List.Folders, open.FolderId, folder.Id);
            _Ask.Folders.Reload();
            if (!keep) _Context.Status.RefreshInbox();
            if (error != null) _Context.ShowError("The folder could not be deleted.", error);
            if (!openGone) return;
            if (result?.Complete == true) _Ask.LeaveDeleted(open!.Id);
            // Reading it again shows whether it is among those that are left.
            else _Ask.LoadConversation(open!.Id, true);
        }

        #endregion
    }
}
