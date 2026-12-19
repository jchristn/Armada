/** Which acts a deployment takes in which status. The server's DeploymentActs.cs says the same and refuses the others. */

/** Whether its verification can run: the deploy itself worked. */
export function canVerifyDeployment(status: string | null | undefined): boolean {
  return status === 'Succeeded' || status === 'VerificationFailed';
}

/** Whether it can be rolled back: a deploy was tried and has ended. */
export function canRollBackDeployment(status: string | null | undefined): boolean {
  return canVerifyDeployment(status) || status === 'Failed';
}
