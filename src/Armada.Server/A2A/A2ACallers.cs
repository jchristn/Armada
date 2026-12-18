namespace Armada.Server.A2A
{
    using System;
    using System.Runtime.CompilerServices;
    using Voltaic.A2A;
    using Voltaic.Core;

    /// <summary>
    /// Ties the caller Voltaic carries through a request (an <see cref="AuthenticationResult"/>) to the Admiral's caller, so that
    /// the task store and the handlers act for the one who asked. The tie lives as long as the result does. Thread safe.
    /// </summary>
    internal sealed class A2ACallers
    {
        private readonly ConditionalWeakTable<AuthenticationResult, A2ACaller> _Callers = new ConditionalWeakTable<AuthenticationResult, A2ACaller>();

        internal AuthenticationResult Register(A2ACaller caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            AuthenticationResult result = new AuthenticationResult { IsAuthenticated = true, Principal = caller.Principal };
            _Callers.AddOrUpdate(result, caller);
            return result;
        }

        internal A2ACaller? Of(A2ACallContext? call)
        {
            AuthenticationResult? result = call?.Caller;
            if (result == null) return null;
            return _Callers.TryGetValue(result, out A2ACaller? caller) ? caller : null;
        }
    }
}
