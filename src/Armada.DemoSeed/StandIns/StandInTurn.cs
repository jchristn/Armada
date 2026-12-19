namespace Armada.DemoSeed.StandIns
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// Plays one turn of a conversation, or one wake of a standing order.
    /// </summary>
    public sealed class StandInTurn
    {
        private readonly string _Prompt;
        private readonly StandInTools _Tools;
        private readonly StandInVoice _Voice;

        /// <summary>
        /// Create the player.
        /// </summary>
        /// <param name="prompt">Prompt.</param>
        /// <param name="tools">Tools.</param>
        /// <param name="voice">Voice.</param>
        public StandInTurn(string prompt, StandInTools tools, StandInVoice voice)
        {
            _Prompt = prompt ?? throw new ArgumentNullException(nameof(prompt));
            _Tools = tools ?? throw new ArgumentNullException(nameof(tools));
            _Voice = voice ?? throw new ArgumentNullException(nameof(voice));
        }

        /// <summary>
        /// Play the turn.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task PlayAsync()
        {
            await Task.Delay(1200).ConfigureAwait(false);
            _Voice.Say("Noted.");
        }
    }
}
