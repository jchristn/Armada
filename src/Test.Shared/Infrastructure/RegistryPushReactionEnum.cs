namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// What a local registry does with a push.
    /// </summary>
    public enum RegistryPushReactionEnum
    {
        /// <summary>
        /// Follow the registry's own rule.
        /// </summary>
        Take,

        /// <summary>
        /// Refuse the key.
        /// </summary>
        Refuse,

        /// <summary>
        /// Answer that it is out of order and store nothing.
        /// </summary>
        Fail,

        /// <summary>
        /// Store it and break the connection before an answer.
        /// </summary>
        TakeAndHangUp
    }
}
