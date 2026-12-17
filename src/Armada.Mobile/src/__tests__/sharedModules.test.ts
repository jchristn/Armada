/**
 * The sharing contract (archive/MOBILE_APP_PLAN.md, "Code sharing"): every module the app shares with the dashboard loads
 * under React Native (no window, document, localStorage, import.meta, or react-dom at import time), and the list of
 * dashboard-only exceptions stays honest. ESLint (`npm run lint:shared`) checks the same files statically.
 */
import fs from 'fs';
import path from 'path';

const sharing = require('../../sharing.config') as {
  sharedRoots: { dashboardSrc: string; clientSrc: string };
  sharedDirs: string[];
  sharedFiles: string[];
  dashboardOnly: string[];
};

const root = sharing.sharedRoots.dashboardSrc;
const clientRoot = sharing.sharedRoots.clientSrc;

function walk(dir: string): string[] {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const full = path.join(dir, entry.name);
    return entry.isDirectory() ? walk(full) : [full];
  });
}

function sharedModules(): string[] {
  const files = sharing.sharedDirs.flatMap((d) => walk(path.join(root, d)))
    .concat(sharing.sharedFiles.map((f) => path.join(root, f)))
    .map((f) => path.relative(root, f).split(path.sep).join('/'))
    .filter((f) => /\.tsx?$/.test(f) && !/\.test\.tsx?$/.test(f) && !f.endsWith('.d.ts'));
  return files.filter((f) => !sharing.dashboardOnly.includes(f)).sort();
}

/** The TypeScript client's own modules (sdk/typescript/src), relative to the dashboard's src like the others. */
function clientModules(): string[] {
  return walk(clientRoot)
    .filter((f) => f.endsWith('.ts') && !f.endsWith('.test.ts') && !f.startsWith(path.join(clientRoot, 'test') + path.sep))
    .map((f) => path.relative(root, f).split(path.sep).join('/'))
    .sort();
}

const BROWSER_ONLY = /\b(window|document|localStorage|sessionStorage|navigator)\.|import\.meta|from 'react-dom/;

describe('modules shared with the dashboard', () => {
  const modules = sharedModules().concat(clientModules());

  it('covers the client, the models, the i18n catalog, and the lib folder', () => {
    expect(modules).toEqual(expect.arrayContaining(['i18n/catalog.ts', 'lib/navModel.ts']));
    expect(modules.filter((f) => f.includes('sdk/typescript/')).map((f) => f.split('sdk/typescript/src/')[1]))
      .toEqual(expect.arrayContaining(['api/client.ts', 'types/models.ts', 'socket/armadaSocket.ts', 'index.ts']));
    expect(modules.length).toBeGreaterThan(40);
  });

  it.each(sharedModules().concat(clientModules()))('%s loads under React Native', (file) => {
    let loaded: unknown;
    jest.isolateModules(() => {
      loaded = require(path.join(root, file));
    });
    expect(loaded).toBeTruthy();
  });

  it.each(sharedModules().concat(clientModules()))('%s uses no browser globals', (file) => {
    const code = fs.readFileSync(path.join(root, file), 'utf8')
      .replace(/\/\*[\s\S]*?\*\//g, '')
      .replace(/(^|[^:])\/\/.*$/gm, '$1');
    expect(code).not.toMatch(/import\.meta|from 'react-dom/);
    // Globals are looked for outside string literals: UI copy such as "the recent window." is not code.
    expect(code.replace(/'(?:[^'\\\n]|\\.)*'/g, "''")).not.toMatch(BROWSER_ONLY);
  });

  it('every dashboard-only exception exists and really is browser-bound or tied to a dashboard context', () => {
    for (const file of sharing.dashboardOnly) {
      const full = path.join(root, file);
      expect(fs.existsSync(full)).toBe(true);
      const code = fs.readFileSync(full, 'utf8');
      expect(code).toMatch(/\b(window|document|localStorage|navigator)\b|\.\.\/context\/|from '\.\/dialogA11y'|from 'react-router-dom'/);
    }
  });
});
