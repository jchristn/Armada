namespace Test.Shared.Infrastructure
{
    using System;
    using System.Text.RegularExpressions;

    /// <summary>
    /// One entry of a kustomization's <c>patches:</c> list, as read by <c>Services.KubernetesManifests</c>: the target
    /// name (a regular expression in Kustomize) and the patch text (inline, or the file it names).
    /// </summary>
    public sealed class KustomizePatch
    {
        /// <summary>
        /// Target name pattern, or empty when the patch names no target.
        /// </summary>
        public string TargetName { get; }

        /// <summary>
        /// Patch text.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="targetName">Target name pattern.</param>
        /// <param name="text">Patch text.</param>
        /// <exception cref="ArgumentNullException">When an argument is null.</exception>
        public KustomizePatch(string targetName, string text)
        {
            TargetName = targetName ?? throw new ArgumentNullException(nameof(targetName));
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        /// <summary>
        /// Whether this patch applies to a resource named <paramref name="name"/>. A patch without a target name is
        /// treated as applying to everything.
        /// </summary>
        /// <param name="name">Resource name.</param>
        /// <returns>True when the target pattern matches the whole name.</returns>
        public bool Targets(string name)
        {
            if (TargetName.Length == 0) return true;
            return Regex.IsMatch(name, "^(?:" + TargetName + ")$");
        }
    }
}
