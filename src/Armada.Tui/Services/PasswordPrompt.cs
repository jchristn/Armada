namespace Armada.Tui.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Asks the signed-in person for the password when the Admiral wants fresh proof that they are present. The client sends
    /// the refused request again afterward, so the screen that made it notices nothing.
    /// </summary>
    public sealed class PasswordPrompt
    {
        private readonly TuiContext _Context;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when the context is null.</exception>
        public PasswordPrompt(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Show the prompt over whatever is open.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The password, or null when the person closed the prompt.</returns>
        public Task<string?> AskAsync(CancellationToken token)
        {
            TaskCompletionSource<string?> answer = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            CancellationTokenRegistration cancelled = token.Register(() => answer.TrySetCanceled(token));
            _ = answer.Task.ContinueWith(_ => cancelled.Dispose(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            _Context.Dispatcher.Post(() =>
            {
                FormView form = new FormView();
                InputField password = form.AddField("Current password", new InputField());
                password.Masked = true;
                form.MarkClean();
                form.Scope.FocusFirst();
                FormModal modal = new FormModal("Enter your password again", form, _Context, "Continue")
                {
                    SubmitOnEnter = true,
                    Intro = _Context.Loc.T("This needs proof that you are present. You are asked again after 15 minutes without such an act."),
                    Submit = () => String.IsNullOrEmpty(password.Value) ? _Context.Loc.T("Enter your password.") : null
                };
                _Context.Modals.Show(modal, result => answer.TrySetResult(result is bool ok && ok ? password.Value : null));
            });
            return answer.Task;
        }
    }
}
