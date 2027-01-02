namespace Armada.Harbor
{
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Decides whether Harbor may quit: at once when no job is running, and only after the person agreed when jobs are
    /// running and would stop. Has no UI of its own; the app supplies the question and the way to quit. Use on the UI thread.
    /// </summary>
    public class HarborQuitPrompt
    {
        #region Private-Members

        private readonly Func<int> _CountJobs;
        private readonly Func<int, Task<bool>> _Ask;
        private readonly Action _Quit;
        private bool _Asking = false;
        private bool _Quitting = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="countJobs">Counts the jobs running now.</param>
        /// <param name="ask">Asks the person, given the number of jobs that would stop; true to quit.</param>
        /// <param name="quit">Ends the app without asking again.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public HarborQuitPrompt(Func<int> countJobs, Func<int, Task<bool>> ask, Action quit)
        {
            _CountJobs = countJobs ?? throw new ArgumentNullException(nameof(countJobs));
            _Ask = ask ?? throw new ArgumentNullException(nameof(ask));
            _Quit = quit ?? throw new ArgumentNullException(nameof(quit));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Quit, asking first when jobs are running. Does nothing while the question is already open.
        /// </summary>
        /// <returns>A task that completes when Harbor quits or the person chose to stay.</returns>
        public async Task RequestAsync()
        {
            if (_Asking || _Quitting) return;
            int jobs = _CountJobs();
            if (jobs > 0)
            {
                _Asking = true;
                try
                {
                    if (!await _Ask(jobs).ConfigureAwait(true)) return;
                }
                finally
                {
                    _Asking = false;
                }
            }

            _Quitting = true;
            _Quit();
        }

        /// <summary>
        /// Answer a shutdown that the platform asked for. When jobs are running it is held back and the person is asked; if
        /// they agree, Harbor quits then. A request known to be the end of the session is never held back.
        /// </summary>
        /// <param name="osShutdown">True when the request is known to be a system shutdown or a sign-out.</param>
        /// <returns>True when the shutdown may go on now.</returns>
        public bool AllowShutdown(bool osShutdown)
        {
            if (osShutdown || _Quitting) return true;
            if (!_Asking && _CountJobs() == 0) return true;
            _ = RequestAsync();
            return false;
        }

        #endregion
    }
}
