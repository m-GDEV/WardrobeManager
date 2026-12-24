import { useColorScheme } from 'react-native';

const light = { page: '#f6f1e8', field: '#fffdf8', text: '#33261d', quiet: '#6f6256', line: '#b8ab99', accent: '#6e2a1e', onAccent: '#fffdf8' };
const dark = { page: '#1b1613', field: '#261f1a', text: '#f1e8da', quiet: '#b3a595', line: '#6b5c4f', accent: '#e09a88', onAccent: '#1b1613' };

export const headingFont = 'DMSerifDisplay_400Regular';
export const useTheme = () => (useColorScheme() === 'dark' ? dark : light);
