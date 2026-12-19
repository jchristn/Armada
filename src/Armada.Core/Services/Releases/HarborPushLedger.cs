namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;

    /// <summary>
    /// The pushes a Harbor began, in a file on its own disk (AG-8.22). A push is written down before it begins, and one that is
    /// written down never begins again, whatever the Admiral asks after a lost answer or a restart. While the file cannot be read
    /// or written, nothing is pushed.
    /// </summary>
    public sealed class HarborPushLedger
    {
        private static readonly TimeSpan _Kept = TimeSpan.FromDays(400);
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { WriteIndented = true };
        private readonly string _Path;
        private readonly TimeProvider _Time;
        private readonly object _Lock = new object();
        private readonly HashSet<string> _Running = new HashSet<string>(StringComparer.Ordinal);
        private Dictionary<string, HarborPushRecord>? _Records = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="path">The file.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">path is empty.</exception>
        public HarborPushLedger(string path, TimeProvider? time = null)
        {
            _Path = String.IsNullOrWhiteSpace(path) ? throw new ArgumentNullException(nameof(path)) : path;
            _Time = time ?? TimeProvider.System;
        }

        /// <summary>
        /// Write down that a push begins.
        /// </summary>
        /// <param name="pushId">Push.</param>
        /// <param name="mayOutlive">How long a command of it may run on after this process stopped.</param>
        /// <returns>Null when it may begin now, else what is known of it. The caller must not push then.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the file cannot be read or written. Nothing may be pushed.</exception>
        public HarborPushRecord? TryBegin(string pushId, TimeSpan mayOutlive)
        {
            if (String.IsNullOrWhiteSpace(pushId)) throw new ArgumentNullException(nameof(pushId));
            lock (_Lock)
            {
                Dictionary<string, HarborPushRecord> records = Load();
                if (records.TryGetValue(pushId, out HarborPushRecord? known)) return Copy(known);
                DateTime now = Now();
                records[pushId] = new HarborPushRecord { PushId = pushId, StartedUtc = now, DeadlineUtc = now + mayOutlive };
                try { Save(); }
                catch
                {
                    records.Remove(pushId);
                    throw;
                }

                _Running.Add(pushId);
                return null;
            }
        }

        /// <summary>
        /// Write down that a file or image of a push arrived.
        /// </summary>
        /// <param name="pushId">Push.</param>
        /// <param name="part">File or image.</param>
        public void Part(string pushId, string part)
        {
            lock (_Lock)
            {
                HarborPushRecord record = Load()[pushId];
                if (!record.Parts.Contains(part)) record.Parts.Add(part);
                Save();
            }
        }

        /// <summary>
        /// Write down how a push ended.
        /// </summary>
        /// <param name="pushId">Push.</param>
        /// <param name="succeeded">Whether it ended well.</param>
        /// <returns>The record.</returns>
        public HarborPushRecord End(string pushId, bool succeeded)
        {
            lock (_Lock)
            {
                _Running.Remove(pushId);
                HarborPushRecord record = Load()[pushId];
                record.State = succeeded ? HarborPushStateEnum.Succeeded : HarborPushStateEnum.Failed;
                record.EndedUtc = Now();
                Save();
                return Copy(record);
            }
        }

        /// <summary>
        /// Close a push: one that never began here cannot begin any more.
        /// </summary>
        /// <param name="pushId">Push.</param>
        /// <returns>What is known of it.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the file cannot be read or written. The push is not closed.</exception>
        public HarborPushRecord Close(string pushId)
        {
            if (String.IsNullOrWhiteSpace(pushId)) throw new ArgumentNullException(nameof(pushId));
            lock (_Lock)
            {
                Dictionary<string, HarborPushRecord> records = Load();
                if (records.TryGetValue(pushId, out HarborPushRecord? known)) return Copy(known);
                DateTime now = Now();
                HarborPushRecord closed = new HarborPushRecord { PushId = pushId, State = HarborPushStateEnum.Closed, StartedUtc = now, DeadlineUtc = now, EndedUtc = now };
                records[pushId] = closed;
                try { Save(); }
                catch
                {
                    records.Remove(pushId);
                    throw;
                }

                return Copy(closed);
            }
        }

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        // A push without an end whose process is gone may have arrived or not. Its command can outlive the Harbor until its deadline.
        private HarborPushRecord Copy(HarborPushRecord record)
        {
            HarborPushStateEnum state = record.State == HarborPushStateEnum.Running && !_Running.Contains(record.PushId) && Now() >= record.DeadlineUtc ? HarborPushStateEnum.Unknown : record.State;
            return new HarborPushRecord { PushId = record.PushId, State = state, StartedUtc = record.StartedUtc, DeadlineUtc = record.DeadlineUtc, EndedUtc = record.EndedUtc, Parts = record.Parts.ToList() };
        }

        private Dictionary<string, HarborPushRecord> Load()
        {
            if (_Records != null) return _Records;
            try
            {
                List<HarborPushRecord> stored = File.Exists(_Path) ? JsonSerializer.Deserialize<List<HarborPushRecord>>(File.ReadAllText(_Path), _Json) ?? throw new JsonException("The file is empty.") : new List<HarborPushRecord>();
                _Records = stored.ToDictionary(r => r.PushId, StringComparer.Ordinal);
                return _Records;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException)
            {
                throw new InvalidOperationException("The record of earlier pushes " + _Path + " cannot be read, so nothing is pushed from here: " + ex.Message, ex);
            }
        }

        private void Save()
        {
            DateTime oldest = Now() - _Kept;
            foreach (string old in _Records!.Values.Where(r => r.EndedUtc < oldest).Select(r => r.PushId).ToList()) _Records.Remove(old);
            string temporary = _Path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_Path))!);
                using (FileStream stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    JsonSerializer.Serialize(stream, _Records.Values.OrderBy(r => r.StartedUtc).ToList(), _Json);
                    stream.Flush(true);
                }

                File.Move(temporary, _Path, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new InvalidOperationException("The record of pushes " + _Path + " cannot be written: " + ex.Message, ex);
            }
        }
    }
}
