const { getDefaultConfig } = require('expo/metro-config');

const config = getDefaultConfig(__dirname);

// Zod brings its messages in about 50 languages. The app has its own messages, so leave them out.
config.resolver.resolveRequest = (context, name, platform) =>
  name.endsWith('/locales/index.js') && context.originModulePath.includes('/node_modules/zod/')
    ? { type: 'empty' }
    : context.resolveRequest(context, name, platform);

module.exports = config;
