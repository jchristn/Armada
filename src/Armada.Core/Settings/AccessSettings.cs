namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// How people prove who they are.
    /// </summary>
    public class AccessSettings
    {
        #region Public-Members

        /// <summary>
        /// How long an elevation lasts after its last use, in minutes: 1 to 60, default 15. Values outside the range are
        /// clamped.
        /// </summary>
        public int ElevationMinutes
        {
            get { return _ElevationMinutes; }
            set { _ElevationMinutes = Math.Clamp(value, 1, 60); }
        }

        /// <summary>
        /// How long an administrator's account that somebody outside its tenant changed waits before it can reveal a token or
        /// lend an approval, in hours: 0 to 168. Null, the default, is 24 in hosted mode and 0 otherwise. Values outside the
        /// range are clamped. 0 holds nothing back; in hosted mode the notices still go out.
        /// </summary>
        public int? OutsideChangeHoldHours
        {
            get { return _OutsideChangeHoldHours; }
            set { _OutsideChangeHoldHours = value.HasValue ? Math.Clamp(value.Value, 0, 168) : null; }
        }

        #endregion

        #region Private-Members

        private int _ElevationMinutes = 15;
        private int? _OutsideChangeHoldHours = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The hold that applies.
        /// </summary>
        /// <param name="hosted">Whether the Admiral runs in hosted mode.</param>
        /// <returns>Hours.</returns>
        public int HoldHours(bool hosted)
        {
            return _OutsideChangeHoldHours ?? (hosted ? 24 : 0);
        }

        #endregion
    }
}
