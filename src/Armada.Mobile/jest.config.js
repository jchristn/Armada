// Jest (jest-expo preset, React Native environment). Shared dashboard modules are imported through the same
// aliases Metro uses, and react / react-native always resolve from this project's node_modules.
const path = require('path');
const { sharedRoots } = require('./sharing.config');

const local = (name) => path.join(__dirname, 'node_modules', name);

module.exports = {
  preset: 'jest-expo/ios',
  setupFiles: ['<rootDir>/jest.setup.js'],
  // Runs the accessibility audit on what every test leaves rendered (see jest.a11y.js).
  setupFilesAfterEnv: ['<rootDir>/jest.a11y.js'],
  resolver: '<rootDir>/jest.resolver.js',
  roots: ['<rootDir>/src'],
  testMatch: ['**/__tests__/**/*.test.ts?(x)'],
  moduleNameMapper: {
    '^@/(.*)$': '<rootDir>/src/$1',
    '^@dashboard/(.*)$': path.join(sharedRoots.dashboardSrc, '$1'),
    '^@armada-i18n/(.*)$': path.join(sharedRoots.i18nDir, '$1'),
    '^react$': local('react'),
    '^react/(.*)$': local('react') + '/$1',
  },
  transformIgnorePatterns: [
    'node_modules/(?!((jest-)?react-native|@react-native(-community)?|expo(nent)?|@expo(nent)?/.*|@expo-google-fonts/.*|react-navigation|@react-navigation/.*|react-native-.*|@react-native-async-storage/.*|standard-navigation|marked|decode-uri-component|plist))',
  ],
  clearMocks: true,
  // Tests wait on conditions, never on time. The timeout only guards against a hang: Jest's 5 s default acted as a
  // speed threshold for suites that mount the whole app (the first test pays the module load) on slow CI runners.
  testTimeout: 60000,
};
