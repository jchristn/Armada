namespace Armada.Core.Services
{
    using Armada.Core.Enums;

    /// <summary>
    /// Which acts a deployment takes in which status. The service refuses the others and the clients do not offer them.
    /// The dashboard's deploymentActs.ts says the same for the clients written in TypeScript.
    /// </summary>
    public static class DeploymentActs
    {
        /// <summary>
        /// Whether its verification can run: the deploy itself worked.
        /// </summary>
        /// <param name="status">Status of the deployment.</param>
        /// <returns>True when it can be verified.</returns>
        public static bool CanVerify(DeploymentStatusEnum status)
        {
            return status == DeploymentStatusEnum.Succeeded || status == DeploymentStatusEnum.VerificationFailed;
        }

        /// <summary>
        /// Whether it can be rolled back: a deploy was tried and has ended.
        /// </summary>
        /// <param name="status">Status of the deployment.</param>
        /// <returns>True when it can be rolled back.</returns>
        public static bool CanRollBack(DeploymentStatusEnum status)
        {
            return CanVerify(status) || status == DeploymentStatusEnum.Failed;
        }
    }
}
