import { useColorScheme } from 'react-native';

const light = { page: '#f6f1e8', card: '#fffdf8', text: '#33261d', quiet: '#7d6f62', line: '#d9cfbf', accent: '#6e2a1e', onAccent: '#fffdf8' };
const dark = { page: '#1b1613', card: '#261f1a', text: '#f1e8da', quiet: '#a89a8a', line: '#40352c', accent: '#d98a78', onAccent: '#1b1613' };

export const heading = 'DMSerifDisplay_400Regular';
export const useTheme = () => (useColorScheme() === 'dark' ? dark : light);
