// Metro configuration. The app shares modules with the web dashboard instead of copying them (archive/MOBILE_APP_PLAN.md,
// "Code sharing"): `@dashboard/*` resolves into src/Armada.Dashboard/src and `@armada-i18n/*` into the
// catalog folder every client shares, src/Armada.Core/Resources/i18n. The API client is a package in this repository (armada-ai-client, linked from sdk/typescript), and
// the `armada-source` condition picks its source over its build. All of these folders are watched. Bare imports from shared files (react, ...) resolve as if they were
// made from this project, so the dashboard's own node_modules (when installed) never produce a second React.
const path = require('path');
const { getDefaultConfig } = require('expo/metro-config');
const { sharedRoots } = require('./sharing.config');

const projectRoot = __dirname;
const config = getDefaultConfig(projectRoot);

// usageMessagesDir (Armada.Core/Resources) holds the i18n catalog folder too.
config.watchFolders = [...(config.watchFolders || []), sharedRoots.dashboardSrc, path.dirname(sharedRoots.clientSrc), sharedRoots.usageMessagesDir];
config.resolver.unstable_conditionNames = ['armada-source', ...(config.resolver.unstable_conditionNames || [])];

// Aliases are resolved here rather than from tsconfig paths (app.config.ts turns that off): tsconfig also maps
// react for the type checker, which must not reach the bundler.
const aliases = {
  '@/': path.join(projectRoot, 'src') + path.sep,
  '@dashboard/': sharedRoots.dashboardSrc + path.sep,
  '@armada-i18n/': sharedRoots.i18nDir + path.sep,
};
const projectOrigin = path.join(projectRoot, 'package.json');

const upstreamResolve = config.resolver.resolveRequest;
const resolve = (context, moduleName, platform) =>
  upstreamResolve ? upstreamResolve(context, moduleName, platform) : context.resolveRequest(context, moduleName, platform);

const decodeShim = path.join(projectRoot, 'shims', 'decode-uri-component.js');

config.resolver.resolveRequest = (context, moduleName, platform) => {
  // See shims/decode-uri-component.js.
  if (moduleName === 'decode-uri-component' && context.originModulePath !== decodeShim) {
    return { type: 'sourceFile', filePath: decodeShim };
  }
  for (const [prefix, target] of Object.entries(aliases)) {
    if (moduleName.startsWith(prefix)) {
      return context.resolveRequest(context, target + moduleName.slice(prefix.length), platform);
    }
  }
  const fromShared = [sharedRoots.dashboardSrc, sharedRoots.clientSrc].some((root) => context.originModulePath.startsWith(root + path.sep));
  if (fromShared && !moduleName.startsWith('.') && !path.isAbsolute(moduleName)) {
    return resolve({ ...context, originModulePath: projectOrigin }, moduleName, platform);
  }
  return resolve(context, moduleName, platform);
};

module.exports = config;
