namespace Armada.Core.Authorization
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What one creating route or tool does with an idempotency key.
    /// </summary>
    public sealed class IdempotencyDeclaration
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="operation">A method with its route template, or a tool name.</param>
        /// <param name="mode">What it does with a key.</param>
        /// <param name="reason">Why it takes none, for <see cref="IdempotencyModeEnum.None"/>.</param>
        /// <exception cref="ArgumentNullException">The operation, or the reason it takes no key, is missing.</exception>
        public IdempotencyDeclaration(string operation, IdempotencyModeEnum mode, string? reason)
        {
            if (String.IsNullOrEmpty(operation)) throw new ArgumentNullException(nameof(operation));
            if (mode == IdempotencyModeEnum.None && String.IsNullOrEmpty(reason)) throw new ArgumentNullException(nameof(reason));
            Operation = operation;
            Mode = mode;
            Reason = reason;
        }

        /// <summary>A method with its route template, or a tool name.</summary>
        public string Operation { get; }

        /// <summary>What it does with a key.</summary>
        public IdempotencyModeEnum Mode { get; }

        /// <summary>Why it takes no key, or null.</summary>
        public string? Reason { get; }

        /// <summary>Whether it takes a key.</summary>
        public bool TakesKey
        {
            get { return Mode != IdempotencyModeEnum.None; }
        }
    }
}
