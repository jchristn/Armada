// Jest resolver: mirrors metro.config.js. The `armada-source` condition picks the source of armada-ai-client. Bare imports made from shared dashboard modules (react, @babel/runtime
// helpers injected by the transform, ...) resolve as if they were made from this project, so the tests never depend
// on the dashboard's own node_modules being installed (CI installs only this project) and never load a second copy.
const path = require('path');
const { sharedRoots } = require('./sharing.config');

const projectRoot = __dirname;
const decodeShim = path.join(projectRoot, 'shims', 'decode-uri-component.js');
const sharedPrefixes = [sharedRoots.dashboardSrc, sharedRoots.clientSrc].map((root) => root + path.sep);

function isBare(request) {
  return !request.startsWith('.') && !path.isAbsolute(request);
}

function resolveRequest(request, options) {
  // See shims/decode-uri-component.js.
  if (request === 'decode-uri-component' && options.basedir !== path.dirname(decodeShim)) return decodeShim;
  if (request === 'armada-ai-client' || request.startsWith('armada-ai-client/')) {
    return options.defaultResolver(request, { ...options, basedir: projectRoot, conditions: ['armada-source', ...(options.conditions || [])] });
  }
  const fromShared = typeof options.basedir === 'string' && sharedPrefixes.some((prefix) => (options.basedir + path.sep).startsWith(prefix));
  if (fromShared && isBare(request)) {
    return options.defaultResolver(request, { ...options, basedir: projectRoot });
  }
  return options.defaultResolver(request, options);
}

module.exports = resolveRequest;
