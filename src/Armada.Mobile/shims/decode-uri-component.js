// expo-router parses the query of an address with query-string 7, which reads `require('decode-uri-component')` as a
// function. The releases of that package that end its denial of service advisories are ES modules, whose function is the
// default export. metro.config.js and jest.resolver.js give query-string this file; remove it, the override in
// package.json and both of those once expo-router uses a query-string that takes the fixed package itself.
module.exports = require('decode-uri-component').default;
