namespace Armada.Tui.Screens.Build
{
    /// <summary>
    /// Partial captain update that returns a captain to the host default login. The server treats a present, empty
    /// <c>LoginId</c> as "unbind" and keeps every field the body omits; the typed <c>Captain</c> body cannot carry it
    /// because a null <c>LoginId</c> is omitted from the JSON and means "keep".
    /// </summary>
    public class CaptainLoginClearRequest
    {
        #region Public-Members

        /// <summary>
        /// Always empty: unbind the login.
        /// </summary>
        public string LoginId { get; set; } = "";

        #endregion
    }
}
