namespace Armada.Core.Models
{
    /// <summary>
    /// One authority asked for in a hire, and what the hire would get of it.
    /// </summary>
    public class HireAuthorityLine
    {
        /// <summary>
        /// What was asked.
        /// </summary>
        public AuthorityGrantRequest Asked { get; set; } = new AuthorityGrantRequest();

        /// <summary>
        /// What the new employee would hold, or null when nothing of it is given.
        /// </summary>
        public AuthorityItem? Granted { get; set; } = null;

        /// <summary>
        /// Whether what is given is narrower than what was asked.
        /// </summary>
        public bool Cut { get; set; } = false;

        /// <summary>
        /// Why it was cut or left out, or null when it is given as asked.
        /// </summary>
        public string? Why { get; set; } = null;
    }
}
