namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// <see cref="AskFixtures"/> of an Admiral that has conversation folders: the folder routes and the conversation move,
    /// against the lists here. Starts with "Release" (open, holding "Docs") and "Later" (closed).
    /// </summary>
    public sealed class FolderFixtures
    {
        #region Public-Members

        /// <summary>
        /// The Ask routes and the conversations.
        /// </summary>
        public AskFixtures Ask { get; } = new AskFixtures();

        /// <summary>
        /// Folders.
        /// </summary>
        public List<ConversationFolder> Folders { get; } = new List<ConversationFolder>();

        /// <summary>
        /// Conversations per page of the conversation list.
        /// </summary>
        public int PageSize { get; set; } = 50;

        /// <summary>
        /// Answer every change of a folder and every move with this status instead, or null.
        /// </summary>
        public HttpStatusCode? Refuse { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build the folders, two conversations in "Release", one in "Docs", one in "Later" and two outside.
        /// </summary>
        public FolderFixtures()
        {
            Folders.Add(new ConversationFolder { Id = "cfl_rel", EmployeeId = "emp_1", Name = "Release", Position = 0 });
            Folders.Add(new ConversationFolder { Id = "cfl_docs", EmployeeId = "emp_1", Name = "Docs", ParentFolderId = "cfl_rel", Position = 0 });
            Folders.Add(new ConversationFolder { Id = "cfl_later", EmployeeId = "emp_1", Name = "Later", Position = 1, Collapsed = true });
            Add("ath_r1", "First cut", "cfl_rel", 0);
            Add("ath_r2", "Second cut", "cfl_rel", 1);
            Add("ath_d1", "Write docs", "cfl_docs", 0);
            Add("ath_l1", "Some day", "cfl_later", 0).UnreadCount = 3;
            Add("ath_u1", "Loose end", null, 0);
            Add("ath_u2", "Other end", null, 0);
            StubHttpHandler stub = Ask.Stub;
            stub.On("POST", "/api/v1/conversation-folders/enumerate", body => Ok(new EnumerationResult<ConversationFolder> { Objects = Counted(), TotalRecords = Folders.Count, MaxResults = 1000 }));
            stub.On("POST", "/api/v1/conversations/enumerate", Enumerate);
            stub.On("POST", "/api/v1/conversation-folders", Create);
            stub.On("POST", "/api/v1/conversations/move", Move);
            foreach (ConversationFolder folder in Folders.ToList()) Serve(folder.Id);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a conversation.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="title">Title.</param>
        /// <param name="folderId">Folder, or null.</param>
        /// <param name="position">Place in the folder.</param>
        /// <returns>The conversation.</returns>
        public Conversation Add(string id, string title, string? folderId, int position)
        {
            Conversation conversation = AskFixtures.Thread(id, title);
            conversation.EmployeeId = "emp_1";
            conversation.LastMessageUtc = DateTime.UtcNow.AddMinutes(-5 - Ask.Threads.Count);
            conversation.FolderId = folderId;
            conversation.FolderPosition = position;
            Ask.AddThread(conversation);
            return conversation;
        }

        /// <summary>
        /// Titles directly in a folder, in order.
        /// </summary>
        /// <param name="folderId">Folder, or null for those outside.</param>
        /// <returns>Ids, separated by spaces.</returns>
        public string Ids(string? folderId)
        {
            return String.Join(" ", Direct(folderId).Select(c => c.Id));
        }

        #endregion

        #region Private-Methods

        // What the TUI asks for on a first page; PageSize then stands in for it.
        private const int AskPageSize = 50;

        private List<Conversation> Direct(string? folderId)
        {
            List<Conversation> found = Ask.Threads.Where(c => c.FolderId == folderId).ToList();
            return folderId == null ? found : found.OrderBy(c => c.FolderPosition).ToList();
        }

        private List<ConversationFolder> Counted()
        {
            foreach (ConversationFolder folder in Folders)
            {
                List<string> branch = Branch(folder.Id);
                List<Conversation> all = Ask.Threads.Where(c => c.FolderId != null && branch.Contains(c.FolderId)).ToList();
                folder.ConversationCount = Direct(folder.Id).Count(c => !c.Archived);
                folder.TotalFolders = branch.Count - 1;
                folder.TotalConversations = all.Count(c => !c.Archived);
                folder.TotalArchived = all.Count(c => c.Archived);
                folder.TotalPinned = all.Count(c => c.Pinned);
                folder.TotalUnread = all.Sum(c => c.UnreadCount);
            }

            return Folders;
        }

        private List<string> Branch(string id)
        {
            return new List<string> { id }.Concat(Folders.Where(f => f.ParentFolderId == id).SelectMany(f => Branch(f.Id))).ToList();
        }

        private void Serve(string id)
        {
            Ask.Stub.On("PUT", "/api/v1/conversation-folders/" + id, body =>
            {
                if (Refuse.HasValue) return Refused();
                ConversationFolder folder = Folders.First(f => f.Id == id);
                ConversationFolderUpdateRequest patch = JsonHelper.Deserialize<ConversationFolderUpdateRequest>(body);
                if (!String.IsNullOrEmpty(patch.Name)) folder.Name = patch.Name;
                if (patch.Collapsed.HasValue) folder.Collapsed = patch.Collapsed.Value;
                if (patch.ParentFolderId != null) folder.ParentFolderId = patch.ParentFolderId.Length == 0 ? null : patch.ParentFolderId;
                if (patch.BeforeFolderId != null)
                {
                    List<ConversationFolder> level = Folders.Where(f => f.ParentFolderId == folder.ParentFolderId && f != folder).OrderBy(f => f.Position).ToList();
                    int at = level.FindIndex(f => f.Id == patch.BeforeFolderId);
                    level.Insert(at < 0 ? level.Count : at, folder);
                    for (int i = 0; i < level.Count; i++) level[i].Position = i;
                }

                return Ok(folder);
            });
            Ask.Stub.On("DELETE", "/api/v1/conversation-folders/" + id, body =>
            {
                if (Refuse.HasValue) return Refused();
                List<string> branch = Branch(id);
                int conversations = Ask.Threads.RemoveAll(c => c.FolderId != null && branch.Contains(c.FolderId));
                Folders.RemoveAll(f => branch.Contains(f.Id));
                return Ok(new ConversationFolderDeleteResult { Complete = true, DeletedFolders = branch.Count, DeletedConversations = conversations });
            });
        }

        private HttpResponseMessage Create(string body)
        {
            if (Refuse.HasValue) return Refused();
            ConversationFolderCreateRequest request = JsonHelper.Deserialize<ConversationFolderCreateRequest>(body);
            ConversationFolder folder = new ConversationFolder { Id = "cfl_new", EmployeeId = "emp_1", Name = request.Name ?? "", ParentFolderId = request.ParentFolderId, Position = -1 };
            Folders.Add(folder);
            Serve(folder.Id);
            return Ok(folder);
        }

        private HttpResponseMessage Move(string body)
        {
            if (Refuse.HasValue) return Refused();
            ConversationMoveRequest request = JsonHelper.Deserialize<ConversationMoveRequest>(body);
            List<Conversation> moved = request.ConversationIds.Select(id => Ask.Threads.First(c => c.Id == id)).ToList();
            foreach (Conversation conversation in moved) conversation.FolderId = request.FolderId;
            List<Conversation> items = Direct(request.FolderId).Where(c => !moved.Contains(c)).ToList();
            int at = request.BeforeConversationId == null ? 0 : items.FindIndex(c => c.Id == request.BeforeConversationId);
            items.InsertRange(at < 0 ? items.Count : at, moved);
            if (request.FolderId != null) for (int i = 0; i < items.Count; i++) items[i].FolderPosition = i;
            return Ok(new ConversationMoveResult { FolderId = request.FolderId, Moved = moved.Count });
        }

        private HttpResponseMessage Enumerate(string body)
        {
            ConversationEnumerateQuery query = JsonHelper.Deserialize<ConversationEnumerateQuery>(body);
            List<Conversation> found = query.Unfiled ? Direct(null) : query.FolderId != null ? Direct(query.FolderId) : Ask.Threads.ToList();
            if (!String.IsNullOrEmpty(query.Search)) found = found.Where(c => (c.Title ?? "").Contains(query.Search, StringComparison.OrdinalIgnoreCase)).ToList();
            int skip = query.Skip ?? 0;
            int size = query.MaxResults == AskPageSize ? PageSize : query.MaxResults ?? PageSize;
            return Ok(new EnumerationResult<Conversation> { Objects = found.Skip(skip).Take(size).ToList(), TotalRecords = found.Count, MaxResults = size, ContinuationToken = found.Count > skip + size ? "next" : null });
        }

        private HttpResponseMessage Refused()
        {
            return StubHttpHandler.Response(Refuse!.Value, "{\"Error\":\"Conflict\",\"Message\":\"The server says no.\"}");
        }

        private static HttpResponseMessage Ok(object value)
        {
            return StubHttpHandler.Response(HttpStatusCode.OK, ArmadaJson.Serialize(value));
        }

        #endregion
    }
}
