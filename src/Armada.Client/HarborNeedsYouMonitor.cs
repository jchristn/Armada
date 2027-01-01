namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// What waits for the person signed in to the Harbor app (AG-5.27): the count of Needs You items for the tray, and a notice
    /// for each new item of the first tier that the person's delivery preferences push. An item held by quiet hours is
    /// told when they end, if it still waits. Not thread-safe: call it from one thread.
    /// </summary>
    public sealed class HarborNeedsYouMonitor
    {
        #region Public-Members

        /// <summary>
        /// The dashboard's Needs You page.
        /// </summary>
        public const string Page = "/inbox";

        /// <summary>
        /// Raised after a read that changed the count.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Items that wait, or null while nobody is signed in or the Admiral has not answered yet.
        /// </summary>
        public int? Count { get; private set; } = null;

        /// <summary>
        /// The dashboard page of what waits: the item when there is one (a question at its card), else the Needs You page.
        /// </summary>
        public string Href { get; private set; } = Page;

        /// <summary>
        /// Words a notice in the app's language (titles by their catalog key), or null for English.
        /// </summary>
        public Armada.Client.Localization.ITextLocalizer? Localizer { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _ManyWait = "{{count}} decisions wait for you";

        private readonly Func<ArmadaClient?> _Client;
        private readonly TimeProvider _Time;
        private readonly HashSet<string> _Told = new HashSet<string>(StringComparer.Ordinal);
        private bool _Reading = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="client">A client with the signed-in person's session, or null when nobody is signed in.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">client is null.</exception>
        public HarborNeedsYouMonitor(Func<ArmadaClient?> client, TimeProvider? time = null)
        {
            _Client = client ?? throw new ArgumentNullException(nameof(client));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read what waits now. An Admiral that does not answer leaves the last count in place.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The notice to show, or null.</returns>
        public async Task<HarborNotice?> RefreshAsync(CancellationToken token = default)
        {
            if (_Reading) return null;
            _Reading = true;
            try
            {
                using (ArmadaClient? client = _Client())
                {
                    if (client == null)
                    {
                        _Told.Clear();
                        Show(null, Page);
                        return null;
                    }

                    List<InboxItem> items = await client.Inbox.GetAsync(token).ConfigureAwait(true) ?? new List<InboxItem>();
                    List<InboxItem> fresh = items.Where(i => i.Tier == InboxTierEnum.Decision && !_Told.Contains(KeyOf(i))).ToList();
                    if (fresh.Count > 0)
                    {
                        DeliveryPreferences preferences = await client.Inbox.GetPreferencesAsync(token).ConfigureAwait(true) ?? new DeliveryPreferences();
                        DateTime now = _Time.GetUtcNow().UtcDateTime;
                        fresh = fresh.Where(i => DeliveryPreferenceService.Decide(preferences, i.Kind, now).Push).ToList();
                    }

                    _Told.IntersectWith(items.Select(KeyOf));
                    _Told.UnionWith(fresh.Select(KeyOf));
                    Show(items.Count, items.Count == 1 ? HrefOf(items[0]) : Page);
                    return NoticeOf(fresh);
                }
            }
            catch (ArmadaApiException)
            {
                // A session that ended is forgotten by its owner, and the next read finds nobody signed in.
                return null;
            }
            finally
            {
                _Reading = false;
            }
        }

        #endregion

        #region Private-Methods

        private HarborNotice? NoticeOf(List<InboxItem> fresh)
        {
            Armada.Client.Localization.ITextLocalizer? loc = Localizer;
            if (fresh.Count == 0) return null;
            if (fresh.Count == 1) return new HarborNotice { Title = Armada.Client.Localization.ServerWords.Title(loc, fresh[0]), Body = Armada.Client.Localization.ServerWords.Detail(loc, fresh[0]), Href = HrefOf(fresh[0]) };
            Dictionary<string, object?> args = new Dictionary<string, object?> { { "count", fresh.Count } };
            return new HarborNotice
            {
                Title = loc != null ? loc.T(_ManyWait, args) : fresh.Count.ToString(CultureInfo.InvariantCulture) + " decisions wait for you",
                Body = String.Join("\n", fresh.Take(3).Select(i => Armada.Client.Localization.ServerWords.Title(loc, i))),
                Href = Page
            };
        }

        private static string HrefOf(InboxItem item)
        {
            if (!item.Href.StartsWith('/')) return Page;
            // The same link as inboxItemHref of the dashboard: a question opens at its card in the conversation.
            return item.Kind == InboxItemKinds.Question && !String.IsNullOrEmpty(item.EntityId)
                ? item.Href + "?question=" + Uri.EscapeDataString(item.EntityId)
                : item.Href;
        }

        private static string KeyOf(InboxItem item)
        {
            return item.Kind + " " + item.Id;
        }

        private void Show(int? count, string href)
        {
            bool changed = Count != count;
            Count = count;
            Href = href;
            if (changed) Changed?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }
}
