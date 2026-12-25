import { useWindowDimensions } from 'react-native';

/** Wide enough for the menu on the left. Narrower screens get the tabs at the bottom. */
export const useIsWide = () => useWindowDimensions().width >= 900;
