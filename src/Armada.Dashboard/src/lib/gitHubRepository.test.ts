import { describe, expect, it } from 'vitest';
import { canBeOnGitHub } from './gitHubRepository';

describe('canBeOnGitHub', () => {
  it('asks for a host that is or can be GitHub, and not for a folder or another known host', () => {
    for (const url of ['https://github.com/a/b.git', 'git@github.com:a/b.git', 'ssh://git@github.com/a/b', 'https://token@git.corp.example/a/b']) expect(canBeOnGitHub(url), url).toBe(true);
    for (const url of ['/srv/repos/b.git', 'C:\\repos\\b', 'file:///srv/b.git', 'https://gitlab.com/a/b', 'git@bitbucket.org:a/b.git', '', null]) expect(canBeOnGitHub(url), String(url)).toBe(false);
  });
});
