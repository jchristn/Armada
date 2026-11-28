namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a dispatch, voyage assignment, persona priority or pipeline stage asks for when choosing a captain:
    /// a specific captain, any captain on a runtime login, or any captain of a runtime, with an optional selection
    /// strategy (null uses the server setting) and whether to wait for a match instead of falling back.
    /// Not thread safe.
    /// </summary>
    public class CaptainTarget
    {
        #region Public-Members

        /// <summary>
        /// What the target matches. Default <see cref="CaptainTargetKindEnum.Captain"/>.
        /// </summary>
        public CaptainTargetKindEnum Kind { get; set; } = CaptainTargetKindEnum.Captain;

        /// <summary>
        /// Captain identifier (cpt_ prefix). Required when <see cref="Kind"/> is <see cref="CaptainTargetKindEnum.Captain"/>.
        /// </summary>
        public string? CaptainId
        {
            get => _CaptainId;
            set => _CaptainId = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Runtime login identifier (rlg_ prefix). Required when <see cref="Kind"/> is <see cref="CaptainTargetKindEnum.Login"/>.
        /// </summary>
        public string? LoginId
        {
            get => _LoginId;
            set => _LoginId = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Runtime. Required when <see cref="Kind"/> is <see cref="CaptainTargetKindEnum.Runtime"/>.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Optional exact model (case-insensitive) narrowing a <see cref="CaptainTargetKindEnum.Runtime"/> target.
        /// </summary>
        public string? Model
        {
            get => _Model;
            set => _Model = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Selection strategy for this target. Null uses the server-wide usage selection strategy.
        /// <see cref="CaptainSelectionStrategyEnum.MostRemainingAllowance"/> is "lowest usage", measured per login.
        /// </summary>
        public CaptainSelectionStrategyEnum? Strategy { get; set; } = null;

        /// <summary>
        /// When true, the mission waits for a matching captain instead of falling back to other routing. Default false.
        /// </summary>
        public bool Strict { get; set; } = false;

        #endregion

        #region Private-Members

        private string? _CaptainId = null;
        private string? _LoginId = null;
        private string? _Model = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check that the target carries exactly the fields its kind needs.
        /// </summary>
        /// <exception cref="ArgumentException">A required field is missing or a field the kind does not use is set.</exception>
        public void Validate()
        {
            switch (Kind)
            {
                case CaptainTargetKindEnum.Captain:
                    if (CaptainId == null) throw new ArgumentException("A Captain target needs CaptainId.", nameof(CaptainId));
                    if (LoginId != null || Runtime != null || Model != null)
                        throw new ArgumentException("A Captain target takes only CaptainId, Strategy and Strict.", nameof(Kind));
                    break;
                case CaptainTargetKindEnum.Login:
                    if (LoginId == null) throw new ArgumentException("A Login target needs LoginId.", nameof(LoginId));
                    if (CaptainId != null || Runtime != null || Model != null)
                        throw new ArgumentException("A Login target takes only LoginId, Strategy and Strict.", nameof(Kind));
                    break;
                case CaptainTargetKindEnum.Runtime:
                    if (Runtime == null) throw new ArgumentException("A Runtime target needs Runtime.", nameof(Runtime));
                    if (CaptainId != null || LoginId != null)
                        throw new ArgumentException("A Runtime target takes only Runtime, Model, Strategy and Strict.", nameof(Kind));
                    break;
                default:
                    throw new ArgumentException("Unknown captain target kind " + Kind + ".", nameof(Kind));
            }
        }

        #endregion
    }
}
