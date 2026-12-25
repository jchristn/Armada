namespace Test.Shared.Suites.Harbor
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// The one headless Avalonia platform of the test process. Avalonia binds its dispatcher to the thread that sets it
    /// up, and it is set up once per process, so every Harbor UI case of every suite runs its checks on this thread.
    /// </summary>
    internal static class HarborHeadlessPlatform
    {
        private static readonly BlockingCollection<Action> _Work = new BlockingCollection<Action>();
        private static readonly object _Lock = new object();
        private static Thread? _Platform = null;

        /// <summary>
        /// Run the checks on the platform thread and wait for them (two minutes at most).
        /// </summary>
        /// <param name="check">The checks.</param>
        /// <returns>A completed task, or an <see cref="AssertionException"/> when the checks failed or did not finish.</returns>
        /// <exception cref="ArgumentNullException">The checks are null.</exception>
        public static Task RunAsync(Action check)
        {
            if (check == null) throw new ArgumentNullException(nameof(check));
            Exception? failure = null;
            string step = "queued";
            using (ManualResetEventSlim done = new ManualResetEventSlim(false))
            {
                _Work.Add(() =>
                {
                    try
                    {
                        step = "checks";
                        check();
                        step = "done";
                    }
                    catch (Exception ex)
                    {
                        failure = ex;
                    }
                    finally
                    {
                        done.Set();
                    }
                });
                Start();
                if (!done.Wait(TimeSpan.FromMinutes(2))) throw new AssertionException("the Harbor UI test did not finish; last step: " + step);
            }

            if (failure != null) throw new AssertionException("the Harbor UI test failed in " + step + ": " + failure);
            return Task.CompletedTask;
        }

        private static void Start()
        {
            lock (_Lock)
            {
                if (_Platform != null) return;
                _Platform = new Thread(() =>
                {
                    try
                    {
                        HarborTextTestApp.BuildAvaloniaApp().SetupWithoutStarting();
                    }
                    catch (Exception ex)
                    {
                        _Work.Add(() => throw new InvalidOperationException("Avalonia setup failed", ex));
                    }

                    foreach (Action work in _Work.GetConsumingEnumerable()) work();
                });
                _Platform.IsBackground = true;
                _Platform.Start();
            }
        }
    }
}
