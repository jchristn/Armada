namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What the parts of the history share: who is who, what they work on, and when now is.
    /// </summary>
    public sealed class DemoStory
    {
        /// <summary>
        /// Name of the executive.
        /// </summary>
        public const string Executive = "VP of Product";

        /// <summary>
        /// Days of history.
        /// </summary>
        public const int Days = 42;

        /// <summary>
        /// Rows.
        /// </summary>
        public DemoRows Rows => _Rows ?? throw new InvalidOperationException("This part of the history runs before the rows.");

        /// <summary>
        /// Now.
        /// </summary>
        public DateTime Now { get; }

        /// <summary>
        /// People.
        /// </summary>
        public DemoPeople People { get; }

        /// <summary>
        /// Employees by name.
        /// </summary>
        public Dictionary<string, Employee> Employees { get; } = new Dictionary<string, Employee>(StringComparer.Ordinal);

        /// <summary>
        /// Vessels by name.
        /// </summary>
        public Dictionary<string, Vessel> Vessels { get; } = new Dictionary<string, Vessel>(StringComparer.Ordinal);

        /// <summary>
        /// Captains by name.
        /// </summary>
        public Dictionary<string, Captain> Captains { get; } = new Dictionary<string, Captain>(StringComparer.Ordinal);

        /// <summary>
        /// Standing orders by title.
        /// </summary>
        public Dictionary<string, StandingOrder> Orders { get; } = new Dictionary<string, StandingOrder>(StringComparer.Ordinal);

        /// <summary>
        /// Secrets by name.
        /// </summary>
        public Dictionary<string, Secret> Secrets { get; } = new Dictionary<string, Secret>(StringComparer.Ordinal);

        /// <summary>
        /// Who does the new work.
        /// </summary>
        public DemoCaptainsEnum Work { get; }

        private readonly DemoRows? _Rows;
        private int _Number = 0;

        /// <summary>
        /// Create the story.
        /// </summary>
        /// <param name="rows">Rows, or null while the parts that use services run.</param>
        /// <param name="people">People.</param>
        /// <param name="work">Who does the new work.</param>
        /// <param name="now">Now.</param>
        public DemoStory(DemoRows? rows, DemoPeople people, DemoCaptainsEnum work, DateTime now)
        {
            _Rows = rows;
            People = people ?? throw new ArgumentNullException(nameof(people));
            Work = work;
            Now = now;
        }

        /// <summary>
        /// A time in the past.
        /// </summary>
        /// <param name="days">Days ago.</param>
        /// <param name="hours">Hours ago, added to the days.</param>
        /// <param name="minutes">Minutes ago, added to both.</param>
        /// <returns>The time.</returns>
        public DateTime Ago(double days, double hours = 0, double minutes = 0)
        {
            return Now.AddDays(-days).AddHours(-hours).AddMinutes(-minutes);
        }

        /// <summary>
        /// A new id.
        /// </summary>
        /// <param name="prefix">Prefix of the kind of record.</param>
        /// <returns>The id.</returns>
        public string Id(string prefix)
        {
            return prefix + "demo" + (++_Number).ToString("D6", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Id of an employee.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The id.</returns>
        public string IdOf(string name)
        {
            return Employees[name].Id;
        }

        /// <summary>
        /// The attribution of something an employee did.
        /// </summary>
        /// <param name="name">Employee.</param>
        /// <param name="duty">Duty it did.</param>
        /// <param name="lineageId">Lineage.</param>
        /// <param name="trigger">What started the work.</param>
        /// <returns>The columns.</returns>
        public Row By(string name, DutyEnum duty, string? lineageId, WorkTriggerKindEnum trigger = WorkTriggerKindEnum.Person)
        {
            Employee employee = Employees[name];
            return new Row
            {
                ["employee_id"] = employee.Id, ["employee_name"] = name, ["revision_id"] = employee.CurrentRevisionId, ["executive_id"] = IdOf(Executive),
                ["lineage_id"] = lineageId, ["duty"] = duty, ["trigger_kind"] = trigger, ["user_id"] = People.OwnerId
            };
        }
    }
}
