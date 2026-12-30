namespace Armada.Core.Models
{
    /// <summary>
    /// What get_secret answers: the value, or where the run already has it. It goes to the run that asked and is stored nowhere.
    /// </summary>
    public class FetchedSecret
    {
        #region Public-Members

        /// <summary>
        /// The secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// The value, or null when only a Harbor holds it and the run has it in <see cref="VariableName"/>.
        /// </summary>
        public string? Value { get; set; } = null;

        /// <summary>
        /// The environment variable of the run that holds the value, or the path of its file. Null when <see cref="Value"/> is set.
        /// </summary>
        public string? VariableName { get; set; } = null;

        /// <summary>
        /// How to use it.
        /// </summary>
        public string Message { get; set; } = "";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The answer as the text the run reads. The value stands last and exactly as it is: in JSON its characters would be
        /// escaped, and a model that copies the escapes uses a wrong password.
        /// </summary>
        /// <returns>The text.</returns>
        public string ToAnswer()
        {
            return "Secret " + Name + " (" + SecretId + "). " + Message + (Value == null ? "" : " The value is everything after this line:\n" + Value);
        }

        /// <summary>
        /// Never the value, so that a log line cannot hold it.
        /// </summary>
        /// <returns>The name.</returns>
        public override string ToString()
        {
            return "secret " + Name;
        }

        #endregion
    }
}
