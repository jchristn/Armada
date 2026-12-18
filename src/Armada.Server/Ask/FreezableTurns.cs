namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The turns a freeze holds: queued ones wait and, with cancel, running ones stop.
    /// </summary>
    public sealed class FreezableTurns : IFreezableWork
    {
        private const int _MaxTurns = 10000;

        /// <inheritdoc />
        public FreezableWorkKindEnum Kind => FreezableWorkKindEnum.Turn;

        private readonly DatabaseDriver _Database;
        private readonly AskTurnCoordinator _Turns;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="turns">Coordinator that runs the turns.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FreezableTurns(DatabaseDriver database, AskTurnCoordinator turns)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
        }

        /// <inheritdoc />
        public async Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reach);
            List<Turn> turns = await _Database.Turns.EnumerateByStateAsync(TurnStateEnum.Running, _MaxTurns, token).ConfigureAwait(false);
            turns.AddRange(await _Database.Turns.EnumerateByStateAsync(TurnStateEnum.Queued, _MaxTurns, token).ConfigureAwait(false));
            List<FreezableWorkItem> items = new List<FreezableWorkItem>();
            foreach (Turn turn in turns.Where(t => reach.Holds(t.TenantId, t.EmployeeId, t.LineageId)))
            {
                // Never the conversation's title: it is the first message of what may be a private conversation.
                Employee? employee = String.IsNullOrEmpty(turn.EmployeeId) ? null : await _Database.Employees.ReadAsync(turn.EmployeeId, token).ConfigureAwait(false);
                items.Add(new FreezableWorkItem
                {
                    Kind = Kind, Id = turn.Id, Title = employee == null ? turn.Kind.ToString() : employee.Name + ": " + turn.Kind, Status = turn.State.ToString(), Running = turn.State == TurnStateEnum.Running,
                    EmployeeId = turn.EmployeeId, LineageId = turn.LineageId
                });
            }
            return items;
        }

        /// <inheritdoc />
        public async Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(freeze);
            Turn? turn = await _Database.Turns.ReadAsync(item.Id, token).ConfigureAwait(false);
            if (turn != null) await _Turns.StopAsync(turn, "Stopped by freeze " + freeze.Id + ".", token).ConfigureAwait(false);
        }
    }
}
