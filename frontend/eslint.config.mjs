import expo from 'eslint-config-expo/flat.js';

export default [...expo, { ignores: ['dist/**', '.expo/**', 'src/server/api/**'] }];
