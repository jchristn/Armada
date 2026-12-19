namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The 2.0 tools that do what a removed MCP tool did. Immutable and safe to share between threads.
    /// </summary>
    internal sealed class ToolSuccessor
    {
        /// <summary>
        /// The removed tools that have a successor. A tool that is not here did its act for the last time in 1.x, or was
        /// already gone before 1.7.0. Where several 2.0 tools can do the act, each is named.
        /// </summary>
        internal static readonly IReadOnlyList<ToolSuccessor> All = new List<ToolSuccessor>
        {
            new ToolSuccessor("create_persona", false, "create_employee", "hire_employee"),
            new ToolSuccessor("get_persona", true, "get_employee"),
            new ToolSuccessor("update_persona", false, "update_employee", "retune_employee", "rollback_employee"),
            new ToolSuccessor("delete_persona", false, "retire_employee"),
            new ToolSuccessor("preview_persona_priorities", false, "preview_employee_priorities"),
            new ToolSuccessor("create_ask_thread", false, "create_conversation"),
            new ToolSuccessor("get_ask_thread", false, "get_conversation"),
            new ToolSuccessor("update_ask_thread", false, "update_conversation"),
            new ToolSuccessor("delete_ask_thread", false, "delete_conversation"),
            new ToolSuccessor("delete_ask_threads", false, "delete_conversation"),
            new ToolSuccessor("list_ask_threads", false, "enumerate"),
            new ToolSuccessor("list_ask_messages", false, "enumerate"),
            new ToolSuccessor("list_ask_tool_calls", false, "enumerate"),
            new ToolSuccessor("list_ask_proposals", false, "enumerate"),
            new ToolSuccessor("send_ask_message", false, "send_conversation_message"),
            new ToolSuccessor("cancel_ask_turn", false, "cancel_turn"),
            new ToolSuccessor("summarize_ask_thread", false, "summarize_conversation"),
            new ToolSuccessor("mark_ask_thread_read", false, "mark_conversation_read"),
            new ToolSuccessor("approve_ask_proposal", false, "approve_proposal", "answer_inbox_item"),
            new ToolSuccessor("reject_ask_proposal", false, "reject_proposal", "answer_inbox_item"),
            new ToolSuccessor("run_ask_quick_action", false, "run_conversation_action"),
            new ToolSuccessor("get_ask_work", false, "get_lineage"),
            new ToolSuccessor("list_ask_work", false, "enumerate"),
            new ToolSuccessor("list_ask_work_missions", false, "get_lineage"),
            new ToolSuccessor("list_ask_work_targets", false, "get_lineage"),
            new ToolSuccessor("stop_all", true, "freeze"),
            new ToolSuccessor("create_backlog_planning_session", false, "create_conversation"),
            new ToolSuccessor("get_backlog_planning_session", false, "get_conversation"),
            new ToolSuccessor("list_backlog_planning_session_messages", false, "enumerate"),
            new ToolSuccessor("dispatch_backlog_planning_session", false, "dispatch"),
            new ToolSuccessor("create_backlog_refinement_session", false, "create_conversation"),
            new ToolSuccessor("get_backlog_refinement_session", false, "get_conversation"),
            new ToolSuccessor("list_backlog_refinement_sessions", false, "enumerate"),
            new ToolSuccessor("list_backlog_refinement_session_messages", false, "enumerate"),
            new ToolSuccessor("send_backlog_refinement_message", false, "send_conversation_message"),
            new ToolSuccessor("summarize_backlog_refinement_session", false, "summarize_conversation"),
            new ToolSuccessor("apply_backlog_refinement_summary", false, "update_objective"),
            new ToolSuccessor("stop_backlog_refinement_session", false, "update_conversation"),
            new ToolSuccessor("list_backlog", false, "list_objectives"),
            new ToolSuccessor("create_backlog_item", false, "create_objective"),
            new ToolSuccessor("get_backlog_item", true, "get_objective"),
            new ToolSuccessor("update_backlog_item", false, "update_objective"),
            new ToolSuccessor("delete_backlog_item", true, "delete_objective"),
            new ToolSuccessor("reorder_backlog_items", true, "reorder_objectives"),
            new ToolSuccessor("send_signal", false, "send_message"),
            new ToolSuccessor("delete_signals", true, "delete_events")
        };

        /// <summary>The removed tool.</summary>
        internal string Removed { get; }

        /// <summary>True when every argument of the removed tool has the same name in the successor.</summary>
        internal bool KeepsArguments { get; }

        /// <summary>The 2.0 tools, the renamed one first.</summary>
        internal IReadOnlyList<string> Tools { get; }

        private ToolSuccessor(string removed, bool keepsArguments, params string[] tools)
        {
            Removed = removed;
            KeepsArguments = keepsArguments;
            Tools = tools;
        }

        /// <summary>
        /// The entry of a removed tool.
        /// </summary>
        /// <param name="removed">Name of the removed tool.</param>
        /// <returns>The entry, or null when the tool has no successor.</returns>
        internal static ToolSuccessor? Find(string removed)
        {
            return All.FirstOrDefault(s => String.Equals(s.Removed, removed, StringComparison.Ordinal));
        }
    }
}
