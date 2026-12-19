import type { OutwardPostKind, OutwardPostState, PackageEcosystem } from 'armada-ai-client/types/models';
import type { Badge } from './releases';

// What Armada posts where outsiders read, and what the repositories of a fleet use of each other. Shared by the clients. Pure.

export const OUTWARD_POSTS_PATH = '/activity?source=agent-acts&acts=posts';

export const OUTWARD_POST_KIND_TEXT: Record<OutwardPostKind, string> = {
  IssueComment: 'Comment on an issue', PullRequestComment: 'Comment on a pull request', ReleaseNotes: 'Release notes', DiscussionReply: 'Reply in a discussion',
};

export const OUTWARD_POST_STATE_BADGE: Record<OutwardPostState, Badge & { detail: string }> = {
  Sending: { text: 'Being sent', tone: 'running', icon: 'spinner', detail: 'The other side has not answered yet.' },
  Posted: { text: 'Posted', tone: 'success', icon: 'check', detail: 'Outsiders can read it.' },
  Failed: { text: 'Not posted', tone: 'failed', icon: 'x', detail: 'Nobody outside can read it.' },
  Unconfirmed: { text: 'Not known', tone: 'warning', icon: 'alert', detail: 'The other side gave no clear answer. Look there before anybody posts it again.' },
};

/** The places of one repository that a permission to post can name, as the end of `github:owner/repository/...`. */
export const OUTWARD_CHANNELS: readonly { key: '' | 'issues' | 'pulls' | 'releases' | 'discussions'; text: string }[] = [
  { key: '', text: 'Everywhere in the repository' }, { key: 'issues', text: 'Issues' }, { key: 'pulls', text: 'Pull requests' }, { key: 'releases', text: 'Releases' }, { key: 'discussions', text: 'Discussions' },
];

/** The scope value of a repository and a place in it, or null when the repository is not `owner/name`. */
export function channelScope(repository: string, place: string): string | null {
  const name = repository.trim().replace(/^https?:\/\/github\.com\//i, '').replace(/(\.git)?\/*$/i, '');
  return /^[A-Za-z0-9-]+\/[A-Za-z0-9._-]+$/.test(name) ? `github:${name}${place ? `/${place}` : ''}` : null;
}

/** Names of the package systems. */
export const ECOSYSTEM_TEXT: Record<PackageEcosystem, string> = { NuGet: 'NuGet', Npm: 'npm', PyPi: 'PyPI', ContainerImage: 'Container image' };
