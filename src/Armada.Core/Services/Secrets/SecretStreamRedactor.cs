namespace Armada.Core.Services.Secrets
{
    using System;

    /// <summary>
    /// Removes delivered values from a text that arrives in pieces (AG-8.7). The end of a piece that could be the start of a value
    /// is held back until the next piece decides it, so a value split across two is found. Call <see cref="Flush"/> at the end.
    /// One stream each; not thread safe.
    /// </summary>
    public sealed class SecretStreamRedactor
    {
        #region Private-Members

        private string _Held = String.Empty;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take a piece.
        /// </summary>
        /// <param name="piece">Piece.</param>
        /// <returns>What can be passed on now, possibly empty.</returns>
        public string Push(string? piece)
        {
            if (String.IsNullOrEmpty(piece)) return String.Empty;
            DeliveredSecretSet set = DeliveredSecrets.Current;
            if (set.IsEmpty && _Held.Length == 0) return piece;

            // What is held back is the text as it came, so a value that goes on is seen whole. A value that begins before the held
            // part and reaches into it is held whole too: a longer form of it may still be coming.
            string text = _Held + piece;
            int cut = set.CutBefore(text, text.Length - set.HoldBack(text));
            _Held = text.Substring(cut);
            string ready = set.Redact(text.Substring(0, cut), out _);
            return ready;
        }

        /// <summary>
        /// The end of the stream.
        /// </summary>
        /// <returns>What was held back.</returns>
        public string Flush()
        {
            string rest = DeliveredSecrets.Redact(_Held, out _);
            _Held = String.Empty;
            return rest;
        }

        #endregion
    }
}
