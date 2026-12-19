namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Spectre.Console;
    using Voltaic.A2A;

    /// <summary>
    /// Terminal rendering of A2A cards and tasks for <c>armada a2a</c>.
    /// </summary>
    public static class A2ARendering
    {
        /// <summary>
        /// Write an Agent Card.
        /// </summary>
        /// <param name="card">Card.</param>
        /// <param name="etag">Its ETag, or null.</param>
        /// <exception cref="ArgumentNullException">When card is null.</exception>
        public static void WriteCard(AgentCard card, string? etag)
        {
            ArgumentNullException.ThrowIfNull(card);
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(card.Name) + "[/] " + Markup.Escape(card.Version ?? ""));
            if (!String.IsNullOrEmpty(card.Description)) AnsiConsole.MarkupLine(Markup.Escape(card.Description));
            foreach (AgentInterface face in card.SupportedInterfaces)
                AnsiConsole.MarkupLine("  " + Markup.Escape(face.ProtocolBinding + " " + face.Url));
            Table skills = new Table().AddColumn("Skill").AddColumn("Description");
            foreach (AgentSkill skill in card.Skills ?? new List<AgentSkill>()) skills.AddRow(Markup.Escape(skill.Name), Markup.Escape(skill.Description ?? ""));
            AnsiConsole.Write(skills);
            AnsiConsole.MarkupLine("Signed: " + (card.Signatures?.Count > 0 ? "yes" : "no") + (etag == null ? "" : "; ETag " + Markup.Escape(etag)));
        }

        /// <summary>
        /// Write one line of a task's progress.
        /// </summary>
        /// <param name="taskId">Task id.</param>
        /// <param name="state">State.</param>
        /// <param name="message">Its message, or null.</param>
        public static void WriteStatus(string taskId, TaskState state, Message? message)
        {
            string text = TextOf(message?.Parts);
            AnsiConsole.MarkupLine("[dim]" + Markup.Escape(taskId) + "[/] " + Markup.Escape(state.ToString()) + (text.Length == 0 ? "" : ": " + Markup.Escape(text)));
        }

        /// <summary>
        /// Write a task: its state and what it produced.
        /// </summary>
        /// <param name="task">Task.</param>
        /// <exception cref="ArgumentNullException">When task is null.</exception>
        public static void WriteTask(AgentTask task)
        {
            ArgumentNullException.ThrowIfNull(task);
            if (task.Status != null) WriteStatus(task.Id, task.Status.State, task.Status.Message);
            foreach (Artifact artifact in task.Artifacts ?? new List<Artifact>())
                AnsiConsole.WriteLine(TextOf(artifact.Parts));
            if (!String.IsNullOrEmpty(task.ContextId)) AnsiConsole.MarkupLine("[dim]context " + Markup.Escape(task.ContextId) + "[/]");
        }

        /// <summary>
        /// Write the command that answers an agent that asked for more input.
        /// </summary>
        /// <param name="agent">The agent, as the person named it.</param>
        /// <param name="taskId">Task id.</param>
        /// <param name="contextId">Context id, or null.</param>
        public static void WriteHowToAnswer(string agent, string taskId, string? contextId)
        {
            // Not through Spectre, which breaks a long line where a person would copy it.
            Console.WriteLine("It waits for your answer: armada a2a send \"" + agent + "\" \"<answer>\" --task " + taskId + (String.IsNullOrEmpty(contextId) ? "" : " --context " + contextId));
        }

        /// <summary>
        /// The text parts of a message or artifact, joined, with one line for each file.
        /// </summary>
        /// <param name="parts">Parts, or null.</param>
        /// <returns>Text.</returns>
        public static string TextOf(IEnumerable<Part>? parts)
        {
            if (parts == null) return "";
            return String.Join("\n", parts.Where(p => !String.IsNullOrEmpty(p.Text) || p.Raw != null)
                .Select(p => p.Raw == null ? p.Text : "[file " + (p.Filename ?? "without a name") + ", " + p.Raw.Length + " bytes]"));
        }
    }
}
