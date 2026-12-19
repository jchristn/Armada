const ELSEWHERE = /(^|\.)(gitlab\.com|bitbucket\.org|dev\.azure\.com|visualstudio\.com|codeberg\.org)$/i;

/**
 * Whether a repository can be on GitHub, so that asking for its pull requests makes sense. A folder is not, and neither is
 * another known host. A GitHub Enterprise server can have any name, so an unknown host counts as GitHub.
 */
export function canBeOnGitHub(repoUrl: string | null | undefined): boolean {
  const value = (repoUrl ?? '').trim();
  const host = /^(?:https?|ssh|git):\/\/(?:[^@/]*@)?([^/:]+)/i.exec(value)?.[1] ?? /^[^@/\\]+@([^:/]+):/.exec(value)?.[1];
  return !!host && !ELSEWHERE.test(host);
}
