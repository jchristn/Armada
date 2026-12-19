namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What consult_employee returns: the consult as it stands, and what to do next.
    /// </summary>
    public class ConsultAnswer
    {
        /// <summary>
        /// The consult. AnswerText is set when its State is Answered.
        /// </summary>
        public Consult Consult { get; set; } = new Consult();

        /// <summary>
        /// What happened and what to do next.
        /// </summary>
        public string Message { get; set; } = String.Empty;
    }
}
