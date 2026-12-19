namespace Armada.Tui.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Which parts of Insights have numbers yet. A tab about something this Admiral never did, such as A2A or publishing, stays
    /// hidden until there is something to show. Read once for each connection, when Insights is first opened.
    /// </summary>
    public class InsightPresence
    {
        #region Public-Members

        /// <summary>
        /// Raised on the UI loop when the answer arrived.
        /// </summary>
        public event Action? Changed;

        #endregion

        #region Private-Members

        private static readonly Dictionary<InsightViewEnum, string> _Asked = new Dictionary<InsightViewEnum, string>
        {
            [InsightViewEnum.Feedback] = "by_disposition", [InsightViewEnum.Guards] = "by_guard", [InsightViewEnum.Wakes] = "by_outcome", [InsightViewEnum.A2a] = "by_state", [InsightViewEnum.Publishing] = "trend"
        };

        private readonly TuiContext _Context;
        private HashSet<InsightViewEnum> _Empty = new HashSet<InsightViewEnum>(_Asked.Keys);
        private ArmadaClient? _From = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <exception cref="ArgumentNullException">Thrown when the context is null.</exception>
        public InsightPresence(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a view has no numbers in the last ninety days, or is not known to have any yet.
        /// </summary>
        /// <param name="view">View.</param>
        /// <returns>True when its tab can be left out.</returns>
        public bool IsEmpty(InsightViewEnum view)
        {
            return _Empty.Contains(view);
        }

        /// <summary>
        /// Ask the Admiral, unless this connection answered already.
        /// </summary>
        public void Read()
        {
            ArmadaClient client = _Context.Client;
            if (ReferenceEquals(_From, client) || !_Context.Session.IsSignedIn) return;
            _From = client;
            _ = Task.Run(async () =>
            {
                HashSet<InsightViewEnum> empty = new HashSet<InsightViewEnum>();
                foreach (KeyValuePair<InsightViewEnum, string> asked in _Asked)
                {
                    try
                    {
                        InsightsReport? report = await client.Insights.GetAsync(asked.Key, new InsightsQuery { Range = "90d", Table = asked.Value, Limit = 1 }).ConfigureAwait(false);
                        if (report != null && !report.Values.Values.Any(v => v.Numerator > 0 || v.Denominator > 0)) empty.Add(asked.Key);
                    }
                    catch (ArmadaApiException)
                    {
                        // The tab itself says what went wrong.
                    }
                }

                _Context.Dispatcher.Post(() =>
                {
                    if (!ReferenceEquals(_From, client)) return;
                    _Empty = empty;
                    Changed?.Invoke();
                });
            });
        }

        #endregion
    }
}
