namespace Armada.Core.Services.Publishing.GitHub
{
    using System.Net;

    /// <summary>
    /// What one call to GitHub brought.
    /// </summary>
    internal sealed class GitHubReply<T> where T : class
    {
        // Null when no answer came back, so a write may or may not have happened.
        internal HttpStatusCode? Status { get; set; } = null;

        internal T? Value { get; set; } = null;

        internal string Message { get; set; } = "";

        internal bool Success => Status.HasValue && (int)Status.Value >= 200 && (int)Status.Value < 300;

        internal bool NotFound => Status == HttpStatusCode.NotFound;

        // A server error can come after the write was made.
        internal bool Uncertain => !Status.HasValue || (int)Status.Value >= 500;
    }
}
