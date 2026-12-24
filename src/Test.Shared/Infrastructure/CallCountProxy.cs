namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Reflection;
    using System.Runtime.ExceptionServices;

    /// <summary>
    /// Forwards every call of an interface to its target and counts the calls by interface and method name, so a test can
    /// tell a page that reads once from one that reads once for each row.
    /// </summary>
    public class CallCountProxy : DispatchProxy
    {
        private object _Target = null!;
        private string _Prefix = "";
        private ConcurrentDictionary<string, int> _Counts = null!;

        /// <summary>
        /// Wrap a target.
        /// </summary>
        /// <typeparam name="T">Interface.</typeparam>
        /// <param name="target">Target.</param>
        /// <param name="counts">Counts by "Interface.Method".</param>
        /// <returns>The counting proxy.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static T Wrap<T>(T target, ConcurrentDictionary<string, int> counts) where T : class
        {
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(counts);
            T proxy = Create<T, CallCountProxy>();
            CallCountProxy state = (CallCountProxy)(object)proxy;
            state._Target = target;
            state._Prefix = typeof(T).Name + ".";
            state._Counts = counts;
            return proxy;
        }

        /// <inheritdoc />
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            ArgumentNullException.ThrowIfNull(targetMethod);
            _Counts.AddOrUpdate(_Prefix + targetMethod.Name, 1, (_, n) => n + 1);
            try
            {
                return targetMethod.Invoke(_Target, args);
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }
    }
}
