namespace Armada.Core.Database
{
    using System;

    /// <summary>
    /// One kind of 1.x session that migration 221 carries over as conversations (AG-3.17): its table, its message table and
    /// the column of a message that names the session.
    /// </summary>
    internal sealed class PlanningCarrySource
    {
        /// <summary>
        /// Table of the sessions.
        /// </summary>
        internal string Sessions { get; }

        /// <summary>
        /// Table of the messages.
        /// </summary>
        internal string Messages { get; }

        /// <summary>
        /// Column of a message that holds its session's id.
        /// </summary>
        internal string SessionColumn { get; }

        /// <summary>
        /// True when a session names the objective it refined.
        /// </summary>
        internal bool HasObjective { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sessions">Table of the sessions.</param>
        /// <param name="messages">Table of the messages.</param>
        /// <param name="sessionColumn">Column of a message that holds its session's id.</param>
        /// <param name="hasObjective">True when a session names an objective.</param>
        /// <exception cref="ArgumentNullException">A name is missing.</exception>
        internal PlanningCarrySource(string sessions, string messages, string sessionColumn, bool hasObjective)
        {
            Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            Messages = messages ?? throw new ArgumentNullException(nameof(messages));
            SessionColumn = sessionColumn ?? throw new ArgumentNullException(nameof(sessionColumn));
            HasObjective = hasObjective;
        }
    }
}
