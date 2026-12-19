namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Arguments of a push into the repository that a vessel was registered from. When that is a checkout on the same
    /// machine, git refuses a push to the branch it has checked out. A push by Armada then asks git to move the
    /// checkout along, which git does only when nothing in it is modified.
    /// </summary>
    internal static class LocalRemotePush
    {
        internal const string ReceivePackOption = "--receive-pack=git -c receive.denyCurrentBranch=updateInstead receive-pack";

        internal static bool IsLocalPath(string? remoteUrl)
        {
            string url = (remoteUrl ?? String.Empty).Trim();
            if (url.Length == 0) return false;
            if (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase)) return true;
            if (url.Contains("://", StringComparison.Ordinal)) return false;
            if (url.Length > 2 && Char.IsAsciiLetter(url[0]) && url[1] == ':' && (url[2] == '\\' || url[2] == '/')) return true;

            // git reads host:path as ssh when no slash comes before the first colon.
            int colon = url.IndexOf(':');
            int slash = url.IndexOfAny(new[] { '/', '\\' });
            return colon < 0 || (slash >= 0 && slash < colon);
        }

        internal static string[] Arguments(string? remoteUrl, params string[] afterPush)
        {
            List<string> arguments = new List<string> { "push" };
            if (IsLocalPath(remoteUrl)) arguments.Add(ReceivePackOption);
            arguments.AddRange(afterPush);
            return arguments.ToArray();
        }
    }
}
